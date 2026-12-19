using System;
using System.Collections.Generic;
using System.Numerics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// One directed piece of the racing line, in simulation space: a trapezoid from StartLocation to EndLocation
    /// with a half width on each side of each end. Perpendicular is horizontal, on a ship's LocalY side when it faces along the segment,
    /// and the Left widths are on that side. A jump segment crosses a gap the ships fly over. The segment leads to the checkpoint TargetCheckpointIndex.
    /// The bots draw the next segment by its weight in ListNextWeight, a jump first; a next segment weighted 0 is never drawn.
    /// ListNextCost holds each next segment's path cost to its checkpoint, for the bots that take the cheapest way.
    /// </summary>
    public class TrackSegment
    {
        /// <summary>
        /// Progress after which the desired direction starts turning toward the next segment.
        /// </summary>
        private const float TurnBlendStart = 0.75f;

        public readonly Vector3 StartLocation;
        public readonly Vector3 EndLocation;
        public readonly Vector3 Span;
        public readonly Vector3 Direction;
        public readonly Vector3 Perpendicular;
        /// <summary>
        /// Length of Span and the inverse of its square, kept for the bots' many progress and inside checks.
        /// </summary>
        private readonly float SpanLength;
        private readonly float SpanInverseLengthSquared;
        public readonly float StartLeftWidth;
        public readonly float StartRightWidth;
        public readonly float EndLeftWidth;
        public readonly float EndRightWidth;
        public readonly bool IsJump;
        public readonly int TargetCheckpointIndex;
        public readonly List<TrackSegment> ListNextSegment;
        public readonly List<int> ListNextWeight;
        public readonly List<float> ListNextCost;
        public readonly Dictionary<TrackSegment, TrackJunction> DicJunctionByNextSegment;

        public TrackSegment(Vector3 StartLocation, Vector3 EndLocation, float StartLeftWidth, float StartRightWidth, float EndLeftWidth, float EndRightWidth, bool IsJump, int TargetCheckpointIndex)
        {
            this.StartLocation = StartLocation;
            this.EndLocation = EndLocation;
            this.StartLeftWidth = StartLeftWidth;
            this.StartRightWidth = StartRightWidth;
            this.EndLeftWidth = EndLeftWidth;
            this.EndRightWidth = EndRightWidth;
            this.IsJump = IsJump;
            this.TargetCheckpointIndex = TargetCheckpointIndex;

            Span = EndLocation - StartLocation;
            SpanLength = Span.Length();
            SpanInverseLengthSquared = 1f / Span.LengthSquared();
            Direction = Vector3.Normalize(Span);
            Perpendicular = Vector3.Normalize(Vector3.Cross(Vector3.UnitZ, new Vector3(Direction.X, Direction.Y, 0f)));
            ListNextSegment = new List<TrackSegment>();
            ListNextWeight = new List<int>();
            ListNextCost = new List<float>();
            DicJunctionByNextSegment = new Dictionary<TrackSegment, TrackJunction>();
        }

        /// <summary>
        /// Fraction of the segment reached by the point's projection on Span. Not clamped.
        /// </summary>
        public float GetProgress(Vector3 Point)
        {
            return Vector3.Dot(Point - StartLocation, Span) * SpanInverseLengthSquared;
        }

        public Vector3 GetLocation(float Progress)
        {
            return StartLocation + Span * Progress;
        }

        /// <summary>
        /// Distance from the center line, positive on the Left side.
        /// </summary>
        public float GetLateralOffset(Vector3 Point)
        {
            return Vector3.Dot(Point - StartLocation, Perpendicular);
        }

        public float GetHalfWidth(float Progress, bool IsLeftSide)
        {
            if (IsLeftSide)
            {
                return StartLeftWidth + (EndLeftWidth - StartLeftWidth) * Progress;
            }

            return StartRightWidth + (EndRightWidth - StartRightWidth) * Progress;
        }

        /// <summary>
        /// Height of the center line where the point projects on it.
        /// </summary>
        public float GetHeight(Vector3 Point)
        {
            return StartLocation.Z + Span.Z * Math.Clamp(GetProgress(Point), 0f, 1f);
        }

        /// <summary>
        /// Inside the start and end planes and between the two sides, each pushed out by Margin.
        /// </summary>
        public bool IsInside(Vector3 Point, float Margin)
        {
            float Progress = GetProgress(Point);

            if (Progress * SpanLength < -Margin || (Progress - 1f) * SpanLength > Margin)
            {
                return false;
            }

            float LateralOffset = GetLateralOffset(Point);
            float HalfWidth = GetHalfWidth(Math.Clamp(Progress, 0f, 1f), LateralOffset > 0f);

            return MathF.Abs(LateralOffset) <= HalfWidth + Margin;
        }

        public Vector3 GetStartLeftCorner()
        {
            return StartLocation + Perpendicular * StartLeftWidth;
        }

        public Vector3 GetStartRightCorner()
        {
            return StartLocation - Perpendicular * StartRightWidth;
        }

        public Vector3 GetEndLeftCorner()
        {
            return EndLocation + Perpendicular * EndLeftWidth;
        }

        public Vector3 GetEndRightCorner()
        {
            return EndLocation - Perpendicular * EndRightWidth;
        }

        /// <summary>
        /// Whether the move crosses the start line, seen from above.
        /// </summary>
        public bool IsStartCrossedBy(Vector3 PreviousLocation, Vector3 CurrentLocation)
        {
            Vector3 Intersection;

            return PlanarGeometry.GetSegmentIntersection(PreviousLocation, CurrentLocation, GetStartLeftCorner(), GetStartRightCorner(), out Intersection);
        }

        /// <summary>
        /// Whether the move crosses one of the four sides of the trapezoid, seen from above.
        /// </summary>
        public bool IsBorderCrossedBy(Vector3 PreviousLocation, Vector3 CurrentLocation)
        {
            Vector3 StartLeft = GetStartLeftCorner();
            Vector3 StartRight = GetStartRightCorner();
            Vector3 EndRight = GetEndRightCorner();
            Vector3 EndLeft = GetEndLeftCorner();
            Vector3 Intersection;

            return PlanarGeometry.GetSegmentIntersection(PreviousLocation, CurrentLocation, StartLeft, StartRight, out Intersection)
                || PlanarGeometry.GetSegmentIntersection(PreviousLocation, CurrentLocation, StartRight, EndRight, out Intersection)
                || PlanarGeometry.GetSegmentIntersection(PreviousLocation, CurrentLocation, EndRight, EndLeft, out Intersection)
                || PlanarGeometry.GetSegmentIntersection(PreviousLocation, CurrentLocation, EndLeft, StartLeft, out Intersection);
        }

        /// <summary>
        /// The segment's direction, blended into the next segment's over the last quarter of the segment.
        /// </summary>
        public Vector3 GetDesiredDirection(TrackSegment NextSegment, Vector3 Location)
        {
            float Progress = Math.Clamp(GetProgress(Location), 0f, 1f);
            float NextWeight = 4f * Math.Clamp(Progress - TurnBlendStart, 0f, 1f - TurnBlendStart);
            Vector3 DesiredDirection = Direction * (1f - NextWeight) + NextSegment.Direction * NextWeight;

            float LengthSquared = DesiredDirection.LengthSquared();
            if (LengthSquared < 1e-8f)
            {
                return Vector3.Zero;
            }

            return DesiredDirection / MathF.Sqrt(LengthSquared);
        }

        /// <summary>
        /// Point of the segment's surface nearest the given point.
        /// </summary>
        public Vector3 GetClosestLocation(Vector3 Point)
        {
            float Progress = Math.Clamp(GetProgress(Point), 0f, 1f);
            float LateralOffset = GetLateralOffset(Point);
            float HalfWidth = GetHalfWidth(Progress, LateralOffset > 0f);

            return GetLocation(Progress) + Perpendicular * Math.Clamp(LateralOffset, -HalfWidth, HalfWidth);
        }
    }
}
