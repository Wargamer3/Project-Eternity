using System.Collections.Generic;
using System.Numerics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Path segment a predicted trajectory is on. Each step either stays on that segment or its junctions,
    /// moves on to the next segment, or leaves the track.
    /// </summary>
    public class PredictedTrackPosition
    {
        public int SegmentIndex;
        private readonly BotPath Path;
        private readonly float TrackMargin;

        public PredictedTrackPosition(BotPath Path, AIConstants AI)
        {
            this.Path = Path;

            TrackMargin = AI.PredictionTrackMargin;
        }

        /// <summary>
        /// Whether the move from PreviousLocation to CurrentLocation stays on the track. The segment index moves ahead by one at most.
        /// </summary>
        public bool AdvanceStep(Vector3 PreviousLocation, Vector3 CurrentLocation)
        {
            List<TrackSegment> ListPathSegment = Path.ListPathSegment;
            if (SegmentIndex >= ListPathSegment.Count)
            {
                return false;
            }

            TrackSegment ActiveSegment = ListPathSegment[SegmentIndex];
            if (ActiveSegment.IsInside(CurrentLocation, TrackMargin))
            {
                return true;
            }

            if (SegmentIndex + 1 >= ListPathSegment.Count)
            {
                return false;
            }

            TrackSegment NextSegment = ListPathSegment[SegmentIndex + 1];
            TrackJunction NextJunction = ActiveSegment.DicJunctionByNextSegment[NextSegment];
            if (NextJunction.IsInOuterCorner(CurrentLocation))
            {
                return true;
            }

            bool IsInNextSegment = NextSegment.IsInside(CurrentLocation, TrackMargin);
            if (NextJunction.IsInOuterCorner(PreviousLocation) && IsInNextSegment)
            {
                ++SegmentIndex;
                return true;
            }

            if (SegmentIndex > 0)
            {
                TrackJunction PreviousJunction = ListPathSegment[SegmentIndex - 1].DicJunctionByNextSegment[ActiveSegment];
                if (PreviousJunction.IsInOuterCorner(CurrentLocation))
                {
                    return true;
                }

                if (PreviousJunction.IsInOuterCorner(PreviousLocation) && IsInNextSegment)
                {
                    return true;
                }
            }

            if (IsInNextSegment)
            {
                return EnterNextSegment(NextSegment, NextJunction, PreviousLocation, CurrentLocation);
            }

            return SkipNextSegment(NextSegment, PreviousLocation, CurrentLocation);
        }

        /// <summary>
        /// The move ends on the next segment. It must come from it, or cross its start or the junction's crossing line.
        /// Crossing one of its sides is enough when the move also reaches the segment after it.
        /// </summary>
        private bool EnterNextSegment(TrackSegment NextSegment, TrackJunction NextJunction, Vector3 PreviousLocation, Vector3 CurrentLocation)
        {
            if (NextSegment.IsInside(PreviousLocation, TrackMargin) || NextSegment.IsStartCrossedBy(PreviousLocation, CurrentLocation) || NextJunction.IsCrossedBy(PreviousLocation, CurrentLocation))
            {
                ++SegmentIndex;
                return true;
            }

            List<TrackSegment> ListPathSegment = Path.ListPathSegment;
            bool HasFollowingSegment = SegmentIndex + 2 < ListPathSegment.Count;
            if (NextSegment.IsBorderCrossedBy(PreviousLocation, CurrentLocation) && HasFollowingSegment && ListPathSegment[SegmentIndex + 2].IsInside(CurrentLocation, TrackMargin))
            {
                ++SegmentIndex;
                return true;
            }

            return false;
        }

        /// <summary>
        /// The move ends past the next segment, on the one after it, by crossing that segment's start or the junction between them.
        /// </summary>
        private bool SkipNextSegment(TrackSegment NextSegment, Vector3 PreviousLocation, Vector3 CurrentLocation)
        {
            List<TrackSegment> ListPathSegment = Path.ListPathSegment;
            if (SegmentIndex + 2 >= ListPathSegment.Count)
            {
                return false;
            }

            TrackSegment FollowingSegment = ListPathSegment[SegmentIndex + 2];
            if (!FollowingSegment.IsInside(CurrentLocation, TrackMargin))
            {
                return false;
            }

            if (FollowingSegment.IsStartCrossedBy(PreviousLocation, CurrentLocation) || NextSegment.DicJunctionByNextSegment[FollowingSegment].IsCrossedBy(PreviousLocation, CurrentLocation))
            {
                ++SegmentIndex;
                return true;
            }

            return false;
        }
    }
}
