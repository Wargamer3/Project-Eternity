using System;
using System.Collections.Generic;
using System.Numerics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The segments a bot will follow, its current segment and the segment and progress its destination is on.
    /// The path keeps one passed segment and grows ahead as the ship moves, drawing a branch by weight at each fork.
    /// At a fork, a bot paths intelligently by the chance its difficulty gives its driver skill, and always while far behind the players
    /// (0x82CB9BB0 in default.xex): from Expert, it may then take the jump by the chance its skill gives it, else it takes the cheapest weighted branch.
    /// </summary>
    public class BotPath
    {
        public const int SegmentsAhead = 8;
        /// <summary>
        /// Length of the line cast ahead of the nose to find the clear distance.
        /// </summary>
        private const float ClearLineLength = 1000000f;
        /// <summary>
        /// Weight the native track gives its jump choices.
        /// </summary>
        private const int JumpChoiceWeight = -1;

        public readonly List<TrackSegment> ListPathSegment;
        public int CurrentSegmentIndex;
        public int DestinationSegmentIndex;
        /// <summary>
        /// Progress of the destination on its segment.
        /// </summary>
        public float LookAhead;
        private readonly Random BranchRandom;
        private readonly float IntelligentPathingChance;
        /// <summary>
        /// Chance that a bot pathing intelligently takes a jump, its driver skill over 5 less its difficulty, from Expert.
        /// </summary>
        private readonly float IntelligentJumpChance;
        /// <summary>
        /// Set each frame by the bot while it is ranked behind the last player and far from it.
        /// </summary>
        public bool IsFarBehindPlayers;

        public TrackSegment CurrentSegment
        {
            get
            {
                return ListPathSegment[CurrentSegmentIndex];
            }
        }

        public TrackSegment DestinationSegment
        {
            get
            {
                return ListPathSegment[DestinationSegmentIndex];
            }
        }

        public BotPath(TrackSegment AnchorSegment, BotDifficultyConstants BotDifficulty, float DriverSkill)
        {
            ListPathSegment = new List<TrackSegment>();
            BranchRandom = new Random();
            IntelligentPathingChance = BotDifficulty.IntelligentPathingSkillMultiplier * DriverSkill + BotDifficulty.IntelligentPathingBaseChance;
            IntelligentJumpChance = GetIntelligentJumpChance(BotDifficulty.Difficulty, DriverSkill);
            IsFarBehindPlayers = false;

            Restart(AnchorSegment);
        }

        /// <summary>
        /// Drops the path and starts a new one from the anchor segment, as when the bot is put back on the track.
        /// </summary>
        public void Restart(TrackSegment AnchorSegment)
        {
            ListPathSegment.Clear();
            ListPathSegment.Add(AnchorSegment);
            CurrentSegmentIndex = 0;
            DestinationSegmentIndex = 0;
            LookAhead = 0f;

            ExtendPath();
        }

        /// <summary>
        /// Cosine of the widest turn, seen from above, between the current segment and the path segments that start within Distance ahead, at least 0.
        /// The native path straightness walks the bot's cached reach specs the same way; how it combines their directions was only read approximately.
        /// </summary>
        public float GetPathStraightness(float Distance)
        {
            Vector3 CurrentDirection = CurrentSegment.Direction;
            Vector3 FlatCurrentDirection = Vector3.Normalize(new Vector3(CurrentDirection.X, CurrentDirection.Y, 0f));
            float Straightness = 1f;
            float DistanceAhead = 0f;

            for (int S = CurrentSegmentIndex + 1; S < ListPathSegment.Count && DistanceAhead < Distance; ++S)
            {
                DistanceAhead += ListPathSegment[S - 1].Span.Length();
                Vector3 Direction = ListPathSegment[S].Direction;
                Vector3 FlatDirection = Vector3.Normalize(new Vector3(Direction.X, Direction.Y, 0f));
                Straightness = MathF.Min(Straightness, Vector3.Dot(FlatCurrentDirection, FlatDirection));
            }

            return MathF.Max(Straightness, 0f);
        }

        /// <summary>
        /// The current segment is the first one holding the location whose successor does not.
        /// Failing that, it is the one whose surface comes nearest horizontally, within the height threshold.
        /// </summary>
        public void UpdateCurrentSegment(Vector3 Location, float HeightThreshold)
        {
            float ClosestDistanceSquared = float.MaxValue;

            for (int S = 0; S < ListPathSegment.Count; ++S)
            {
                TrackSegment ActiveSegment = ListPathSegment[S];

                if (IsOnSegment(ActiveSegment, Location, HeightThreshold))
                {
                    if (S + 1 >= ListPathSegment.Count || !IsOnSegment(ListPathSegment[S + 1], Location, HeightThreshold))
                    {
                        CurrentSegmentIndex = S;
                        break;
                    }
                }

                Vector3 ClosestLocation = ActiveSegment.GetClosestLocation(Location);
                Vector2 HorizontalOffset = new Vector2(ClosestLocation.X - Location.X, ClosestLocation.Y - Location.Y);
                float DistanceSquared = HorizontalOffset.LengthSquared();

                if ((DistanceSquared < ClosestDistanceSquared && MathF.Abs(ClosestLocation.Z - Location.Z) < HeightThreshold) || S == 0)
                {
                    ClosestDistanceSquared = DistanceSquared;
                    CurrentSegmentIndex = S;
                }
            }

            RemovePassedSegments();
            ExtendPath();
        }

        /// <summary>
        /// Whether the current segment or the next one on the path is a jump.
        /// </summary>
        public bool IsJumpAhead()
        {
            return CurrentSegment.IsJump || IsJumpNext();
        }

        /// <summary>
        /// Whether the path's segment after the current one is a jump.
        /// </summary>
        public bool IsJumpNext()
        {
            return CurrentSegmentIndex + 1 < ListPathSegment.Count && ListPathSegment[CurrentSegmentIndex + 1].IsJump;
        }

        /// <summary>
        /// Replaces the current jump segment and the path after it with another segment the segment before it leads into, one that is no jump,
        /// as the native bot takes the path node's unweighted choice, else the first other one. The path grows again from there.
        /// False when the segment before leads nowhere else.
        /// </summary>
        public bool SwitchFromJump()
        {
            if (CurrentSegmentIndex == 0)
            {
                return false;
            }

            TrackSegment PreviousSegment = ListPathSegment[CurrentSegmentIndex - 1];
            int WayAroundIndex = -1;
            for (int S = 0; S < PreviousSegment.ListNextSegment.Count; ++S)
            {
                if (!PreviousSegment.ListNextSegment[S].IsJump && (WayAroundIndex == -1 || PreviousSegment.ListNextWeight[S] == 0))
                {
                    WayAroundIndex = S;
                }
            }

            if (WayAroundIndex == -1)
            {
                return false;
            }

            ListPathSegment.RemoveRange(CurrentSegmentIndex, ListPathSegment.Count - CurrentSegmentIndex);
            ListPathSegment.Add(PreviousSegment.ListNextSegment[WayAroundIndex]);
            DestinationSegmentIndex = CurrentSegmentIndex;
            LookAhead = 0f;
            ExtendPath();

            return true;
        }

        /// <summary>
        /// Whether one of the path's segments, or the junction joining it to the next one, holds the location, seen from above.
        /// </summary>
        public bool IsOnPath(Vector3 Location)
        {
            for (int S = 0; S < ListPathSegment.Count; ++S)
            {
                TrackSegment PathSegment = ListPathSegment[S];

                if (PathSegment.IsInside(Location, 0f))
                {
                    return true;
                }

                if (S + 1 < ListPathSegment.Count && PathSegment.DicJunctionByNextSegment[ListPathSegment[S + 1]].IsBetweenSegments(Location))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Distance from the nose, along the facing and seen from above, to where the line leaves the sides of the path,
        /// walking the segments from the current one. ExitSegmentIndex is the segment whose side it crosses.
        /// Past the last path segment, the whole line is clear and ExitSegmentIndex is the last segment.
        /// On the inside of a turn, the sides stop where the two segments' edges cross, as the native reach specs stop where they overlap.
        /// </summary>
        public float GetClearDistance(Vector3 Nose, Vector3 Facing, out int ExitSegmentIndex)
        {
            Vector3 LineEnd = Nose + Facing * ClearLineLength;

            for (int S = CurrentSegmentIndex; S < ListPathSegment.Count; ++S)
            {
                Vector3 ExitLocation;
                if (GetSideCrossing(S, Nose, LineEnd, out ExitLocation))
                {
                    ExitSegmentIndex = S;
                    return MathF.Sqrt(PlanarGeometry.GetDistanceSquared(Nose, ExitLocation));
                }
            }

            ExitSegmentIndex = ListPathSegment.Count - 1;
            return ClearLineLength;
        }

        /// <summary>
        /// The crossing of the path segment's left or right side nearest the line's start.
        /// </summary>
        private bool GetSideCrossing(int SegmentIndex, Vector3 LineStart, Vector3 LineEnd, out Vector3 ExitLocation)
        {
            TrackSegment ActiveSegment = ListPathSegment[SegmentIndex];
            Vector3 LeftStart = ActiveSegment.GetStartLeftCorner();
            Vector3 RightStart = ActiveSegment.GetStartRightCorner();
            Vector3 LeftEnd = ActiveSegment.GetEndLeftCorner();
            Vector3 RightEnd = ActiveSegment.GetEndRightCorner();

            if (SegmentIndex > 0)
            {
                TrackSegment PreviousSegment = ListPathSegment[SegmentIndex - 1];
                TrackJunction PreviousJunction = PreviousSegment.DicJunctionByNextSegment[ActiveSegment];
                if (PreviousJunction.HasIntersection && IsLeftTurn(PreviousSegment, ActiveSegment))
                {
                    LeftStart = PreviousJunction.IntersectionLocation;
                }
                else if (PreviousJunction.HasIntersection)
                {
                    RightStart = PreviousJunction.IntersectionLocation;
                }
            }

            if (SegmentIndex + 1 < ListPathSegment.Count)
            {
                TrackSegment NextSegment = ListPathSegment[SegmentIndex + 1];
                TrackJunction NextJunction = ActiveSegment.DicJunctionByNextSegment[NextSegment];
                if (NextJunction.HasIntersection && IsLeftTurn(ActiveSegment, NextSegment))
                {
                    LeftEnd = NextJunction.IntersectionLocation;
                }
                else if (NextJunction.HasIntersection)
                {
                    RightEnd = NextJunction.IntersectionLocation;
                }
            }

            Vector3 LeftCrossing;
            Vector3 RightCrossing;
            bool HasLeftCrossing = PlanarGeometry.GetSegmentIntersection(LineStart, LineEnd, LeftStart, LeftEnd, out LeftCrossing);
            bool HasRightCrossing = PlanarGeometry.GetSegmentIntersection(LineStart, LineEnd, RightStart, RightEnd, out RightCrossing);

            ExitLocation = LeftCrossing;
            if (HasRightCrossing && (!HasLeftCrossing || PlanarGeometry.GetDistanceSquared(LineStart, RightCrossing) < PlanarGeometry.GetDistanceSquared(LineStart, LeftCrossing)))
            {
                ExitLocation = RightCrossing;
            }

            return HasLeftCrossing || HasRightCrossing;
        }

        /// <summary>
        /// Whether the next segment turns toward the first one's Left side, which is then the inside of the turn.
        /// </summary>
        private static bool IsLeftTurn(TrackSegment FirstSegment, TrackSegment NextSegment)
        {
            return Vector3.Dot(FirstSegment.Perpendicular, NextSegment.Span) > 0f;
        }

        private static bool IsOnSegment(TrackSegment ActiveSegment, Vector3 Location, float HeightThreshold)
        {
            return ActiveSegment.IsInside(Location, 0f) && MathF.Abs(Location.Z - ActiveSegment.GetHeight(Location)) < HeightThreshold;
        }

        private void RemovePassedSegments()
        {
            while (CurrentSegmentIndex > 1 && DestinationSegmentIndex > 1)
            {
                ListPathSegment.RemoveAt(0);
                --CurrentSegmentIndex;
                --DestinationSegmentIndex;
            }
        }

        private void ExtendPath()
        {
            while (ListPathSegment.Count - 1 - CurrentSegmentIndex < SegmentsAhead)
            {
                TrackSegment LastSegment = ListPathSegment[ListPathSegment.Count - 1];
                if (LastSegment.ListNextSegment.Count == 0)
                {
                    return;
                }

                ListPathSegment.Add(GetNextSegment(LastSegment));
            }
        }

        private static float GetIntelligentJumpChance(BotDifficultyConstants.Difficulties Difficulty, float DriverSkill)
        {
            switch (Difficulty)
            {
                case BotDifficultyConstants.Difficulties.Expert:
                    return DriverSkill / 3f;

                case BotDifficultyConstants.Difficulties.Master:
                    return DriverSkill / 2f;

                case BotDifficultyConstants.Difficulties.TopMaster:
                    return DriverSkill;
            }

            return 0f;
        }

        /// <summary>
        /// A single next segment is taken. At a fork, the bot paths intelligently or draws a branch.
        /// </summary>
        private TrackSegment GetNextSegment(TrackSegment LastSegment)
        {
            if (LastSegment.ListNextSegment.Count == 1)
            {
                return LastSegment.ListNextSegment[0];
            }

            if (IsFarBehindPlayers || BranchRandom.NextSingle() < IntelligentPathingChance)
            {
                return GetIntelligentNextSegment(LastSegment);
            }

            return GetDrawnNextSegment(LastSegment);
        }

        /// <summary>
        /// The jump choice, weighted -1, by the bot's jump chance, else the cheapest branch with a positive weight, else the cheapest other branch.
        /// </summary>
        private TrackSegment GetIntelligentNextSegment(TrackSegment LastSegment)
        {
            int JumpIndex = -1;
            int CheapestIndex = -1;
            int CheapestWeightedIndex = -1;

            for (int S = 0; S < LastSegment.ListNextSegment.Count; ++S)
            {
                float NextCost = LastSegment.ListNextCost[S];
                if (LastSegment.ListNextWeight[S] == JumpChoiceWeight)
                {
                    JumpIndex = S;
                    continue;
                }

                if (CheapestIndex == -1 || NextCost < LastSegment.ListNextCost[CheapestIndex])
                {
                    CheapestIndex = S;
                }

                if (LastSegment.ListNextWeight[S] > 0 && (CheapestWeightedIndex == -1 || NextCost < LastSegment.ListNextCost[CheapestWeightedIndex]))
                {
                    CheapestWeightedIndex = S;
                }
            }

            if (JumpIndex != -1 && BranchRandom.NextSingle() < IntelligentJumpChance)
            {
                return LastSegment.ListNextSegment[JumpIndex];
            }

            if (CheapestWeightedIndex != -1)
            {
                return LastSegment.ListNextSegment[CheapestWeightedIndex];
            }

            return LastSegment.ListNextSegment[CheapestIndex];
        }

        /// <summary>
        /// Takes the first jump, or draws one of the segment's next segments, each as often as its weight, as the native bot draws among a path node's choices.
        /// </summary>
        private TrackSegment GetDrawnNextSegment(TrackSegment LastSegment)
        {
            foreach (TrackSegment NextSegment in LastSegment.ListNextSegment)
            {
                if (NextSegment.IsJump)
                {
                    return NextSegment;
                }
            }

            int WeightSum = 0;
            foreach (int NextWeight in LastSegment.ListNextWeight)
            {
                if (NextWeight > 0)
                {
                    WeightSum += NextWeight;
                }
            }

            int DrawnWeight = BranchRandom.Next(WeightSum);
            for (int S = 0; S < LastSegment.ListNextSegment.Count; ++S)
            {
                if (LastSegment.ListNextWeight[S] > 0)
                {
                    DrawnWeight -= LastSegment.ListNextWeight[S];
                }

                if (DrawnWeight < 0)
                {
                    return LastSegment.ListNextSegment[S];
                }
            }

            return LastSegment.ListNextSegment[0];
        }
    }
}
