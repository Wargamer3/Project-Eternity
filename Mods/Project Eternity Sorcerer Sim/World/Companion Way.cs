using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// Where a favorite creature walks: a little ahead of its sorcerer and to one side, where they see it, or on their trail when there is no room for that.
    /// It feels the ground around them with the physics of the world. To look for a route through the whole city at each step would take too long.
    /// </summary>
    public sealed class CompanionWay
    {
        private const float AheadDistance = 3f * PracticeMath.UnitsPerMeter;
        private const float SideDistance = 2.25f * PracticeMath.UnitsPerMeter;
        // On a stair or in an alley.
        private const float NarrowSideDistance = 1.1f * PracticeMath.UnitsPerMeter;
        // While its sorcerer stands still, it stays where it is up to this far from them.
        private const float RestDistance = 6.5f * PracticeMath.UnitsPerMeter;
        // On the trail of its sorcerer, it stays behind the camera too.
        private const float TrailDistance = 5.5f * PracticeMath.UnitsPerMeter;
        private const float TrailStep = 1f * PracticeMath.UnitsPerMeter;
        private const int TrailLength = 24;
        // From further than this, it takes the trail of its sorcerer.
        private const float StraightDistance = 9f * PracticeMath.UnitsPerMeter;
        // The ground can rise or fall by a step of a stair over this length.
        private const float GroundStep = 0.5f * PracticeMath.UnitsPerMeter;
        private const float StillSpeed = 4f;
        // It never reaches the end of its way while its sorcerer walks, so it doesn't stop and go.
        private const float LeadSeconds = 1.5f;
        // How much faster it goes for each unit it is late.
        private const float CatchUpRate = 0.9f;

        private readonly NavMapGameManager MapManager;
        private readonly PlayerCharacter Body;
        private readonly PlayerCharacter Leader;
        // All the points are in the world.
        private readonly List<Vector3> ListTrailPoint;
        // What it still has to walk. Empty while it stays where it is.
        public readonly List<Vector3> ListPoint;
        // In units per second.
        public float Speed;

        public CompanionWay(NavMapGameManager MapManager, PlayerCharacter Body, PlayerCharacter Leader)
        {
            this.MapManager = MapManager;
            this.Body = Body;
            this.Leader = Leader;
            ListTrailPoint = new List<Vector3>();
            ListPoint = new List<Vector3>();
        }

        public void ForgetTrail()
        {
            ListTrailPoint.Clear();
            ListPoint.Clear();
        }

        public float GetLeaderDistance()
        {
            return Vector3.Distance(ArenaGround.GetWorldPosition(Body), ArenaGround.GetWorldPosition(Leader));
        }

        // Where it can stand at once, seen by its sorcerer or not. Where they stand themselves when there is no room around them.
        public Vector3 GetPlaceBesideLeader(bool IsSeen)
        {
            Vector3 Facing = GetFacing();
            Vector3 Side = GetRight(Facing);
            List<Vector3> ListOffset = new List<Vector3>();
            if (!IsSeen)
            {
                ListOffset.Add(-Facing * TrailDistance);
            }

            ListOffset.Add(Facing * AheadDistance + Side * SideDistance);
            ListOffset.Add(Facing * AheadDistance - Side * SideDistance);
            ListOffset.Add(Side * SideDistance);
            ListOffset.Add(-Side * SideDistance);
            ListOffset.Add(Facing * AheadDistance);
            ListOffset.Add(-Facing * TrailDistance);
            Vector3 LeaderPoint = ArenaGround.GetWorldPosition(Leader);
            foreach (Vector3 Offset in ListOffset)
            {
                List<Vector3> ListGroundPoint = GetOpenGround(LeaderPoint, LeaderPoint + Offset);
                if (ListGroundPoint.Count > 0)
                {
                    return ListGroundPoint[ListGroundPoint.Count - 1];
                }
            }

            return LeaderPoint;
        }

        public void Look()
        {
            Vector3 LeaderPoint = ArenaGround.GetWorldPosition(Leader);
            RememberTrail(LeaderPoint);
            ListPoint.Clear();
            float LeaderSpeed = MapManager.Physics.HorizontalSpeed(Leader);
            float LeaderDistance = GetLeaderDistance();
            Vector3 BodyPoint = ArenaGround.GetWorldPosition(Body);
            Vector3 Facing = GetFacing();
            // On them or right behind them, it stands between them and the camera.
            bool IsInTheWay = LeaderDistance < TrailDistance * 0.9f && Vector3.Dot(Facing, BodyPoint - LeaderPoint) < GroundStep;
            if (LeaderSpeed < StillSpeed && LeaderDistance < RestDistance && !IsInTheWay)
            {
                return;
            }

            Vector3 NearSide = GetRight(Facing);
            if (Vector3.Dot(NearSide, BodyPoint - LeaderPoint) < 0f)
            {
                NearSide = -NearSide;
            }

            if (LeaderDistance < StraightDistance)
            {
                WalkAhead(LeaderPoint, BodyPoint, Facing, NearSide * SideDistance, LeaderSpeed);
                if (ListPoint.Count == 0)
                {
                    WalkAhead(LeaderPoint, BodyPoint, Facing, -NearSide * SideDistance, LeaderSpeed);
                }

                if (ListPoint.Count == 0)
                {
                    WalkAhead(LeaderPoint, BodyPoint, Facing, NearSide * NarrowSideDistance, LeaderSpeed);
                }
            }

            if (ListPoint.Count == 0)
            {
                WalkOnTrail(LeaderPoint, BodyPoint, LeaderSpeed);
            }
        }

        private void WalkAhead(Vector3 LeaderPoint, Vector3 BodyPoint, Vector3 Facing, Vector3 SideOffset, float LeaderSpeed)
        {
            List<Vector3> ListPlacePoint = GetOpenGround(LeaderPoint, LeaderPoint + Facing * AheadDistance + SideOffset);
            if (ListPlacePoint.Count == 0)
            {
                return;
            }

            Vector3 Place = ListPlacePoint[ListPlacePoint.Count - 1];
            // The place leaves with its sorcerer: one that is a little too far ahead already waits for them.
            float Lead = LeaderSpeed * LeadSeconds;
            List<Vector3> ListEndPoint = GetOpenGround(Place, Place + Facing * Lead);
            if (ListEndPoint.Count > 0)
            {
                Place = ListEndPoint[ListEndPoint.Count - 1];
            }
            else
            {
                Lead = 0f;
            }

            ListPoint.AddRange(GetOpenGround(BodyPoint, Place));
            Speed = LeaderSpeed + (Vector3.Distance(BodyPoint, Place) - Lead) * CatchUpRate;
        }

        private void WalkOnTrail(Vector3 LeaderPoint, Vector3 BodyPoint, float LeaderSpeed)
        {
            int NearestPointIndex = -1;
            float NearestDistance = StraightDistance;
            for (int P = 0; P < ListTrailPoint.Count; P++)
            {
                float PointDistance = Vector3.Distance(ListTrailPoint[P], BodyPoint);
                if (PointDistance <= NearestDistance)
                {
                    NearestPointIndex = P;
                    NearestDistance = PointDistance;
                }
            }

            if (NearestPointIndex >= 0)
            {
                for (int P = NearestPointIndex; P < ListTrailPoint.Count && Vector3.Distance(ListTrailPoint[P], LeaderPoint) > TrailDistance; P++)
                {
                    ListPoint.Add(ListTrailPoint[P]);
                }
            }

            Speed = LeaderSpeed + (Vector3.Distance(BodyPoint, LeaderPoint) - TrailDistance) * CatchUpRate;
        }

        private void RememberTrail(Vector3 LeaderPoint)
        {
            if (ListTrailPoint.Count == 0 || Vector3.Distance(ListTrailPoint[ListTrailPoint.Count - 1], LeaderPoint) >= TrailStep)
            {
                ListTrailPoint.Add(LeaderPoint);
                if (ListTrailPoint.Count > TrailLength)
                {
                    ListTrailPoint.RemoveAt(0);
                }
            }
        }

        // The ground under a straight walk between the points, step by step. Empty when a wall, a hole or a high step is in the way.
        private List<Vector3> GetOpenGround(Vector3 From, Vector3 To)
        {
            List<Vector3> ListGroundPoint = new List<Vector3>();
            if (!MapManager.Physics.Drives(Leader))
            {
                return ListGroundPoint;
            }

            Vector3 Walk = To - From;
            Walk.Z = 0f;
            int StepCount = Math.Max(1, Convert.ToInt32(MathF.Ceiling(Walk.Length() / GroundStep)));
            Vector3 GroundPoint = From;
            for (int S = 0; S < StepCount; S++)
            {
                GroundPoint += Walk / StepCount;
                Vector3 RestingPoint;
                if (!MapManager.Physics.GetRestingPoint(Leader, ArenaGround.GetLocalPosition(Leader, GroundPoint), out RestingPoint))
                {
                    ListGroundPoint.Clear();
                    return ListGroundPoint;
                }

                GroundPoint = ArenaGround.GetWorldPosition(Leader.SharedMapContex.CurrentMapInfo, RestingPoint);
                ListGroundPoint.Add(GroundPoint);
            }

            return ListGroundPoint;
        }

        private Vector3 GetFacing()
        {
            return new Vector3(Leader.RotationMatrix.M31, Leader.RotationMatrix.M33, 0f);
        }

        private static Vector3 GetRight(Vector3 Facing)
        {
            return new Vector3(Facing.Y, -Facing.X, 0f);
        }
    }
}
