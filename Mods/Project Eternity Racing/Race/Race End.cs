using System;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The end of a race, from the native race game info. A ship finishes when it completes its final lap or is knocked out.
    /// Once every player has finished, the race ends: each bot still racing is given the race time predicted from how far it got,
    /// combat points for the rest of its race, and finishes.
    /// Without players, the race ends with the first ship to finish.
    /// </summary>
    public class RaceEnd
    {
        /// <summary>
        /// Share of the expected race time added per point of driver skill below 1 to a predicted time.
        /// </summary>
        public const float SkillVariance = 0.15f;
        /// <summary>
        /// Share of the expected race time added at random to a predicted time, wider for less skilled drivers.
        /// </summary>
        public const float RandomVariance = 0.05f;
        /// <summary>
        /// Share of the race past which a bot's predicted time is its time so far stretched to the whole race.
        /// </summary>
        private const float ScaledTimeProgressShare = 0.5f;
        private const float RandomVarianceSkillBias = 0.1f;
        /// <summary>
        /// A bot's fake combat points are scaled by its combativeness times this plus FakeCombatPointMinimumShare.
        /// </summary>
        private const float FakeCombatPointCombativenessShare = 0.8f;
        private const float FakeCombatPointMinimumShare = 0.2f;
        /// <summary>
        /// The random share of the fake combat points is drawn between the minimum and the minimum plus the range.
        /// Past the bonus threshold, up to FakeCombatPointRandomBonus is added.
        /// </summary>
        private const float FakeCombatPointRandomMinimum = 0.4f;
        private const float FakeCombatPointRandomRange = 0.5f;
        private const float FakeCombatPointRandomBonusThreshold = 0.8f;
        private const float FakeCombatPointRandomBonus = 0.2f;
        /// <summary>
        /// In a velocity race, the fake combat points are cut down to a multiple of this.
        /// </summary>
        private const int VelocityFakeCombatPointStep = 10;

        private readonly RaceStandings Standings;
        private readonly BotDifficultyConstants BotDifficulty;
        private readonly int WeaponDepotCount;
        private readonly float MagnetMayhemReloadInterval;
        private readonly AIConstants AI;
        /// <summary>
        /// The magnet's fire mode, whose delay a bot waits between magnets.
        /// </summary>
        private readonly BotWeaponModeConstants MagnetModeSettings;
        private readonly Random PredictionRandom;
        public bool HaveAllPlayersFinished { get; private set; }
        /// <summary>
        /// Set once the bots still racing were finished; every ship has a race time from then on.
        /// </summary>
        public bool IsRaceOver { get; private set; }

        public RaceEnd(RaceStandings Standings, BotDifficultyConstants.Difficulties Difficulty, int WeaponDepotCount, float MagnetMayhemReloadInterval)
        {
            this.Standings = Standings;
            this.WeaponDepotCount = WeaponDepotCount;
            this.MagnetMayhemReloadInterval = MagnetMayhemReloadInterval;

            BotDifficulty = new BotDifficultyConstants(Difficulty);
            AI = new AIConstants();
            MagnetModeSettings = new BotWeaponModeConstants(BotWeaponModeConstants.GetFireMode(RacingWeapon.WeaponTypes.Magnet));
            PredictionRandom = new Random();
            HaveAllPlayersFinished = false;
            IsRaceOver = false;
        }

        /// <summary>
        /// The ship stops counting laps and time. The bot driving it slows down and stops attacking on its next update.
        /// </summary>
        public void FinishShip(RaceProgress FinishedProgress)
        {
            if (FinishedProgress.IsFinished)
            {
                return;
            }

            FinishedProgress.IsFinished = true;
            CheckAllPlayersFinished();
        }

        /// <summary>
        /// A knocked out ship stops counting laps and time like a finished one. Only a player knocked out can end a race without players.
        /// </summary>
        public void FinishKnockedOutShip(RaceProgress KnockedOutProgress)
        {
            if (KnockedOutProgress.IsFinished)
            {
                return;
            }

            KnockedOutProgress.IsFinished = true;
            if (!KnockedOutProgress.IsBot)
            {
                CheckAllPlayersFinished();
            }
        }

        private void CheckAllPlayersFinished()
        {
            if (HaveAllPlayersFinished)
            {
                return;
            }

            foreach (RaceProgress PlayerProgress in Standings.ListPlayerProgress)
            {
                if (!PlayerProgress.IsFinished)
                {
                    return;
                }
            }

            HaveAllPlayersFinished = true;
        }

        /// <summary>
        /// Call once every player has finished.
        /// </summary>
        public void EndRace()
        {
            foreach (RaceProgress ActiveRaceProgress in Standings.ListRaceProgress)
            {
                if (ActiveRaceProgress.IsBot && !ActiveRaceProgress.IsFinished)
                {
                    float PredictedRaceTime = GetPredictedRaceTime(ActiveRaceProgress);
                    ActiveRaceProgress.AddCombatPoints(GetFakeCombatPoints(ActiveRaceProgress, PredictedRaceTime - ActiveRaceProgress.TotalRaceTime));
                    ActiveRaceProgress.TotalRaceTime = PredictedRaceTime;
                    FinishShip(ActiveRaceProgress);
                }
            }

            IsRaceOver = true;
        }

        /// <summary>
        /// Past half the race, the time so far stretched to the whole race. Before, the time so far plus the expected time of the part left,
        /// longer for less skilled drivers and by a random share.
        /// </summary>
        private float GetPredictedRaceTime(RaceProgress RacingProgress)
        {
            float RaceDistance = Standings.Track.LapDistance * Standings.NumberOfLaps;
            float ProgressShare = (RaceDistance - RacingProgress.RaceDistanceLeft) / RaceDistance;

            if (ProgressShare > ScaledTimeProgressShare)
            {
                return RacingProgress.TotalRaceTime / ProgressShare;
            }

            float SkillShortfall = 1f - RacingProgress.DriverSkill;
            float ExpectedRaceTime = Standings.Layout.MasterExpectedRaceTime * BotDifficulty.ExpectedTrackTimeMultiplier;
            float Variance = 1f + SkillVariance * SkillShortfall + RandomVariance * (SkillShortfall + RandomVarianceSkillBias) * PredictionRandom.NextSingle();

            return RacingProgress.TotalRaceTime + (1f - ProgressShare) * ExpectedRaceTime * Variance;
        }

        /// <summary>
        /// The points the bot could have earned in the rest of its race, scaled by its combativeness and a random share.
        /// None when it is the only ship not knocked out.
        /// </summary>
        private int GetFakeCombatPoints(RaceProgress RacingProgress, float RaceTimeLeft)
        {
            if (GetRemainingShipCount() == 1)
            {
                return 0;
            }

            float BaseCombatPoints = GetBaseFakeCombatPoints(RacingProgress, RaceTimeLeft);
            float CombativenessShare = RacingProgress.Personality.Combativeness * FakeCombatPointCombativenessShare + FakeCombatPointMinimumShare;
            float RandomShare = FakeCombatPointRandomMinimum + FakeCombatPointRandomRange * PredictionRandom.NextSingle();
            if (RandomShare > FakeCombatPointRandomBonusThreshold)
            {
                RandomShare += FakeCombatPointRandomBonus * PredictionRandom.NextSingle();
            }

            int FakeCombatPoints = (int)(RandomShare * BaseCombatPoints * CombativenessShare);
            if (Standings.RaceMode == RacingMap.RaceModes.Velocity)
            {
                return FakeCombatPoints / VelocityFakeCombatPointStep * VelocityFakeCombatPointStep;
            }

            return FakeCombatPoints;
        }

        /// <summary>
        /// The weapon depots of the laps the bot had left. In a magnet race, the magnets it could have fired in the time it had left,
        /// one each reload interval or each of its firing delays, whichever is longer.
        /// </summary>
        private float GetBaseFakeCombatPoints(RaceProgress RacingProgress, float RaceTimeLeft)
        {
            if (Standings.RaceMode == RacingMap.RaceModes.Magnet)
            {
                float BotMagnetDelay = (RacingProgress.Personality.FiringDelay + MagnetModeSettings.UseDelay) * AI.GetGameDelayMultiplier(Standings.RaceMode);

                return RaceTimeLeft / MathF.Max(MagnetMayhemReloadInterval, BotMagnetDelay) * BotDifficulty.MagnetFakeCombatPointFactor;
            }

            float LapsLeft = RacingProgress.RaceDistanceLeft / Standings.Track.LapDistance;

            return LapsLeft * WeaponDepotCount * BotDifficulty.FakeCombatPointFactor;
        }

        private int GetRemainingShipCount()
        {
            int RemainingShipCount = 0;
            foreach (RaceProgress ActiveRaceProgress in Standings.ListRaceProgress)
            {
                if (!ActiveRaceProgress.IsKnockedOut)
                {
                    ++RemainingShipCount;
                }
            }

            return RemainingShipCount;
        }
    }
}
