using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Bot tuning that changes with the difficulty, from the native difficulty files.
    /// Values that also change with the ship type are in the vehicle's AIShipConstants.
    /// </summary>
    public class BotDifficultyConstants
    {
        /// <summary>
        /// The original's difficulty classes (FIAIBuilder.Initialize): the four of the menus, TopMaster that only Master blends toward, TutorialCombat,
        /// the combat training's, its session difficulty 4, and Invitational, the invitational training's, difficulty 5 of the PlayStation 3 release.
        /// </summary>
        public enum Difficulties { Beginner, Standard, Expert, Master, TopMaster, TutorialCombat, Invitational }

        /// <summary>
        /// The difficulty the race's rules read. TutorialCombat's and Invitational's values race as Beginner, as FIGameInfo.InitGame sets the game's difficulty
        /// back to 0 once the bots' class is built.
        /// </summary>
        public readonly Difficulties Difficulty;
        /// <summary>
        /// Chance that a brake boost charge is released in time, before the driver skill adds BrakeBoostSuccessRange.
        /// </summary>
        public readonly float BrakeBoostSuccessBase;
        public readonly float BrakeBoostSuccessRange;
        /// <summary>
        /// Engine and brake upgrades given to the bot's ship. 1 is no upgrade.
        /// </summary>
        public readonly float EnginePower;
        public readonly float BrakePower;
        /// <summary>
        /// The bot asked to finish last takes this much longer per lap than the expected lap time; the others in proportion to their desired rank.
        /// </summary>
        public readonly float RubberBandToTimeSkillSpread = 0.35f;
        /// <summary>
        /// Speed share gained per 10000 units behind the target player, up to RubberBandSpeedupMax.
        /// </summary>
        public readonly float RubberBandSpeedupMultiplier;
        public readonly float RubberBandSpeedupMax;
        /// <summary>
        /// Speed share lost per 10000 units ahead of the target player, down to RubberBandSlowdownMax. Both are negative.
        /// </summary>
        public readonly float RubberBandSlowdownMultiplier;
        public readonly float RubberBandSlowdownMax;
        /// <summary>
        /// Speed share gained per rank behind the desired rank among the bots.
        /// </summary>
        public readonly float RubberBandToRankSpeedupMultiplier;
        /// <summary>
        /// Speed share lost per rank at or ahead of the desired rank. Negative.
        /// </summary>
        public readonly float RubberBandToRankSlowdownMultiplier;
        /// <summary>
        /// The speedup to the desired rank fades when a player is within 10000 units divided by this.
        /// </summary>
        public readonly float RubberBandRankDampeningMultiplier = 0.5f;
        /// <summary>
        /// Distance added to the bot's distance left before comparing it to the target player's.
        /// </summary>
        public readonly float RubberBandPositionAdjustment = 0f;
        /// <summary>
        /// Limits of the thrust share added to or taken from the ship to reach the desired speed.
        /// </summary>
        public readonly float MaxPerformanceSpeedupMultiplier;
        public readonly float MaxPerformanceSlowdownMultiplier = -0.6f;
        /// <summary>
        /// Seconds before a bot uses a weapon mode again, before the mode adds its own delay.
        /// </summary>
        public readonly float FiringDelay;
        /// <summary>
        /// Bots ignore targets they lead by more than this within the lap, in simulation units.
        /// </summary>
        public readonly float MaxDistanceAheadForTargeting;
        /// <summary>
        /// Share of a full charge a bot aims to hold at the start: the multiplier times its driver skill plus the modifier.
        /// Below MinSkillForStartingLineBoost it does not charge at the start.
        /// </summary>
        public readonly float StartingLineBoostModifier;
        public readonly float StartingLineBoostMultiplier;
        public readonly float MinSkillForStartingLineBoost;
        /// <summary>
        /// A bot with at most MaxSkillForStartingLineBoostError skill may overcharge at the start and stall, with the base chance
        /// plus the skill multiplier times how far its skill is below that limit.
        /// </summary>
        public readonly float MaxSkillForStartingLineBoostError;
        public readonly float BaseChanceOfStartingLineBoostError;
        public readonly float StartingLineBoostErrorSkillMultiplier;
        /// <summary>
        /// Multiplies the track's Master expected race time to give the time a bot that has not finished is predicted to take at the race end.
        /// </summary>
        public readonly float ExpectedTrackTimeMultiplier;
        /// <summary>
        /// Combat points a bot finished at the race end is given per weapon depot for each lap it had left, before its combativeness and a random share.
        /// </summary>
        public readonly float FakeCombatPointFactor;
        /// <summary>
        /// In a magnet race, combat points a bot finished at the race end is given for each magnet it could have fired in the time it had left,
        /// before its combativeness and a random share.
        /// </summary>
        public readonly float MagnetFakeCombatPointFactor;
        /// <summary>
        /// In a velocity race, the standard lap speed is multiplied by VelocityModeSpeedMultiplier, and the rubber band speedup,
        /// its limit and the performance speedup limit by VelocityModeRubberBandSpeedupMultiplier.
        /// </summary>
        public readonly float VelocityModeSpeedMultiplier;
        public readonly float VelocityModeRubberBandSpeedupMultiplier;
        /// <summary>
        /// A weapon hit delays a bot by its force times AIConstants.AIForceToTimeScale and CollisionDelayFactor, at least MinWeaponHitDelay.
        /// The delays add up to MaxWeaponHitDelay.
        /// </summary>
        public readonly float CollisionDelayFactor;
        public readonly float MinWeaponHitDelay;
        public readonly float MaxWeaponHitDelay;
        /// <summary>
        /// In a velocity race, multiplies the damage scale a bot gives its ship.
        /// </summary>
        public readonly float VelocityModeForceDampening;
        /// <summary>
        /// Thrust multiplier of a vampire bot: the race's vampire from the start, and a bot once it is converted. Vampires keep it, without rubber banding.
        /// </summary>
        public readonly float VampireBaseThrust;
        /// <summary>
        /// Speed in km/h the native vampire bot's simulation speed is set to before its pre-race initialization replaces it with its standard lap speed,
        /// so no native behaviour keeps it.
        /// </summary>
        public readonly float VampireSimulationSpeed;
        /// <summary>
        /// Seconds after picking up a weapon before a bot heads for a weapon gate again, before its combativeness scales it.
        /// </summary>
        public readonly float WeaponPickupDelay;
        /// <summary>
        /// Seconds after picking up a weapon before a bot uses either of its modes, before its combativeness and the game's delay multiplier scale it.
        /// </summary>
        public readonly float PickupFiringDelay;
        /// <summary>
        /// Chance that a bot takes the way with the least cost at a fork instead of drawing one by weight: the multiplier times its driver skill plus the base chance.
        /// </summary>
        public readonly float IntelligentPathingSkillMultiplier;
        public readonly float IntelligentPathingBaseChance;
        /// <summary>
        /// Magnets stuck on a bot away from the players wear out this many times faster, once more in a knockout race.
        /// </summary>
        public readonly float KillMagnetTimerMultiplier;
        /// <summary>
        /// Multiplies the ship type's TooManyMagnets to give how many magnets on its ship make a bot brake boost to shake them off.
        /// </summary>
        public readonly float TooManyMagnetsMultiplier;

        public BotDifficultyConstants(Difficulties Difficulty)
        {
            this.Difficulty = Difficulty;

            switch (Difficulty)
            {
                case Difficulties.Beginner:
                    StartingLineBoostModifier = 0f;
                    StartingLineBoostMultiplier = 0f;
                    MinSkillForStartingLineBoost = 2f;
                    MaxSkillForStartingLineBoostError = 0f;
                    BaseChanceOfStartingLineBoostError = 0f;
                    StartingLineBoostErrorSkillMultiplier = 0f;
                    BrakeBoostSuccessBase = 0f;
                    BrakeBoostSuccessRange = 0f;
                    EnginePower = 1f;
                    BrakePower = 1f;
                    RubberBandSpeedupMultiplier = 0.03f;
                    RubberBandSpeedupMax = 0.2f;
                    RubberBandSlowdownMultiplier = -0.06f;
                    RubberBandSlowdownMax = -0.3f;
                    RubberBandToRankSpeedupMultiplier = 0.03f;
                    RubberBandToRankSlowdownMultiplier = -0.05f;
                    MaxPerformanceSpeedupMultiplier = 0.4f;
                    FiringDelay = 5f;
                    MaxDistanceAheadForTargeting = 80000f;
                    ExpectedTrackTimeMultiplier = 1.8f;
                    FakeCombatPointFactor = 2f;
                    MagnetFakeCombatPointFactor = 1f;
                    VelocityModeSpeedMultiplier = 1.2f;
                    VelocityModeRubberBandSpeedupMultiplier = 1.3f;
                    CollisionDelayFactor = 3f;
                    MinWeaponHitDelay = 0.5f;
                    MaxWeaponHitDelay = 5f;
                    VelocityModeForceDampening = 0.9f;
                    VampireBaseThrust = 1.5f;
                    VampireSimulationSpeed = 355f;
                    WeaponPickupDelay = 10f;
                    PickupFiringDelay = 4f;
                    IntelligentPathingSkillMultiplier = 0f;
                    IntelligentPathingBaseChance = 0f;
                    KillMagnetTimerMultiplier = 1f;
                    TooManyMagnetsMultiplier = 1f;
                    break;

                case Difficulties.Standard:
                    StartingLineBoostModifier = 0.05f;
                    StartingLineBoostMultiplier = 0.45f;
                    MinSkillForStartingLineBoost = 0.8f;
                    MaxSkillForStartingLineBoostError = 0.5f;
                    BaseChanceOfStartingLineBoostError = 0.05f;
                    StartingLineBoostErrorSkillMultiplier = 0.5f;
                    BrakeBoostSuccessBase = 0.5f;
                    BrakeBoostSuccessRange = 0.25f;
                    EnginePower = 1f;
                    BrakePower = 1f;
                    RubberBandSpeedupMultiplier = 0.03f;
                    RubberBandSpeedupMax = 0.2f;
                    RubberBandSlowdownMultiplier = -0.015f;
                    RubberBandSlowdownMax = -0.3f;
                    RubberBandToRankSpeedupMultiplier = 0.03f;
                    RubberBandToRankSlowdownMultiplier = -0.05f;
                    MaxPerformanceSpeedupMultiplier = 0.4f;
                    FiringDelay = 3.5f;
                    MaxDistanceAheadForTargeting = 80000f;
                    ExpectedTrackTimeMultiplier = 1.5f;
                    FakeCombatPointFactor = 3f;
                    MagnetFakeCombatPointFactor = 2f;
                    VelocityModeSpeedMultiplier = 1.15f;
                    VelocityModeRubberBandSpeedupMultiplier = 1.4f;
                    CollisionDelayFactor = 1f;
                    MinWeaponHitDelay = 0.25f;
                    MaxWeaponHitDelay = 1.5f;
                    VelocityModeForceDampening = 0.8f;
                    VampireBaseThrust = 1.5f;
                    VampireSimulationSpeed = 355f;
                    WeaponPickupDelay = 10f;
                    PickupFiringDelay = 3f;
                    IntelligentPathingSkillMultiplier = 3f;
                    IntelligentPathingBaseChance = -1.4f;
                    KillMagnetTimerMultiplier = 2f;
                    TooManyMagnetsMultiplier = 0.5f;
                    break;

                case Difficulties.Expert:
                    StartingLineBoostModifier = 0.2f;
                    StartingLineBoostMultiplier = 0.65f;
                    MinSkillForStartingLineBoost = 0.3f;
                    MaxSkillForStartingLineBoostError = 0.1f;
                    BaseChanceOfStartingLineBoostError = 0.1f;
                    StartingLineBoostErrorSkillMultiplier = 0.5f;
                    BrakeBoostSuccessBase = 0.7f;
                    BrakeBoostSuccessRange = 0.3f;
                    EnginePower = 1.2f;
                    BrakePower = 1.1f;
                    RubberBandSpeedupMultiplier = 0.045f;
                    RubberBandSpeedupMax = 0.3f;
                    RubberBandSlowdownMultiplier = -0.03f;
                    RubberBandSlowdownMax = -0.15f;
                    RubberBandToRankSpeedupMultiplier = 0.05f;
                    RubberBandToRankSlowdownMultiplier = -0.025f;
                    MaxPerformanceSpeedupMultiplier = 0.6f;
                    FiringDelay = 1f;
                    MaxDistanceAheadForTargeting = 160000f;
                    ExpectedTrackTimeMultiplier = 1.3f;
                    FakeCombatPointFactor = 5f;
                    MagnetFakeCombatPointFactor = 2.5f;
                    VelocityModeSpeedMultiplier = 1.15f;
                    VelocityModeRubberBandSpeedupMultiplier = 1.5f;
                    CollisionDelayFactor = 0.5f;
                    MinWeaponHitDelay = 0.2f;
                    MaxWeaponHitDelay = 0.7f;
                    VelocityModeForceDampening = 0.7f;
                    VampireBaseThrust = 1.7f;
                    VampireSimulationSpeed = 450f;
                    WeaponPickupDelay = 1.5f;
                    PickupFiringDelay = 1f;
                    IntelligentPathingSkillMultiplier = 2f;
                    IntelligentPathingBaseChance = 0.1f;
                    KillMagnetTimerMultiplier = 3f;
                    TooManyMagnetsMultiplier = 0.333f;
                    break;

                case Difficulties.Master:
                    StartingLineBoostModifier = 0.5f;
                    StartingLineBoostMultiplier = 0.5f;
                    MinSkillForStartingLineBoost = 0f;
                    MaxSkillForStartingLineBoostError = 0.1f;
                    BaseChanceOfStartingLineBoostError = 0.001f;
                    StartingLineBoostErrorSkillMultiplier = 0.5f;
                    BrakeBoostSuccessBase = 1f;
                    BrakeBoostSuccessRange = 0f;
                    EnginePower = 1.35f;
                    BrakePower = 1.2f;
                    RubberBandSpeedupMultiplier = 0.05f;
                    RubberBandSpeedupMax = 0.3f;
                    RubberBandSlowdownMultiplier = -0.02f;
                    RubberBandSlowdownMax = -0.1f;
                    RubberBandToRankSpeedupMultiplier = 0.05f;
                    RubberBandToRankSlowdownMultiplier = -0.025f;
                    MaxPerformanceSpeedupMultiplier = 0.6f;
                    FiringDelay = 0.1f;
                    MaxDistanceAheadForTargeting = 10000000f;
                    ExpectedTrackTimeMultiplier = 1f;
                    FakeCombatPointFactor = 6f;
                    MagnetFakeCombatPointFactor = 3f;
                    VelocityModeSpeedMultiplier = 1.2f;
                    VelocityModeRubberBandSpeedupMultiplier = 1.6f;
                    CollisionDelayFactor = 0.25f;
                    MinWeaponHitDelay = 0.1f;
                    MaxWeaponHitDelay = 0.4f;
                    VelocityModeForceDampening = 0.6f;
                    VampireBaseThrust = 2.1f;
                    VampireSimulationSpeed = 525f;
                    WeaponPickupDelay = 0.5f;
                    PickupFiringDelay = 0.5f;
                    IntelligentPathingSkillMultiplier = 2f;
                    IntelligentPathingBaseChance = 0.5f;
                    KillMagnetTimerMultiplier = 4f;
                    TooManyMagnetsMultiplier = 0.2f;
                    break;

                case Difficulties.TopMaster:
                    StartingLineBoostModifier = 0.5f;
                    StartingLineBoostMultiplier = 0.5f;
                    MinSkillForStartingLineBoost = 0f;
                    MaxSkillForStartingLineBoostError = 0.1f;
                    BaseChanceOfStartingLineBoostError = 0.001f;
                    StartingLineBoostErrorSkillMultiplier = 0.5f;
                    BrakeBoostSuccessBase = 1f;
                    BrakeBoostSuccessRange = 0f;
                    EnginePower = 1.45f;
                    BrakePower = 1.4f;
                    RubberBandSpeedupMultiplier = 0.03f;
                    RubberBandSpeedupMax = 0.3f;
                    RubberBandSlowdownMultiplier = -0.06f;
                    RubberBandSlowdownMax = -0.1f;
                    RubberBandToRankSpeedupMultiplier = 0.05f;
                    RubberBandToRankSlowdownMultiplier = -0.025f;
                    MaxPerformanceSpeedupMultiplier = 0.6f;
                    FiringDelay = 1f;
                    MaxDistanceAheadForTargeting = 10000000f;
                    ExpectedTrackTimeMultiplier = 1f;
                    FakeCombatPointFactor = 7f;
                    MagnetFakeCombatPointFactor = 3.5f;
                    VelocityModeSpeedMultiplier = 1.3f;
                    VelocityModeRubberBandSpeedupMultiplier = 1.6f;
                    CollisionDelayFactor = 0.25f;
                    MinWeaponHitDelay = 0.1f;
                    MaxWeaponHitDelay = 0.4f;
                    VelocityModeForceDampening = 0.5f;
                    VampireBaseThrust = 2.1f;
                    VampireSimulationSpeed = 525f;
                    WeaponPickupDelay = 1f;
                    PickupFiringDelay = 1f;
                    IntelligentPathingSkillMultiplier = 2f;
                    IntelligentPathingBaseChance = 0.5f;
                    KillMagnetTimerMultiplier = 4f;
                    TooManyMagnetsMultiplier = 1f;
                    break;

                case Difficulties.TutorialCombat:
                    this.Difficulty = Difficulties.Beginner;
                    StartingLineBoostModifier = 1f;
                    StartingLineBoostMultiplier = 0f;
                    MinSkillForStartingLineBoost = 0f;
                    MaxSkillForStartingLineBoostError = 0f;
                    BaseChanceOfStartingLineBoostError = 0f;
                    StartingLineBoostErrorSkillMultiplier = 0f;
                    BrakeBoostSuccessBase = 0f;
                    BrakeBoostSuccessRange = 0f;
                    EnginePower = 1f;
                    BrakePower = 1f;
                    RubberBandToTimeSkillSpread = 0.1f;
                    RubberBandSpeedupMultiplier = 0.12f;
                    RubberBandSpeedupMax = 0.4f;
                    RubberBandSlowdownMultiplier = -0.12f;
                    RubberBandSlowdownMax = -0.4f;
                    RubberBandToRankSpeedupMultiplier = 0.001f;
                    RubberBandToRankSlowdownMultiplier = -0.001f;
                    RubberBandRankDampeningMultiplier = 1f;
                    MaxPerformanceSpeedupMultiplier = 0.4f;
                    FiringDelay = 5f;
                    MaxDistanceAheadForTargeting = 80000f;
                    ExpectedTrackTimeMultiplier = 1.8f;
                    FakeCombatPointFactor = 2f;
                    MagnetFakeCombatPointFactor = 1f;
                    VelocityModeSpeedMultiplier = 1.2f;
                    VelocityModeRubberBandSpeedupMultiplier = 1.5f;
                    CollisionDelayFactor = 0.5f;
                    MinWeaponHitDelay = 0.2f;
                    MaxWeaponHitDelay = 2f;
                    VelocityModeForceDampening = 0.9f;
                    VampireBaseThrust = 1.5f;
                    VampireSimulationSpeed = 355f;
                    WeaponPickupDelay = 10f;
                    PickupFiringDelay = 4f;
                    IntelligentPathingSkillMultiplier = 3f;
                    IntelligentPathingBaseChance = -1.85f;
                    KillMagnetTimerMultiplier = 1f;
                    TooManyMagnetsMultiplier = 1.3f;
                    break;

                case Difficulties.Invitational:
                    this.Difficulty = Difficulties.Beginner;
                    StartingLineBoostModifier = 1f;
                    StartingLineBoostMultiplier = 0f;
                    MinSkillForStartingLineBoost = 0.7f;
                    MaxSkillForStartingLineBoostError = 0.5f;
                    BaseChanceOfStartingLineBoostError = 0.05f;
                    StartingLineBoostErrorSkillMultiplier = 0f;
                    BrakeBoostSuccessBase = 0f;
                    BrakeBoostSuccessRange = 0f;
                    EnginePower = 1f;
                    BrakePower = 1.2f;
                    RubberBandToTimeSkillSpread = 0.5f;
                    RubberBandSpeedupMultiplier = 0.02f;
                    RubberBandSpeedupMax = 0.2f;
                    RubberBandSlowdownMultiplier = -0.04f;
                    RubberBandSlowdownMax = -0.2f;
                    RubberBandToRankSpeedupMultiplier = 0.001f;
                    RubberBandToRankSlowdownMultiplier = -0.001f;
                    RubberBandRankDampeningMultiplier = 1f;
                    RubberBandPositionAdjustment = 200f;
                    MaxPerformanceSpeedupMultiplier = 0.4f;
                    FiringDelay = 5f;
                    MaxDistanceAheadForTargeting = 80000f;
                    ExpectedTrackTimeMultiplier = 1.8f;
                    FakeCombatPointFactor = 2f;
                    MagnetFakeCombatPointFactor = 1f;
                    VelocityModeSpeedMultiplier = 1.2f;
                    VelocityModeRubberBandSpeedupMultiplier = 1.2f;
                    CollisionDelayFactor = 0.5f;
                    MinWeaponHitDelay = 0.2f;
                    MaxWeaponHitDelay = 2f;
                    VelocityModeForceDampening = 0.9f;
                    VampireBaseThrust = 1.5f;
                    VampireSimulationSpeed = 355f;
                    WeaponPickupDelay = 10f;
                    PickupFiringDelay = 4f;
                    IntelligentPathingSkillMultiplier = 3f;
                    IntelligentPathingBaseChance = -1.85f;
                    KillMagnetTimerMultiplier = 1f;
                    TooManyMagnetsMultiplier = 1.3f;
                    break;
            }
        }

        /// <summary>
        /// A career event's difficulty, as FIAIBuilder.Initialize and BlendDifficulties (0x82d20578 in default.xex) make it: the difficulty's values,
        /// with the ones the original blends moved toward the next difficulty's by the blending, clamped from 0 to 1. TopMaster, TutorialCombat and Invitational blend with themselves.
        /// </summary>
        public BotDifficultyConstants(Difficulties Difficulty, float Blending)
            : this(Difficulty)
        {
            float ClampedBlending = MathHelper.Clamp(Blending, 0f, 1f);
            BotDifficultyConstants NextDifficulty = new BotDifficultyConstants(GetNextDifficulty(Difficulty));

            VelocityModeSpeedMultiplier = MathHelper.Lerp(VelocityModeSpeedMultiplier, NextDifficulty.VelocityModeSpeedMultiplier, ClampedBlending);
            VelocityModeRubberBandSpeedupMultiplier = MathHelper.Lerp(VelocityModeRubberBandSpeedupMultiplier, NextDifficulty.VelocityModeRubberBandSpeedupMultiplier, ClampedBlending);
            MaxDistanceAheadForTargeting = MathHelper.Lerp(MaxDistanceAheadForTargeting, NextDifficulty.MaxDistanceAheadForTargeting, ClampedBlending);
            MaxWeaponHitDelay = MathHelper.Lerp(MaxWeaponHitDelay, NextDifficulty.MaxWeaponHitDelay, ClampedBlending);
            MinWeaponHitDelay = MathHelper.Lerp(MinWeaponHitDelay, NextDifficulty.MinWeaponHitDelay, ClampedBlending);
            BrakeBoostSuccessBase = MathHelper.Lerp(BrakeBoostSuccessBase, NextDifficulty.BrakeBoostSuccessBase, ClampedBlending);
            BrakeBoostSuccessRange = MathHelper.Lerp(BrakeBoostSuccessRange, NextDifficulty.BrakeBoostSuccessRange, ClampedBlending);
            RubberBandPositionAdjustment = MathHelper.Lerp(RubberBandPositionAdjustment, NextDifficulty.RubberBandPositionAdjustment, ClampedBlending);
            EnginePower = MathHelper.Lerp(EnginePower, NextDifficulty.EnginePower, ClampedBlending);
            BrakePower = MathHelper.Lerp(BrakePower, NextDifficulty.BrakePower, ClampedBlending);
            VampireBaseThrust = MathHelper.Lerp(VampireBaseThrust, NextDifficulty.VampireBaseThrust, ClampedBlending);
            VampireSimulationSpeed = MathHelper.Lerp(VampireSimulationSpeed, NextDifficulty.VampireSimulationSpeed, ClampedBlending);
            WeaponPickupDelay = MathHelper.Lerp(WeaponPickupDelay, NextDifficulty.WeaponPickupDelay, ClampedBlending);
            PickupFiringDelay = MathHelper.Lerp(PickupFiringDelay, NextDifficulty.PickupFiringDelay, ClampedBlending);
            IntelligentPathingSkillMultiplier = MathHelper.Lerp(IntelligentPathingSkillMultiplier, NextDifficulty.IntelligentPathingSkillMultiplier, ClampedBlending);
            IntelligentPathingBaseChance = MathHelper.Lerp(IntelligentPathingBaseChance, NextDifficulty.IntelligentPathingBaseChance, ClampedBlending);
            KillMagnetTimerMultiplier = MathHelper.Lerp(KillMagnetTimerMultiplier, NextDifficulty.KillMagnetTimerMultiplier, ClampedBlending);
            TooManyMagnetsMultiplier = MathHelper.Lerp(TooManyMagnetsMultiplier, NextDifficulty.TooManyMagnetsMultiplier, ClampedBlending);
        }

        private static Difficulties GetNextDifficulty(Difficulties Difficulty)
        {
            if (Difficulty == Difficulties.TopMaster || Difficulty == Difficulties.TutorialCombat || Difficulty == Difficulties.Invitational)
            {
                return Difficulty;
            }

            return Difficulty + 1;
        }
    }
}
