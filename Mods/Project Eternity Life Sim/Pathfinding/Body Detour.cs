using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // In a real-time fight everybody moves all the time. Instead of taking the others out of the ground, which bakes it again for each way, the way of a combatant goes a step aside next to
    // each of them.
    public static class BodyDetour
    {
        // As far aside as their bodies need, or closer where there is less room. False when there is none, as in a narrow passage.
        public static bool StepAside(MapInfo Chunk, List<PathSegment> ListSegment, PlayerCharacter Walker, PlayerCharacter OtherCombatant)
        {
            Vector3 Body = CombatFrame.PositionIn(OtherCombatant, Chunk);
            return StepAside(Chunk, ListSegment, Body, ActionCombat.GetBodyDistance(Walker, OtherCombatant)) || StepAside(Chunk, ListSegment, Body, NavCut.DefaultRadius + NavMeshLimits.AgentRadius);
        }

        // The body is in the frame of the chunk of the way, and the way stays this far from it. The way has a point at least every cell on the ground.
        public static bool StepAside(MapInfo Chunk, List<PathSegment> ListSegment, Vector3 Body, float Room)
        {
            SharedPathMesh Paths = LocalPathQuery.GetMesh(Chunk);
            foreach (PathSegment ActiveSegment in ListSegment)
            {
                bool IsOnFoot = ActiveSegment.Kind == Traversal.Walk || ActiveSegment.Kind == Traversal.Run;
                if (IsOnFoot && !StepAside(Paths, Chunk, ActiveSegment.Polyline, Body, Room))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool IsAgainst(Vector3 Point, Vector3 Body, float Room)
        {
            return Vector2.Distance(new Vector2(Point.X, Point.Y), new Vector2(Body.X, Body.Y)) < Room && Math.Abs(Point.Z - Body.Z) < NavMeshLimits.StandingHeight;
        }

        private static bool StepAside(SharedPathMesh Paths, MapInfo Chunk, List<Vector3> ListPoint, Vector3 Body, float Room)
        {
            // The first point is where the walker stands.
            int NearestPoint = -1;
            float NearestDistance = Room;
            for (int P = 1; P < ListPoint.Count; P++)
            {
                float Distance = Vector2.Distance(new Vector2(ListPoint[P].X, ListPoint[P].Y), new Vector2(Body.X, Body.Y));
                if (IsAgainst(ListPoint[P], Body, Room) && Distance < NearestDistance)
                {
                    NearestDistance = Distance;
                    NearestPoint = P;
                }
            }

            // It goes as far as one that stands at the end of its way.
            if (NearestPoint < 0 || IsAgainst(ListPoint[ListPoint.Count - 1], Body, Room))
            {
                return true;
            }

            Vector3 Heading = ListPoint[Math.Min(NearestPoint + 1, ListPoint.Count - 1)] - ListPoint[NearestPoint - 1];
            Vector2 Side = new Vector2(-Heading.Y, Heading.X);
            if (Side.LengthSquared() < .0001f)
            {
                return true;
            }

            Side.Normalize();
            Vector3 FromBody = ListPoint[NearestPoint] - Body;
            if (Side.X * FromBody.X + Side.Y * FromBody.Y < 0f)
            {
                Side = -Side;
            }

            return MoveAside(Paths, Chunk, ListPoint, Body, Room, Side) || MoveAside(Paths, Chunk, ListPoint, Body, Room, -Side);
        }

        // The points next to the body go around it on that side. False, without moving any, when one of them would leave the ground.
        private static bool MoveAside(SharedPathMesh Paths, MapInfo Chunk, List<Vector3> ListPoint, Vector3 Body, float Room, Vector2 Side)
        {
            List<Vector3> ListMovedPoint = new List<Vector3>(ListPoint);
            for (int P = 1; P < ListPoint.Count; P++)
            {
                if (!IsAgainst(ListPoint[P], Body, Room))
                {
                    continue;
                }

                Vector2 FromBody = new Vector2(ListPoint[P].X - Body.X, ListPoint[P].Y - Body.Y);
                float SideDistance = Vector2.Dot(FromBody, Side);
                float AlongSquared = FromBody.LengthSquared() - SideDistance * SideDistance;
                float Shift = MathF.Sqrt(MathF.Max(0f, Room * Room - AlongSquared)) - SideDistance;
                Vector3 MovedPoint = ListPoint[P] + new Vector3(Side * Shift, 0f);
                if (!Paths.PutOnGround(Chunk, ref MovedPoint))
                {
                    return false;
                }

                ListMovedPoint[P] = MovedPoint;
            }

            ListPoint.Clear();
            ListPoint.AddRange(ListMovedPoint);
            return true;
        }
    }
}
