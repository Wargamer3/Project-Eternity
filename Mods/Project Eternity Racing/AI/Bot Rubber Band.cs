using System;
using System.Numerics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Keeps the bot near the players. Its desired speed is the lap speed its difficulty and desired rank expect,
    /// raised while it trails its target player or its desired rank, lowered while it leads them, and lowered before sharp turns.
    /// The ship's thrust and drag then change a little each frame so its real speed follows.
    /// In a velocity race, the bot's lap speed and its speedups are raised by its difficulty's velocity mode multipliers.
    /// Over a jump or on the segment before one, the bot does not lower its performance below its jump floor.
    /// </summary>
    public class BotRubberBand
    {
        /// <summary>
        /// Distance over which the gap to the target player reaches its full effect.
        /// </summary>
        private const float GapScale = 10000f;
        private const float GapBias = 0.1f;
        private const float DistanceScale = 1e-4f;
        /// <summary>
        /// The native step is 0.05 per tick; ticks are taken as 30 per second.
        /// </summary>
        private const float PerformanceChangePerSecond = 0.05f * 30f;
        /// <summary>
        /// Performance change per second spent above or below the desired speed.
        /// </summary>
        private const float PerformanceRampPerSecond = 2f;
        private const float CornerLookAheadDistance = 25000f;
        private const float SharpCornerCosine = 0.342f;
        private const float CornerSpeedBase = 0.65f;
        private const float CornerSpeedRange = 0.35f;
        /// <summary>
        /// Share of the extra thrust kept by the speed the controller aims for off the prediction.
        /// </summary>
        private const float RankBasedSpeedShare = 0.3f;
        /// <summary>
        /// The native racing bot's m_fRankBasedSpeedReductionFactor, which no ini sets. With the speedup cap, the least performance over a jump.
        /// </summary>
        private const float RankBasedSpeedReductionFactor = 0f;

        /// <summary>
        /// Share of its standard lap speed the bot aims for.
        /// </summary>
        public float SpeedMultiplier;
        public float DesiredSpeed;
        /// <summary>
        /// Set when the bot is too fast for a sharp turn ahead even at its lowest performance.
        /// </summary>
        public bool NeedsToBrake;
        private readonly ShipSimulation Simulation;
        private readonly RaceProgress OwnProgress;
        private readonly RaceStandings Standings;
        private readonly BotDesiredSpeed PathSpeed;
        private readonly BotDifficultyConstants BotDifficulty;
        private readonly int DesiredRank;
        /// <summary>
        /// The lap speed the bot's difficulty and desired rank expect, which a vampire bot also starts from.
        /// </summary>
        public readonly float StandardLapSpeed;
        private readonly float RubberBandSpeedupMultiplier;
        private readonly float RubberBandSpeedupMax;
        private readonly float MaxPerformanceSpeedupMultiplier;
        private readonly float JumpLeastPerformance;
        private bool IsBehindTargetPlayer;
        private bool IsInSharpCorner;
        private bool NeedsToSpeedUp;
        private float TimeSinceDesiredSpeedReached;

        public BotRubberBand(ShipSimulation Simulation, RaceProgress OwnProgress, RaceStandings Standings, BotDesiredSpeed PathSpeed, AIConstants AI,
            BotDifficultyConstants BotDifficulty, int DesiredRank)
        {
            this.Simulation = Simulation;
            this.OwnProgress = OwnProgress;
            this.Standings = Standings;
            this.PathSpeed = PathSpeed;
            this.BotDifficulty = BotDifficulty;
            this.DesiredRank = DesiredRank;

            float NormalizedRank = (DesiredRank - 1f) / Math.Max(1, Standings.BotCount - 1);
            float ExpectedLapTime = GetExpectedLapTime(Standings.Layout, AI) * (1f + BotDifficulty.RubberBandToTimeSkillSpread * NormalizedRank);

            StandardLapSpeed = Standings.Track.LapDistance / ExpectedLapTime;
            float RubberBandSpeedupFactor = 1f;
            if (Standings.RaceMode == RacingMap.RaceModes.Velocity)
            {
                StandardLapSpeed *= BotDifficulty.VelocityModeSpeedMultiplier;
                RubberBandSpeedupFactor = BotDifficulty.VelocityModeRubberBandSpeedupMultiplier;
            }

            RubberBandSpeedupMultiplier = BotDifficulty.RubberBandSpeedupMultiplier * RubberBandSpeedupFactor;
            RubberBandSpeedupMax = BotDifficulty.RubberBandSpeedupMax * RubberBandSpeedupFactor;
            MaxPerformanceSpeedupMultiplier = BotDifficulty.MaxPerformanceSpeedupMultiplier * RubberBandSpeedupFactor;
            JumpLeastPerformance = MathF.Min(RankBasedSpeedReductionFactor, RubberBandSpeedupMax);
            SpeedMultiplier = 1f;
            DesiredSpeed = StandardLapSpeed;
        }

        public void Update(float DeltaTime, Vector3 Location, float Speed, bool NeedsBoost, bool IsJumpAhead)
        {
            NeedsToBrake = false;

            UpdateDesiredSpeed(Location);
            UpdatePerformance(DeltaTime, Speed, NeedsBoost, IsJumpAhead);
        }

        /// <summary>
        /// Speed the thrust controller aims for off the prediction: the path's speed, raised by part of the extra thrust or lowered with less thrust.
        /// </summary>
        public float GetRankBasedSpeedModifier()
        {
            float AIThrust = Simulation.AIThrustMultiplier;

            if (AIThrust > 1f)
            {
                return 1f + RankBasedSpeedShare * (AIThrust - 1f);
            }

            return AIThrust;
        }

        private float GetExpectedLapTime(RaceTrackLayout Layout, AIConstants AI)
        {
            switch (BotDifficulty.Difficulty)
            {
                case BotDifficultyConstants.Difficulties.Beginner:
                    return Layout.StandardExpectedLapTime * AI.TutorialSlowdown;

                case BotDifficultyConstants.Difficulties.Expert:
                    return Layout.ExpertExpectedLapTime;

                case BotDifficultyConstants.Difficulties.Master:
                    return Layout.MasterExpectedLapTime;

                case BotDifficultyConstants.Difficulties.TopMaster:
                    return Layout.TopMasterExpectedLapTime;
            }

            return Layout.StandardExpectedLapTime;
        }

        private void UpdateDesiredSpeed(Vector3 Location)
        {
            float SpeedChange = Math.Clamp(GetGapSpeedChange() + GetRankSpeedChange(), BotDifficulty.RubberBandSlowdownMax, RubberBandSpeedupMax);

            SpeedMultiplier = 1f + SpeedChange;
            DesiredSpeed = StandardLapSpeed * SpeedMultiplier;

            float CornerCosine = PathSpeed.GetPathCosine(Location, CornerLookAheadDistance);
            IsInSharpCorner = CornerCosine < SharpCornerCosine;
            if (IsInSharpCorner)
            {
                DesiredSpeed *= CornerSpeedBase + CornerSpeedRange * CornerCosine;
            }
        }

        /// <summary>
        /// Speed share from the gap to the target player: the player at the bot's desired rank among the players.
        /// Without players, nothing.
        /// </summary>
        private float GetGapSpeedChange()
        {
            int TargetPlayerNumber = Math.Max(1, DesiredRank - Math.Max(0, Standings.BotCount - Standings.ListPlayerProgress.Count));
            int TargetPlayerRank = GetPlayerRank(TargetPlayerNumber);
            if (TargetPlayerRank == 0)
            {
                IsBehindTargetPlayer = false;
                return 0f;
            }

            RaceProgress TargetPlayerProgress = Standings.ListRankedProgress[TargetPlayerRank - 1];
            float Gap = OwnProgress.RaceDistanceLeft - TargetPlayerProgress.RaceDistanceLeft + BotDifficulty.RubberBandPositionAdjustment;
            IsBehindTargetPlayer = Gap + GapBias > 0f;

            if (IsBehindTargetPlayer)
            {
                return RubberBandSpeedupMultiplier * GetGapShape(Gap);
            }

            return BotDifficulty.RubberBandSlowdownMultiplier * GetGapShape(Gap);
        }

        /// <summary>
        /// Rank of the player in that place among the players, 0 when there are not that many.
        /// </summary>
        private int GetPlayerRank(int PlayerNumber)
        {
            int PlayersFound = 0;

            foreach (RaceProgress RankedProgress in Standings.ListRankedProgress)
            {
                if (!RankedProgress.IsBot)
                {
                    ++PlayersFound;
                    if (PlayersFound == PlayerNumber)
                    {
                        return RankedProgress.Rank;
                    }
                }
            }

            return 0;
        }

        /// <summary>
        /// Rises from 0 with an ease-out to the limit divided by its multiplier, reached when the gap is GapScale times that value.
        /// </summary>
        private float GetGapShape(float Gap)
        {
            float GapLimit = MathF.Abs(BotDifficulty.RubberBandSlowdownMax) / MathF.Abs(BotDifficulty.RubberBandSlowdownMultiplier);
            if (Gap > 0f)
            {
                GapLimit = RubberBandSpeedupMax / RubberBandSpeedupMultiplier;
            }

            float GapLength = GapLimit * GapScale;
            float GapFraction = MathF.Min(MathF.Abs(Gap), GapLength) / GapLength;

            return GapLimit * GapFraction * (2f - GapFraction);
        }

        /// <summary>
        /// Speed share from the bot's rank among the bots against its desired rank. Behind it, the speedup fades when a player is close.
        /// </summary>
        private float GetRankSpeedChange()
        {
            int RankAmongBots = OwnProgress.Rank;
            foreach (RaceProgress PlayerProgress in Standings.ListPlayerProgress)
            {
                if (PlayerProgress.Rank < OwnProgress.Rank)
                {
                    --RankAmongBots;
                }
            }

            int RanksBehind = RankAmongBots - DesiredRank;
            if (RanksBehind <= 0)
            {
                return -RanksBehind * BotDifficulty.RubberBandToRankSlowdownMultiplier;
            }

            float RankSpeedChange = BotDifficulty.RubberBandToRankSpeedupMultiplier * RanksBehind;
            if (Standings.ListPlayerProgress.Count > 0)
            {
                float Dampening = BotDifficulty.RubberBandRankDampeningMultiplier * MathF.Abs(GetNearestPlayerDistance() * DistanceScale);
                if (Dampening < 1f)
                {
                    RankSpeedChange *= Dampening;
                }
            }

            return RankSpeedChange;
        }

        private float GetNearestPlayerDistance()
        {
            float NearestPlayerDistance = float.MaxValue;

            foreach (RaceProgress PlayerProgress in Standings.ListPlayerProgress)
            {
                NearestPlayerDistance = MathF.Min(NearestPlayerDistance, MathF.Abs(OwnProgress.RaceDistanceLeft - PlayerProgress.RaceDistanceLeft));
            }

            return NearestPlayerDistance;
        }

        /// <summary>
        /// The longer the ship stays too slow or too fast, the more thrust it gains or loses, within the difficulty's limits.
        /// Too fast before a sharp turn at the lowest performance, it brakes. While a brake boost is wanted, the performance is back to normal
        /// (0x82CB4A20 in default.xex).
        /// </summary>
        private void UpdatePerformance(float DeltaTime, float Speed, bool NeedsBoost, bool IsJumpAhead)
        {
            float SpeedError = DesiredSpeed - MathF.Max(Speed, 1f);
            float TargetPerformance = 0f;

            if (SpeedError < 0f)
            {
                TimeSinceDesiredSpeedReached += DeltaTime;
                if (NeedsToSpeedUp)
                {
                    TimeSinceDesiredSpeedReached = 0f;
                }

                NeedsToSpeedUp = false;
                TargetPerformance = MathF.Max(BotDifficulty.MaxPerformanceSlowdownMultiplier, -PerformanceRampPerSecond * TimeSinceDesiredSpeedReached);
                if (IsInSharpCorner && TargetPerformance == BotDifficulty.MaxPerformanceSlowdownMultiplier)
                {
                    NeedsToBrake = true;
                }
            }
            else if (SpeedError > 0f)
            {
                TimeSinceDesiredSpeedReached += DeltaTime;
                if (!NeedsToSpeedUp)
                {
                    TimeSinceDesiredSpeedReached = 0f;
                }

                NeedsToSpeedUp = true;
                TargetPerformance = MathF.Min(MaxPerformanceSpeedupMultiplier, PerformanceRampPerSecond * TimeSinceDesiredSpeedReached);
            }

            float CurrentPerformance = Simulation.AIThrustMultiplier - 1f;
            float MaximumChange = PerformanceChangePerSecond * DeltaTime;
            float NewPerformance = CurrentPerformance + Math.Clamp(TargetPerformance - CurrentPerformance, -MaximumChange, MaximumChange);
            NewPerformance = Math.Clamp(NewPerformance, BotDifficulty.MaxPerformanceSlowdownMultiplier, MaxPerformanceSpeedupMultiplier);
            if (IsJumpAhead)
            {
                NewPerformance = MathF.Max(NewPerformance, JumpLeastPerformance);
            }

            if (NeedsBoost)
            {
                NewPerformance = 0f;
            }

            float AIDrag = 1f + MathF.Abs(NewPerformance);
            if (NewPerformance > 0f)
            {
                AIDrag = 1f / (1f + NewPerformance);
            }

            Simulation.SetAIMultipliers(1f + NewPerformance, AIDrag);
        }
    }
}
