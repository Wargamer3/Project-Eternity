using System;
using System.Numerics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// When the ship is slow, the bot charges a brake boost by holding thrust and brake, then releases it.
    /// It only starts while it faces along the track and a short full-thrust flight stays on the track,
    /// and lets go early when the flight of the release stops staying on it. A failed skill roll makes it hold until the engine stalls.
    /// After the release, the thrust stays full until the charge is spent.
    /// At the start, the bot chooses a charge from its skill and starts charging during the countdown so it holds that charge when the race starts;
    /// once the race runs, it releases when the charge is reached as for any other boost. A bot that has not started charging when the race starts
    /// charges from the line, as natively. Until it releases, the start charge keeps being wanted, whatever the difficulty, the rubber banding or a dropped charge.
    /// </summary>
    public class BotBrakeBoost
    {
        public enum BrakeBoostCommands { None, Charge, Release }

        /// <summary>
        /// Converts a speed in simulation units per second to km/h.
        /// </summary>
        private const float KilometersPerHourPerSpeed = 0.036f;
        /// <summary>
        /// Charge time kept below the overheat time.
        /// </summary>
        private const float OverheatMargin = 0.015f;
        /// <summary>
        /// Charge target left after a release. Too high to reach, so a later stalling charge holds until the stall.
        /// </summary>
        private const float ReleasedAmountToBoost = 100f;
        /// <summary>
        /// Seconds of charge beyond a full charge a failed start aims for, which stalls the engine.
        /// </summary>
        private const float StartingLineOverchargeTime = 0.1f;
        /// <summary>
        /// Seconds of charge kept short of the chosen share of a full charge at the start.
        /// </summary>
        private const float StartingLineChargeMargin = 0.05f;
        /// <summary>
        /// Below this path straightness, the start charge shrinks to StartingLineTurnWeight plus the rest scaled by the straightness.
        /// </summary>
        private const float StartingLineStraightnessThreshold = 0.342f;
        private const float StartingLineTurnWeight = 0.2f;
        /// <summary>
        /// Distance ahead checked for turns before the start charge, in simulation units.
        /// </summary>
        private const float StartingLinePathDistance = 25000f;
        /// <summary>
        /// Seconds each grid place delays the start of the charge for a bot without skill.
        /// </summary>
        private const float StartingLineDelayPerRank = 0.25f;

        public bool IsBoosting;
        public bool NeedsBoost;
        private readonly ShipSimulation Simulation;
        private readonly BotPath Path;
        private readonly BotPredictor Predictor;
        private readonly AIConstants AI;
        private readonly BotConstants Bot;
        private readonly BotDifficultyConstants BotDifficulty;
        private readonly PredictionResult ReleaseResult;
        private readonly Random StallRandom;
        /// <summary>
        /// Seconds of holding thrust and brake per unit of charge.
        /// </summary>
        private readonly float SecondsPerCharge;
        private readonly float BrakeBoostSuccessRate;
        private readonly BotPersonality Personality;
        private readonly float DriverSkill;
        /// <summary>
        /// Least rubber band speed multiplier at which the bot may brake boost.
        /// </summary>
        private readonly float DoNotUseBrakeBoostThreshold;
        /// <summary>
        /// With more magnets than this on its ship, the bot wants a brake boost to shake them off.
        /// </summary>
        private readonly int TooManyMagnetsOnShip;
        private bool IsStalling;
        /// <summary>
        /// Set once the bot waits for or holds its start charge, until it releases.
        /// </summary>
        private bool IsStartingLineBoost;
        /// <summary>
        /// Seconds of holding the charge before the release.
        /// </summary>
        private float AmountToBoost;
        private float DontBoostTimer;
        /// <summary>
        /// Seconds the bot has waited on the starting line.
        /// </summary>
        private float StartingLineWaitTime;

        public BotBrakeBoost(ShipSimulation Simulation, BotPath Path, BotPredictor Predictor, AIConstants AI, BotConstants Bot, BotDifficultyConstants BotDifficulty, AIShipConstants AIShip,
            BotPersonality Personality, float DriverSkill)
        {
            this.Simulation = Simulation;
            this.Path = Path;
            this.Predictor = Predictor;
            this.AI = AI;
            this.Bot = Bot;
            this.BotDifficulty = BotDifficulty;
            this.Personality = Personality;
            this.DriverSkill = DriverSkill;

            ReleaseResult = new PredictionResult();
            StallRandom = new Random();
            SecondsPerCharge = 1f / Simulation.Thrust.BrakeBoostTimeMultiplier;
            BrakeBoostSuccessRate = BotDifficulty.BrakeBoostSuccessBase + BotDifficulty.BrakeBoostSuccessRange * DriverSkill;
            DoNotUseBrakeBoostThreshold = GetDoNotUseBrakeBoostThreshold(AIShip);
            TooManyMagnetsOnShip = (int)(AIShip.TooManyMagnets * BotDifficulty.TooManyMagnetsMultiplier);
            DontBoostTimer = Bot.InitialDontBoostTime;
            StartingLineWaitTime = 0f;
            IsStartingLineBoost = false;
        }

        /// <summary>
        /// A bot of low skill may overcharge on purpose and stall. Otherwise a skilled enough bot aims for a share of a full charge
        /// that grows with its skill, less before a sharp turn.
        /// </summary>
        public void ChooseStartingLineBoostAI(BotPath Path)
        {
            NeedsBoost = false;
            IsBoosting = false;
            IsStartingLineBoost = false;
            StartingLineWaitTime = 0f;
            float FullChargeTime = Simulation.Thrust.BrakeBoostMaxTime * SecondsPerCharge;

            if (DriverSkill <= BotDifficulty.MaxSkillForStartingLineBoostError)
            {
                float SkillShortfall = BotDifficulty.MaxSkillForStartingLineBoostError - DriverSkill;
                float ErrorChance = SkillShortfall * BotDifficulty.StartingLineBoostErrorSkillMultiplier + BotDifficulty.BaseChanceOfStartingLineBoostError;
                if (StallRandom.NextSingle() < ErrorChance)
                {
                    AmountToBoost = FullChargeTime + StartingLineOverchargeTime;
                    NeedsBoost = true;
                    return;
                }
            }

            if (DriverSkill < BotDifficulty.MinSkillForStartingLineBoost)
            {
                return;
            }

            float ChargeShare = BotDifficulty.StartingLineBoostMultiplier * DriverSkill + BotDifficulty.StartingLineBoostModifier;
            float Amount = ChargeShare * FullChargeTime - StartingLineChargeMargin;
            float PathStraightness = Path.GetPathStraightness(StartingLinePathDistance);
            if (PathStraightness < StartingLineStraightnessThreshold)
            {
                Amount *= (1f - StartingLineTurnWeight) * PathStraightness + StartingLineTurnWeight;
            }

            if (Amount > 0f)
            {
                AmountToBoost = Amount;
                NeedsBoost = true;
            }
        }

        /// <summary>
        /// During the countdown, the bot waits until the chosen charge would be held at the start, then charges. Each grid place behind the first
        /// delays the charge, less for a skilled bot. While it waits, IsBoosting is set: a bot that has not started charging at the start drops its boost.
        /// </summary>
        public BrakeBoostCommands GetStartingLineBoostCommand(float DeltaTime, int GridRank)
        {
            if (!NeedsBoost)
            {
                return BrakeBoostCommands.None;
            }

            IsStartingLineBoost = true;
            float ChargeStartTime = RaceCountdown.CountdownDelay - AmountToBoost + (1f - DriverSkill) * GridRank * StartingLineDelayPerRank;
            BrakeBoostCommands StartingLineCommand = BrakeBoostCommands.Charge;
            IsBoosting = false;
            if (StartingLineWaitTime < ChargeStartTime)
            {
                IsBoosting = true;
                StartingLineCommand = BrakeBoostCommands.None;
            }

            StartingLineWaitTime += DeltaTime;
            return StartingLineCommand;
        }

        /// <summary>
        /// Bots only want a brake boost above Standard, so lower difficulties use the Expert value without effect.
        /// </summary>
        private float GetDoNotUseBrakeBoostThreshold(AIShipConstants AIShip)
        {
            switch (BotDifficulty.Difficulty)
            {
                case BotDifficultyConstants.Difficulties.Master:
                    return AIShip.MasterDoNotUseBrakeBoostThreshold;

                case BotDifficultyConstants.Difficulties.TopMaster:
                    return AIShip.TopMasterDoNotUseBrakeBoostThreshold;
            }

            return AIShip.ExpertDoNotUseBrakeBoostThreshold;
        }

        public void UpdateTimers(float DeltaTime)
        {
            DontBoostTimer -= DeltaTime;
        }

        /// <summary>
        /// The bot does not brake boost for the given seconds.
        /// </summary>
        public void DelayBoost(float DontBoostTime)
        {
            DontBoostTimer = DontBoostTime;
        }

        /// <summary>
        /// A slow ship wants a boost on the higher difficulties, and a ship carrying too many magnets on any difficulty but Beginner,
        /// unless the rubber banding holds the bot back or it is high above the track. The start charge is wanted until it is released.
        /// The skill roll is made again each frame the boost is wanted; the charge target is set when the need starts (0x82CB2B98 in default.xex).
        /// </summary>
        public void UpdateNeedsBoost(float Speed, float RubberBandSpeedMultiplier, int MagnetStage, bool IsTooHighToBoost)
        {
            float SpeedInKilometersPerHour = Speed * KilometersPerHourPerSpeed;
            bool IsSlow = SpeedInKilometersPerHour * SpeedInKilometersPerHour < AI.LowVelocitySquared;
            bool WantsBoost = (IsSlow && BotDifficulty.Difficulty > BotDifficultyConstants.Difficulties.Standard) || MagnetStage > TooManyMagnetsOnShip || IsStartingLineBoost;
            bool MayBoost = RubberBandSpeedMultiplier > DoNotUseBrakeBoostThreshold && !IsTooHighToBoost
                && DontBoostTimer <= 0f && BotDifficulty.Difficulty > BotDifficultyConstants.Difficulties.Beginner;
            bool NeededBoost = NeedsBoost;

            if (IsBoosting)
            {
                NeedsBoost = false;
            }
            else if (WantsBoost && (MayBoost || IsStartingLineBoost))
            {
                NeedsBoost = true;
                IsStalling = StallRandom.NextSingle() > BrakeBoostSuccessRate;
            }

            if (!NeededBoost && NeedsBoost && !IsStalling)
            {
                AmountToBoost = Bot.BrakeBoostOverheatPercent * (Simulation.Thrust.BrakeBoostMaxTime - OverheatMargin) * SecondsPerCharge;
            }
        }

        /// <summary>
        /// Charges until the target is reached or the engine stalls, then releases.
        /// A charge that cannot start safely is dropped for a second.
        /// </summary>
        public BrakeBoostCommands GetBrakeBoostCommand(float DeltaTime, float Turn, float Roll)
        {
            if (!NeedsBoost)
            {
                return BrakeBoostCommands.None;
            }

            float Charge = Simulation.BrakeBoost.BrakeBoostTime;
            if (Charge * SecondsPerCharge >= AmountToBoost || Simulation.State == ShipSimulation.ShipSimulationStates.Stalled)
            {
                Release();
                return BrakeBoostCommands.Release;
            }

            if (IsStalling)
            {
                return BrakeBoostCommands.Charge;
            }

            if (Charge < 1e-8f)
            {
                if (IsFacingAlongTrack() && IsReleaseOnTrack(Turn, Roll, AI.BrakeBoostMinTime))
                {
                    return BrakeBoostCommands.Charge;
                }

                DontBoostTimer = Bot.AbortDontBoostTime;
                NeedsBoost = false;
                return BrakeBoostCommands.None;
            }

            float ReleaseTime = 2f * (AI.BrakeBoostMinTime + DeltaTime * SecondsPerCharge);
            if (IsFacingAlongTrack() && IsReleaseOnTrack(Turn, Roll, ReleaseTime))
            {
                return BrakeBoostCommands.Charge;
            }

            Release();
            return BrakeBoostCommands.Release;
        }

        /// <summary>
        /// The boost ends once its charge is spent.
        /// </summary>
        public void UpdateBoosting()
        {
            if (Simulation.BrakeBoost.BrakeBoostTime < 1e-8f)
            {
                IsBoosting = false;
            }
        }

        private void Release()
        {
            IsBoosting = true;
            NeedsBoost = false;
            IsStalling = false;
            IsStartingLineBoost = false;
            DontBoostTimer = Bot.ReleaseDontBoostTime;
            AmountToBoost = ReleasedAmountToBoost;
        }

        private bool IsFacingAlongTrack()
        {
            ShipPhysicsState PhysicsState = Simulation.PhysicsState;
            Vector3 DesiredDirection = Path.CurrentSegment.Direction;

            if (Path.CurrentSegmentIndex + 1 < Path.ListPathSegment.Count)
            {
                DesiredDirection = Path.CurrentSegment.GetDesiredDirection(Path.ListPathSegment[Path.CurrentSegmentIndex + 1], PhysicsState.Position);
            }

            return Vector3.Dot(PhysicsState.LocalX, DesiredDirection) > 0.5f * Personality.FlightConeWidth;
        }

        /// <summary>
        /// Whether full thrust from now, with the stored charge, stays on the track for the given time.
        /// </summary>
        private bool IsReleaseOnTrack(float Turn, float Roll, float PredictionTime)
        {
            ReleaseResult.Turn = Turn;
            ReleaseResult.Thrust = 1f;
            ReleaseResult.Roll = Roll;
            Predictor.Predict(ReleaseResult, PredictionTime);

            return ReleaseResult.IsOnTrack;
        }
    }
}
