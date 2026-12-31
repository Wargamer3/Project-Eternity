using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public abstract class TraversalController
    {
        public readonly Traversal Kind;
        public bool Failed { get; protected set; }
        protected readonly PlayerCharacter Owner;
        protected readonly PathSegment Segment;

        protected TraversalController(PlayerCharacter Owner, PathSegment Segment)
        {
            this.Owner = Owner;
            this.Segment = Segment;
            Kind = Segment.Kind;
            Owner.Movement.CurrentPose = Segment.RequiredPose;
            Owner.Movement.IsSliding = Kind == Traversal.Slide;
        }

        public abstract bool Tick(double DeltaTime);

        public static string ClipName(Traversal Kind)
        {
            // A ground segment shows the pace the body reaches, so only climbs hold a clip of their own.
            if (Kind == Traversal.Ladder)
            {
                return "Climbing Ladder";
            }

            if (Kind == Traversal.Rope)
            {
                return "Climbing A Rope";
            }

            return null;
        }
    }

    public static class TraversalControllers
    {
        // StopsAtEnd is true for the last segment of a walk that comes to rest at its last point.
        public static TraversalController Create(PlayerCharacter Owner, PathSegment Segment, bool StopsAtEnd, bool RunsOn)
        {
            switch (Segment.Kind)
            {
                case Traversal.Walk:
                case Traversal.Run:
                case Traversal.Crouch:
                case Traversal.Crawl:
                case Traversal.Slide:
                case Traversal.Swim:
                    return new GroundController(Owner, Segment, StopsAtEnd, RunsOn);

                case Traversal.Jump:
                    return new JumpController(Owner, Segment);

                case Traversal.Leap:
                    return new LeapController(Owner, Segment);

                case Traversal.LeapOver:
                    return new LeapOverController(Owner, Segment);

                case Traversal.JumpPad:
                    return new JumpPadController(Owner, Segment);

                case Traversal.Ladder:
                    return new LadderController(Owner, Segment);

                case Traversal.Rope:
                    return new RopeController(Owner, Segment);

                case Traversal.WallRun:
                    return new WallRunController(Owner, Segment);

                case Traversal.WallClimb:
                    return new WallClimbController(Owner, Segment);

                case Traversal.LedgeClimb:
                    return new LedgeClimbController(Owner, Segment);

                default:
                    return new GroundController(Owner, Segment, StopsAtEnd, RunsOn);
            }
        }
    }

    public class GroundController : TraversalController
    {
        // The walk comes to rest at the last point of the segment, so a body moved by physics slows down in time to stop on it.
        private readonly bool StopsAtEnd;
        // The walk goes on faster than its owner's own pace after the last point of the segment: it passes there as by any other point of the way.
        private readonly bool RunsOn;
        private int Waypoint;
        internal int WaypointIndex => Waypoint;
        // The last point of the way that was set down on the floor of an open floor of a dungeon, and how high the land lies there.
        private int LandWaypoint;
        private float TargetLandHeight;

        public GroundController(PlayerCharacter Owner, PathSegment Segment, bool StopsAtEnd, bool RunsOn)
            : base(Owner, Segment)
        {
            this.StopsAtEnd = StopsAtEnd;
            this.RunsOn = RunsOn;
            LandWaypoint = -1;
        }

        public static bool IsAtGroundDestination(Vector3 CharacterPosition, Vector3 Destination, float HorizontalReach)
        {
            Vector3 DestinationOffset = Destination - CharacterPosition;
            // Authored floor heights and navigation surfaces can differ by one rasterized cell plus the support contact margin.
            float HeightReach = Math.Max(HorizontalReach, NavMeshLimits.CellHeight + PhysicsManager.CharacterMargin);
            return DestinationOffset.X * DestinationOffset.X + DestinationOffset.Y * DestinationOffset.Y <= HorizontalReach * HorizontalReach && Math.Abs(DestinationOffset.Z) <= HeightReach;
        }

        // A path follows the navigation surface, which lies higher above the ground the steeper the ground is. Two walkable floors are always at least the height of a crawl
        // apart, so a path that ends closer than that in height ends on the floor of the destination.
        public static bool IsPathEndAtDestination(Vector3 PathEnd, Vector3 Destination, float HorizontalReach)
        {
            Vector3 DestinationOffset = Destination - PathEnd;
            return new Vector2(DestinationOffset.X, DestinationOffset.Y).Length() <= HorizontalReach && Math.Abs(DestinationOffset.Z) < NavMeshLimits.CrawlHeight;
        }

        public override bool Tick(double DeltaTime)
        {
            SkipReachedPoints();
            if (Waypoint >= Segment.Polyline.Count)
            {
                return true;
            }

            Vector3 Target = Segment.Polyline[Waypoint];
            Vector3 Offset = Target - Owner.Position;
            Vector3 Flat = new Vector3(Offset.X, Offset.Y, 0f);
            float Strength = StrengthFor(Segment);
            float FlatDistance = Flat.Length();
            bool PhysicsDriven = Owner.Movement.BodyPhysics != null && Owner.Movement.BodyPhysics.Drives(Owner);
            float InitialRise;
            if (PhysicsDriven)
            {
                InitialRise = 0f;
            }
            else
            {
                InitialRise = GetRiseOverLand(Target);
            }
            float PathDistance = (float)Math.Sqrt(FlatDistance * FlatDistance + InitialRise * InitialRise);
            float FlatShare;
            if (PathDistance > 0.001f)
            {
                FlatShare = FlatDistance / PathDistance;
            }
            else
            {
                FlatShare = 0f;
            }
            float RiseShare;
            if (PathDistance > 0.001f)
            {
                RiseShare = Math.Abs(InitialRise) / PathDistance;
            }
            else
            {
                RiseShare = 0f;
            }
            float MovementMultiplier = Owner.Movement.GroundMovementMultiplier;
            float FrameDistance = FlatDistance;
            if (StopsAtEnd && PhysicsDriven)
            {
                // Physics keeps the body moving once the walk ends: it goes no faster than the speed it still stops from before the last point, and it takes the turns on the
                // way without leaving the path.
                float StoppingSpeed = GetSpeedOnPath(FlatDistance, Owner.Movement.BaseMoveSpeed * Strength);
                FrameDistance = Math.Min(FlatDistance, StoppingSpeed * (float)DeltaTime);
            }

            if (FlatDistance > 0.001f)
            {
                Owner.Movement.Move(Vector3.Normalize(Flat), Strength * FlatShare, DeltaTime, null, FrameDistance);
            }

            float Rise;
            if (PhysicsDriven)
            {
                Rise = 0f;
            }
            else
            {
                Rise = GetRiseOverLand(Target);
            }
            float MaxRise = Owner.Movement.BaseMoveSpeed * Strength * RiseShare * MovementMultiplier * (float)DeltaTime;
            if (Math.Abs(Rise) > MaxRise)
            {
                Rise = Math.Sign(Rise) * MaxRise;
            }

            if (Math.Abs(Rise) > 0.001f)
            {
                Owner.Movement.StepBody(new Vector3(0f, 0f, Rise));
            }

            SkipReachedPoints();
            return Waypoint >= Segment.Polyline.Count;
        }

        // How much higher over the land the target is than the walker, who goes up and down with the land by itself.
        private float GetRiseOverLand(Vector3 Target)
        {
            if (Owner.Movement.Swimming.Active)
            {
                return Target.Z - Owner.Position.Z;
            }

            return Target.Z - TargetLandHeight - Owner.Position.Z + WorldStream.DungeonPlaces.GetLandHeight(Owner.SharedMapContex.CurrentMapInfo, Owner.Position);
        }

        // The navigation surface lies a little higher or lower than what it was made from: over rolling land, the point the walk goes to is set down on the floor that is there, or on the
        // land.
        private void SetDownWaypoint()
        {
            LandWaypoint = Waypoint;
            TargetLandHeight = 0f;
            MapInfo Here = Owner.SharedMapContex.CurrentMapInfo;
            if (Here == null || Here.Landscape == null || Segment.Kind == Traversal.Swim)
            {
                return;
            }

            Vector3 Target = Segment.Polyline[Waypoint];
            TargetLandHeight = WorldStream.DungeonPlaces.GetLandHeight(Here, Target);
            Vector3 PointAbove = ChunkOrigin.ModelWorld(Target, ChunkOrigin.Shift(Here)) + Vector3.Up * NavMeshLimits.CrawlHeight;
            ChunkSurfaceHit Floor;
            if (ChunkSolidQuery.TryRay(ChunkCross.ChunksNear(Here, Target, NavMeshLimits.AgentRadius), new Ray(PointAbove, Vector3.Down), NavMeshLimits.CrawlHeight * 2f, int.MaxValue, out Floor))
            {
                Target.Z = Math.Max(TargetLandHeight, Floor.WorldPosition.Y);
            }
            else if (Math.Abs(Target.Z - TargetLandHeight) < NavMeshLimits.CrawlHeight)
            {
                Target.Z = TargetLandHeight;
            }

            Segment.Polyline[Waypoint] = Target;
        }

        // The fastest the body can go now, to slow down in time for each turn still ahead and to stop on the last point. FlatDistance is what is left to the current waypoint.
        private float GetSpeedOnPath(float FlatDistance, float OwnSpeed)
        {
            float Distance = FlatDistance;
            float Speed = float.MaxValue;
            for (int P = Waypoint; P < Segment.Polyline.Count - 1; P++)
            {
                float TurningSpeed = GetTurningSpeed(P, OwnSpeed);
                float StoppingSpeed = Owner.Movement.BodyPhysics.GetStoppingSpeed(Distance);
                Speed = Math.Min(Speed, MathF.Sqrt(TurningSpeed * TurningSpeed + StoppingSpeed * StoppingSpeed));
                Distance += new Vector2(Segment.Polyline[P + 1].X - Segment.Polyline[P].X, Segment.Polyline[P + 1].Y - Segment.Polyline[P].Y).Length();
            }

            return Math.Min(Speed, Owner.Movement.BodyPhysics.GetStoppingSpeed(Distance));
        }

        // The speed the path turns at, at one of its points: the share of it that goes sideways is no more than the speed of the body at its own pace.
        private float GetTurningSpeed(int PointIndex, float OwnSpeed)
        {
            Vector3 Before = Owner.Position;
            if (PointIndex > Waypoint)
            {
                Before = Segment.Polyline[PointIndex - 1];
            }

            Vector3 Point = Segment.Polyline[PointIndex];
            Vector2 Arriving = new Vector2(Point.X - Before.X, Point.Y - Before.Y);
            Vector2 Leaving = new Vector2(Segment.Polyline[PointIndex + 1].X - Point.X, Segment.Polyline[PointIndex + 1].Y - Point.Y);
            float Lengths = Arriving.Length() * Leaving.Length();
            if (Lengths < .001f)
            {
                return float.MaxValue;
            }

            float SidewaysShare = 1f;
            if (Vector2.Dot(Arriving, Leaving) > 0f)
            {
                SidewaysShare = MathF.Abs(Arriving.X * Leaving.Y - Arriving.Y * Leaving.X) / Lengths;
            }

            return OwnSpeed / MathF.Max(SidewaysShare, .001f);
        }

        private void SkipReachedPoints()
        {
            bool PhysicsDriven = Owner.Movement.BodyPhysics != null && Owner.Movement.BodyPhysics.Drives(Owner);
            while (Waypoint < Segment.Polyline.Count)
            {
                if (LandWaypoint != Waypoint && !PhysicsDriven)
                {
                    SetDownWaypoint();
                }

                Vector3 Offset = Segment.Polyline[Waypoint] - Owner.Position;
                float Flat = new Vector3(Offset.X, Offset.Y, 0f).Length();
                float Reach;
                if (Waypoint == Segment.Polyline.Count - 1 && !RunsOn)
                {
                    Reach = 1f;
                }
                else
                {
                    Reach = NavMeshLimits.AgentRadius;
                }
                // Allow one rasterized height cell plus the physical support contact margin.
                if (PhysicsDriven)
                {
                    // A physics-driven walker can step onto a low solid between navigation waypoints.
                    // Require the expected height again at the destination before starting an interaction.
                    if (Waypoint < Segment.Polyline.Count - 1 || RunsOn)
                    {
                        if (Flat > Reach || Math.Abs(Offset.Z) > PhysicsManager.CharacterStepHeight)
                        {
                            return;
                        }
                    }
                    else if (!IsAtLastPoint(Reach))
                    {
                        return;
                    }
                }
                else if (Flat > Reach || (Math.Abs(Offset.Z) > Reach
                    && (Waypoint == Segment.Polyline.Count - 1 || !Owner.Movement.ReachedStairWaypoint(Segment.Polyline[Waypoint]))))
                {
                    return;
                }

                Waypoint++;
            }
        }

        // A walk that comes to rest is over once its walker stands at the last point, even when the ground there isn't at the height the path expected: the feet stand on a step
        // above the slope the path follows, or the ground of the path is gone, as a bridge that broke on the way.
        private bool IsAtLastPoint(float Reach)
        {
            Vector3 LastPoint = Segment.Polyline[Segment.Polyline.Count - 1];
            if (IsAtGroundDestination(Owner.Position, LastPoint, Reach))
            {
                return true;
            }

            float FlatDistance = new Vector2(LastPoint.X - Owner.Position.X, LastPoint.Y - Owner.Position.Y).Length();
            return StopsAtEnd && FlatDistance <= Reach && (Owner.Movement.Swimming.Active || Owner.Movement.IsGroundedForCombat());
        }

        private float StrengthFor(PathSegment Segment)
        {
            float Strength = 1f;
            switch (Segment.Kind)
            {
                case Traversal.Run:
                    Strength = 1.75f;
                    break;

                case Traversal.Crouch:
                    Strength = 0.5f;
                    break;

                case Traversal.Crawl:
                    Strength = 0.35f;
                    break;

                case Traversal.Slide:
                    Strength = 2f;
                    break;

                case Traversal.Swim:
                    Strength = 0.65f * Owner.Movement.SwimPace;
                    if (Owner.Movement.Swimming.Active)
                    {
                        Strength = 1f;
                    }
                    break;
            }

            if (Segment.Surface == NavArea.ShallowWater)
            {
                Strength *= 0.6f;
            }

            return Strength;
        }
    }

    public class LinkController : TraversalController
    {
        private readonly float Speed;
        private readonly float Arc;
        private readonly float Length;
        private float Travelled;

        protected LinkController(PlayerCharacter Owner, PathSegment Segment, float Speed, float Arc)
            : base(Owner, Segment)
        {
            this.Speed = Speed;
            this.Arc = Arc;
            Length = Measure(Segment.Polyline);
        }

        public override bool Tick(double DeltaTime)
        {
            if (Segment.Polyline.Count == 0)
            {
                return true;
            }

            Vector3 End = Segment.Polyline[Segment.Polyline.Count - 1];
            if (Length < 0.001f)
            {
                Owner.Movement.StepBody(End - Owner.Position);
                return true;
            }

            Travelled += Speed * (float)DeltaTime;
            if (Travelled >= Length)
            {
                Owner.Movement.StepBody(End - Owner.Position);
                return true;
            }

            float Along = Travelled / Length;
            Vector3 At = PointAt(Travelled);
            At.Z += (float)Math.Sin(Along * Math.PI) * Arc;
            Owner.Movement.StepBody(At - Owner.Position);
            return false;
        }

        private Vector3 PointAt(float Distance)
        {
            float Left = Distance;
            for (int P = 1; P < Segment.Polyline.Count; P++)
            {
                Vector3 Previous = Segment.Polyline[P - 1];
                Vector3 Point = Segment.Polyline[P];
                float Edge = Vector3.Distance(Previous, Point);
                if (Left <= Edge || P == Segment.Polyline.Count - 1)
                {
                    float Blend;
                    if (Edge < 0.001f)
                    {
                        Blend = 1f;
                    }
                    else
                    {
                        Blend = Left / Edge;
                    }
                    if (Blend > 1f)
                    {
                        Blend = 1f;
                    }

                    return Vector3.Lerp(Previous, Point, Blend);
                }

                Left -= Edge;
            }

            return Segment.Polyline[Segment.Polyline.Count - 1];
        }

        private static float Measure(List<Vector3> Polyline)
        {
            float Total = 0f;
            for (int P = 1; P < Polyline.Count; P++)
            {
                Total += Vector3.Distance(Polyline[P - 1], Polyline[P]);
            }

            return Total;
        }
    }

    public class JumpController : LinkController
    {
        public JumpController(PlayerCharacter Owner, PathSegment Segment)
            : base(Owner, Segment, 40f, 16f)
        {
        }
    }

    public class LeapController : LinkController
    {
        public LeapController(PlayerCharacter Owner, PathSegment Segment)
            : base(Owner, Segment, 55f, 28f)
        {
        }
    }

    public class ParkourController : TraversalController
    {
        bool Started;
        ParkourMotion Motion;

        protected ParkourController(PlayerCharacter Owner, PathSegment Segment)
            : base(Owner, Segment)
        {
        }

        public override bool Tick(double DeltaTime)
        {
            if (!Started)
            {
                Started = true;
                if (Owner.Movement.BodyPhysics == null || !Owner.Movement.BodyPhysics.TryParkourLink(Owner, Segment))
                {
                    Failed = true;
                    return true;
                }
                Motion = Owner.Movement.Parkour;
            }
            if (Owner.Movement.Parkour != Motion || Motion.Phase == ParkourPhase.Cancelled)
            {
                Failed = true;
                return true;
            }
            return Motion.Phase == ParkourPhase.Complete;
        }
    }

    public class LeapOverController : ParkourController
    {
        public LeapOverController(PlayerCharacter Owner, PathSegment Segment)
            : base(Owner, Segment)
        {
        }
    }

    public class JumpPadController : LinkController
    {
        public JumpPadController(PlayerCharacter Owner, PathSegment Segment)
            : base(Owner, Segment, 70f, 40f)
        {
        }
    }

    public class LadderController : TraversalController
    {
        const float ClimbSpeed = 12f;
        int Waypoint;

        public LadderController(PlayerCharacter Owner, PathSegment Segment)
            : base(Owner, Segment)
        {
            if (Segment.Polyline.Count >= 2)
            {
                Vector3 Lower = Segment.Polyline[0];
                Vector3 Upper = Segment.Polyline[Segment.Polyline.Count - 1];
                Owner.Animation.LadderDescending = Lower.Z > Upper.Z;
                if (Owner.Animation.LadderDescending)
                {
                    Vector3 Start = Lower;
                    Lower = Upper;
                    Upper = Start;
                }
                Vector3 Along = Upper - Lower;
                if (Along.X * Along.X + Along.Y * Along.Y > .01f)
                {
                    Owner.RotationMatrix = Matrix.CreateRotationY(MathF.Atan2(Along.X, Along.Y));
                }
            }
        }

        public override bool Tick(double DeltaTime)
        {
            float Remaining = ClimbSpeed * Owner.Movement.ClimbPace * Convert.ToSingle(DeltaTime);
            while (Waypoint < Segment.Polyline.Count && Remaining > 0f)
            {
                Vector3 Target = Segment.Polyline[Waypoint];
                Vector3 From = Owner.Position;
                Vector3 Offset = Target - From;
                float Distance = Offset.Length();
                float Step = Math.Min(Remaining, Distance);
                Vector3 Next = Target;
                if (Distance > Step)
                {
                    Next = From + Offset * (Step / Distance);
                }

                PhysicsManager Physics = Owner.Movement.BodyPhysics;
                if (Physics != null && Physics.Drives(Owner))
                {
                    if (!Physics.IsTraversalStepClear(Owner, From, Next))
                    {
                        Failed = true;
                        break;
                    }
                    Physics.MoveTraversalBody(Owner, Next);
                }
                else
                {
                    Owner.Movement.StepBody(Next - From);
                    if (Vector3.DistanceSquared(Owner.Position, Next) > .01f)
                    {
                        Failed = true;
                        break;
                    }
                }

                if (Distance <= Step)
                {
                    Waypoint++;
                }
                Remaining -= Step;
            }

            if (Failed || Waypoint >= Segment.Polyline.Count)
            {
                Owner.Movement.CurrentPose = Pose.Stand;
                return true;
            }
            return false;
        }
    }

    public class RopeController : LinkController
    {
        public RopeController(PlayerCharacter Owner, PathSegment Segment)
            : base(Owner, Segment, 10f * Owner.Movement.ClimbPace, 0f)
        {
        }
    }

    public class WallRunController : LinkController
    {
        public WallRunController(PlayerCharacter Owner, PathSegment Segment)
            : base(Owner, Segment, 36f * Owner.Movement.WallRunPace, 0f)
        {
        }
    }

    public class WallClimbController : LinkController
    {
        public WallClimbController(PlayerCharacter Owner, PathSegment Segment)
            : base(Owner, Segment, 10f * Owner.Movement.ClimbPace, 0f)
        {
        }
    }

    public class LedgeClimbController : ParkourController
    {
        public LedgeClimbController(PlayerCharacter Owner, PathSegment Segment)
            : base(Owner, Segment)
        {
        }
    }
}
