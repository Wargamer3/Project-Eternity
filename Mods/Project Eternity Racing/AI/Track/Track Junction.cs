using System;
using System.Collections.Generic;
using System.Numerics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Where a segment leads into one of its next segments: halfway between the first segment's end and the next segment's start,
    /// the track object where the two links meet.
    /// The outer corner is the wedge left open on the outside of the turn. The intersection is where the two segments' edges cross,
    /// normally the inside corner, kept at the junction's height. When the next segment starts away from the first one's end,
    /// the area between the first segment's end line and the next segment's start line joins them, as the path node joins two reach specs.
    /// </summary>
    public class TrackJunction
    {
        private const float StraightCosine = 0.9999f;

        public readonly Vector3 JunctionLocation;
        public readonly Vector3 FirstOuterCorner;
        public readonly Vector3 NextOuterCorner;
        public readonly bool HasIntersection;
        public readonly Vector3 IntersectionLocation;
        private readonly Vector3 FirstEndRightCorner;
        private readonly Vector3 FirstEndLeftCorner;
        private readonly Vector3 NextStartRightCorner;
        private readonly Vector3 NextStartLeftCorner;

        public TrackJunction(TrackSegment FirstSegment, TrackSegment NextSegment)
        {
            JunctionLocation = (FirstSegment.EndLocation + NextSegment.StartLocation) * 0.5f;
            FirstEndRightCorner = FirstSegment.GetEndRightCorner();
            FirstEndLeftCorner = FirstSegment.GetEndLeftCorner();
            NextStartRightCorner = NextSegment.GetStartRightCorner();
            NextStartLeftCorner = NextSegment.GetStartLeftCorner();

            if (Vector3.Dot(FirstSegment.Perpendicular, NextSegment.EndLocation - NextSegment.StartLocation) > 0f)
            {
                NextOuterCorner = NextSegment.GetStartRightCorner();
                FirstOuterCorner = FirstSegment.GetEndRightCorner();
            }
            else
            {
                NextOuterCorner = NextSegment.GetStartLeftCorner();
                FirstOuterCorner = FirstSegment.GetEndLeftCorner();
            }

            if (IsStraight(FirstSegment, NextSegment))
            {
                HasIntersection = true;
                IntersectionLocation = GetStraightIntersection(FirstSegment, NextSegment);
            }
            else
            {
                Vector3 FarthestIntersection;
                HasIntersection = GetFarthestEdgeIntersection(FirstSegment, NextSegment, out FarthestIntersection);
                IntersectionLocation = new Vector3(FarthestIntersection.X, FarthestIntersection.Y, JunctionLocation.Z);
            }
        }

        public bool IsInOuterCorner(Vector3 Point)
        {
            return PlanarGeometry.IsInTriangle(Point, JunctionLocation, NextOuterCorner, FirstOuterCorner);
        }

        /// <summary>
        /// Whether the point, seen from above, is between the first segment's end line and the next segment's start line.
        /// </summary>
        public bool IsBetweenSegments(Vector3 Point)
        {
            return PlanarGeometry.IsInTriangle(Point, FirstEndRightCorner, FirstEndLeftCorner, NextStartLeftCorner)
                || PlanarGeometry.IsInTriangle(Point, FirstEndRightCorner, NextStartLeftCorner, NextStartRightCorner);
        }

        /// <summary>
        /// Whether the move crosses the line from the junction to the intersection, into the next segment.
        /// </summary>
        public bool IsCrossedBy(Vector3 PreviousLocation, Vector3 CurrentLocation)
        {
            Vector3 Intersection;

            return HasIntersection && PlanarGeometry.GetSegmentIntersection(PreviousLocation, CurrentLocation, JunctionLocation, IntersectionLocation, out Intersection);
        }

        /// <summary>
        /// From 1 when the ray crosses at the junction to 1.5 when it crosses at the intersection, 0 when it misses.
        /// </summary>
        public float GetForwardRayFacing(Vector3 RayStart, Vector3 RayEnd)
        {
            Vector3 Intersection;
            if (!HasIntersection || !PlanarGeometry.GetSegmentIntersection(RayStart, RayEnd, JunctionLocation, IntersectionLocation, out Intersection))
            {
                return 0f;
            }

            return 1f + 0.5f * PlanarGeometry.GetDistanceSquared(Intersection, JunctionLocation) / PlanarGeometry.GetDistanceSquared(IntersectionLocation, JunctionLocation);
        }

        private static bool IsStraight(TrackSegment FirstSegment, TrackSegment NextSegment)
        {
            Vector2 FirstDirection = Vector2.Normalize(new Vector2(FirstSegment.Span.X, FirstSegment.Span.Y));
            Vector2 NextDirection = Vector2.Normalize(new Vector2(NextSegment.Span.X, NextSegment.Span.Y));

            return Vector2.Dot(FirstDirection, NextDirection) >= StraightCosine;
        }

        /// <summary>
        /// On the side with the wider opening, at the junction.
        /// </summary>
        private Vector3 GetStraightIntersection(TrackSegment FirstSegment, TrackSegment NextSegment)
        {
            float RightWidth = MathF.Min(FirstSegment.EndRightWidth, NextSegment.StartRightWidth);
            float LeftWidth = MathF.Min(FirstSegment.EndLeftWidth, NextSegment.StartLeftWidth);

            if (RightWidth > LeftWidth)
            {
                return JunctionLocation - FirstSegment.Perpendicular * RightWidth;
            }

            return JunctionLocation + FirstSegment.Perpendicular * LeftWidth;
        }

        /// <summary>
        /// Crossings of the first segment's end line and sides with the next segment's start line and sides, the end line never with the start line.
        /// The one farthest from the junction is kept.
        /// </summary>
        private bool GetFarthestEdgeIntersection(TrackSegment FirstSegment, TrackSegment NextSegment, out Vector3 FarthestIntersection)
        {
            Vector3 FirstStartRight = FirstSegment.GetStartRightCorner();
            Vector3 FirstStartLeft = FirstSegment.GetStartLeftCorner();
            Vector3 FirstEndRight = FirstSegment.GetEndRightCorner();
            Vector3 FirstEndLeft = FirstSegment.GetEndLeftCorner();
            Vector3 NextStartRight = NextSegment.GetStartRightCorner();
            Vector3 NextStartLeft = NextSegment.GetStartLeftCorner();
            Vector3 NextEndRight = NextSegment.GetEndRightCorner();
            Vector3 NextEndLeft = NextSegment.GetEndLeftCorner();

            List<Vector3> ListFirstEdgeCorner = new List<Vector3>();
            List<Vector3> ListNextEdgeCorner = new List<Vector3>();

            AddEdgePair(ListFirstEdgeCorner, ListNextEdgeCorner, FirstEndRight, FirstEndLeft, NextStartRight, NextEndRight);
            AddEdgePair(ListFirstEdgeCorner, ListNextEdgeCorner, FirstEndRight, FirstEndLeft, NextStartLeft, NextEndLeft);
            AddEdgePair(ListFirstEdgeCorner, ListNextEdgeCorner, FirstStartRight, FirstEndRight, NextStartRight, NextStartLeft);
            AddEdgePair(ListFirstEdgeCorner, ListNextEdgeCorner, FirstStartRight, FirstEndRight, NextStartRight, NextEndRight);
            AddEdgePair(ListFirstEdgeCorner, ListNextEdgeCorner, FirstStartRight, FirstEndRight, NextStartLeft, NextEndLeft);
            AddEdgePair(ListFirstEdgeCorner, ListNextEdgeCorner, FirstStartLeft, FirstEndLeft, NextStartRight, NextStartLeft);
            AddEdgePair(ListFirstEdgeCorner, ListNextEdgeCorner, FirstStartLeft, FirstEndLeft, NextStartRight, NextEndRight);
            AddEdgePair(ListFirstEdgeCorner, ListNextEdgeCorner, FirstStartLeft, FirstEndLeft, NextStartLeft, NextEndLeft);

            bool HasEdgeIntersection = false;
            float FarthestDistanceSquared = -1f;
            FarthestIntersection = JunctionLocation;

            for (int E = 0; E < ListFirstEdgeCorner.Count; E += 2)
            {
                Vector3 EdgeIntersection;
                if (PlanarGeometry.GetSegmentIntersection(ListFirstEdgeCorner[E], ListFirstEdgeCorner[E + 1], ListNextEdgeCorner[E], ListNextEdgeCorner[E + 1], out EdgeIntersection))
                {
                    float DistanceSquared = PlanarGeometry.GetDistanceSquared(EdgeIntersection, JunctionLocation);
                    if (DistanceSquared > FarthestDistanceSquared)
                    {
                        FarthestDistanceSquared = DistanceSquared;
                        FarthestIntersection = EdgeIntersection;
                        HasEdgeIntersection = true;
                    }
                }
            }

            return HasEdgeIntersection;
        }

        /// <summary>
        /// Each edge is stored as its two corners in a row.
        /// </summary>
        private static void AddEdgePair(List<Vector3> ListFirstEdgeCorner, List<Vector3> ListNextEdgeCorner, Vector3 FirstEdgeStart, Vector3 FirstEdgeEnd, Vector3 NextEdgeStart, Vector3 NextEdgeEnd)
        {
            ListFirstEdgeCorner.Add(FirstEdgeStart);
            ListFirstEdgeCorner.Add(FirstEdgeEnd);
            ListNextEdgeCorner.Add(NextEdgeStart);
            ListNextEdgeCorner.Add(NextEdgeEnd);
        }
    }
}
