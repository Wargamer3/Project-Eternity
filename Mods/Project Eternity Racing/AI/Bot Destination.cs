using System;
using System.Numerics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Point the bot steers toward. Each frame it moves ahead along the path's center lines while the ship can still see it,
    /// then shifts toward the inside of the coming turn. When it can no longer be seen, it holds and the look-ahead moves back one step.
    /// </summary>
    public class BotDestination
    {
        /// <summary>
        /// Distance between the points checked along a line of sight.
        /// </summary>
        public const float VisibilitySampleSpacing = 250f;

        public Vector3 Location;
        private readonly BotPath Path;
        private readonly AIConstants AI;
        private readonly BotConstants Bot;
        private readonly Vector3 VehicleBoundingBox;

        public BotDestination(BotPath Path, AIConstants AI, BotConstants Bot, Vector3 VehicleBoundingBox)
        {
            this.Path = Path;
            this.AI = AI;
            this.Bot = Bot;
            this.VehicleBoundingBox = VehicleBoundingBox;

            Location = Path.DestinationSegment.EndLocation;
        }

        public void Update(Vector3 Nose, Vector3 Wing)
        {
            if (Path.CurrentSegmentIndex == Path.DestinationSegmentIndex)
            {
                Path.LookAhead = MathF.Max(Path.LookAhead, Math.Clamp(Path.CurrentSegment.GetProgress(Nose), 0f, 1f));
            }

            int AimSegmentIndex;
            float AimProgress;
            Vector3 AimLocation = GetLookAheadLocation(out AimSegmentIndex, out AimProgress);

            if (AimProgress > 0f)
            {
                AimLocation = GetCorridorAimLocation(AimSegmentIndex, AimLocation, AimProgress, Nose);
            }

            if (IsVisible(Nose, AimLocation, Wing))
            {
                Path.LookAhead = AimProgress;
                Path.DestinationSegmentIndex = AimSegmentIndex;
                Location = AimLocation;
                return;
            }

            Vector3 HeldLocation = Path.DestinationSegment.GetLocation(Path.LookAhead);

            if (Path.LookAhead > 0f)
            {
                HeldLocation = GetCorridorAimLocation(Path.DestinationSegmentIndex, HeldLocation, Path.LookAhead, Nose);
            }

            if (!IsVisible(Nose, HeldLocation, Wing))
            {
                MoveLookAheadBack(Nose);
            }

            Location = HeldLocation;
        }

        /// <summary>
        /// Moves the look-ahead by at least LookaheadDistance on the destination segment. Past its end, the aim is the start of the next segment.
        /// </summary>
        private Vector3 GetLookAheadLocation(out int AimSegmentIndex, out float AimProgress)
        {
            TrackSegment DestinationSegment = Path.DestinationSegment;
            AimProgress = GetAdvancedLookAhead(DestinationSegment, Path.LookAhead);

            if (AimProgress <= 1f)
            {
                AimSegmentIndex = Path.DestinationSegmentIndex;
                return DestinationSegment.GetLocation(AimProgress);
            }

            AimProgress = 0f;

            if (Path.DestinationSegmentIndex + 1 < Path.ListPathSegment.Count)
            {
                AimSegmentIndex = Path.DestinationSegmentIndex + 1;
                return Path.ListPathSegment[AimSegmentIndex].StartLocation;
            }

            AimSegmentIndex = Path.ListPathSegment.Count - 1;
            return DestinationSegment.EndLocation;
        }

        private float GetAdvancedLookAhead(TrackSegment DestinationSegment, float LookAhead)
        {
            float Length = DestinationSegment.Span.Length();

            if (Length * Bot.LookAheadIncrement < AI.LookaheadDistance)
            {
                return LookAhead + AI.LookaheadDistance / Length;
            }

            return LookAhead + Bot.LookAheadIncrement;
        }

        /// <summary>
        /// On the current segment, aims straight at the next segment's end when that line stays on the segment.
        /// Otherwise, and on the next and destination segments, moves the aim toward the inside of the coming turn,
        /// keeping the ship's half length from the edge.
        /// </summary>
        private Vector3 GetCorridorAimLocation(int AimSegmentIndex, Vector3 AimLocation, float AimProgress, Vector3 Nose)
        {
            TrackSegment CurrentSegment = Path.CurrentSegment;
            TrackSegment NextSegment = Path.ListPathSegment[Path.CurrentSegmentIndex + 1];
            float ClampedProgress = Math.Clamp(AimProgress, 0f, 1f);

            if (AimSegmentIndex == Path.CurrentSegmentIndex)
            {
                Vector3 CutLocation = GetLinePlaneIntersection(Nose, NextSegment.EndLocation, AimLocation, CurrentSegment.Direction);
                if (CurrentSegment.IsInside(CutLocation, 0f))
                {
                    return new Vector3(CutLocation.X, CutLocation.Y, CurrentSegment.GetHeight(CutLocation));
                }

                if (Vector3.Dot(CurrentSegment.Direction, NextSegment.Direction) < 0f)
                {
                    return AimLocation;
                }

                Vector3 InsideLocation = GetInsideLocation(CurrentSegment, NextSegment, CurrentSegment, AimLocation, ClampedProgress);
                return new Vector3(InsideLocation.X, InsideLocation.Y, CurrentSegment.GetHeight(InsideLocation));
            }

            if (AimSegmentIndex == Path.CurrentSegmentIndex + 1)
            {
                return GetInsideLocation(CurrentSegment, NextSegment, NextSegment, AimLocation, ClampedProgress);
            }

            if (AimSegmentIndex == Path.DestinationSegmentIndex)
            {
                return GetInsideLocation(CurrentSegment, Path.DestinationSegment, Path.DestinationSegment, AimLocation, ClampedProgress);
            }

            return AimLocation;
        }

        /// <summary>
        /// The turn's side is where TurnSegment heads seen from the current segment. The aim moves that way across WidthSegment.
        /// </summary>
        private Vector3 GetInsideLocation(TrackSegment CurrentSegment, TrackSegment TurnSegment, TrackSegment WidthSegment, Vector3 AimLocation, float Progress)
        {
            bool IsLeftTurn = Vector3.Dot(CurrentSegment.Perpendicular, TurnSegment.Direction) > 0f;
            float Side = -1f;

            if (IsLeftTurn)
            {
                Side = 1f;
            }

            float InsideOffset = (WidthSegment.GetHalfWidth(Progress, IsLeftTurn) - VehicleBoundingBox.X) * Side * Bot.TrackWidthAdjustment;

            return AimLocation + WidthSegment.Perpendicular * InsideOffset;
        }

        /// <summary>
        /// Where the line from LineStart through LineEnd crosses the plane through PlaneLocation facing PlaneNormal.
        /// </summary>
        private static Vector3 GetLinePlaneIntersection(Vector3 LineStart, Vector3 LineEnd, Vector3 PlaneLocation, Vector3 PlaneNormal)
        {
            Vector3 LineSpan = LineEnd - LineStart;
            float LineFraction = Vector3.Dot(PlaneNormal, PlaneLocation - LineStart) / Vector3.Dot(PlaneNormal, LineSpan);

            return LineStart + LineSpan * LineFraction;
        }

        /// <summary>
        /// The native bot casts against the level, whose walls bound its tracks. Here the AI tunnels bound the track,
        /// so the line from the nose to the location, both moved half the ship's length toward the location's side,
        /// must stay on the path once it has reached it.
        /// </summary>
        private bool IsVisible(Vector3 Nose, Vector3 TargetLocation, Vector3 Wing)
        {
            float Side = -1f;

            if (Vector3.Dot(Wing, TargetLocation - Nose) > 0f)
            {
                Side = 1f;
            }

            Vector3 SideOffset = Wing * (VehicleBoundingBox.X * 0.5f * Side);
            Vector3 LineStart = Nose + SideOffset;
            Vector3 LineSpan = TargetLocation - Nose;
            float LineLength = LineSpan.Length();
            bool HasReachedPath = false;
            float SampleDistance = 0f;

            while (SampleDistance < LineLength)
            {
                bool IsSampleOnPath = Path.IsOnPath(LineStart + LineSpan * (SampleDistance / LineLength));

                if (IsSampleOnPath)
                {
                    HasReachedPath = true;
                }
                else if (HasReachedPath)
                {
                    return false;
                }

                SampleDistance += VisibilitySampleSpacing;
            }

            return Path.IsOnPath(LineStart + LineSpan);
        }

        /// <summary>
        /// Moves the look-ahead back one increment, into the previous segment when it passes the start, but never behind the nose.
        /// </summary>
        private void MoveLookAheadBack(Vector3 Nose)
        {
            float BackedLookAhead = Path.LookAhead - Bot.LookAheadIncrement;
            int BackedSegmentIndex = Path.DestinationSegmentIndex;

            if (BackedLookAhead < 0f)
            {
                BackedLookAhead += 1f;
                BackedSegmentIndex = Math.Max(BackedSegmentIndex - 1, 0);
            }

            if (BackedSegmentIndex == Path.CurrentSegmentIndex)
            {
                BackedLookAhead = MathF.Max(BackedLookAhead, Math.Clamp(Path.CurrentSegment.GetProgress(Nose), 0f, 1f));
            }

            Path.LookAhead = BackedLookAhead;
            Path.DestinationSegmentIndex = BackedSegmentIndex;
        }
    }
}
