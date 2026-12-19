using System;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// How a bot fights, from its aiming skill and combativeness. The combativeness widens the flight cone, in which a targeted weapon's target
    /// must stay, from the minimum targeting cone by the cone variance. On the side opposite its destination, the target must be within half the cone.
    /// A more combative bot also waits less between shots and after picking up a weapon. The aiming skill scales the error a shot may have to count as aimed:
    /// twice the weapon's at 0, the weapon's at 0.5, three quarters of it at 1 and half at 2. It also sets how long a shot may fly in the firing solution,
    /// which bounds the range of the projectile weapons.
    /// A hunter's cone holds every direction, on both sides. A bot warned in a knockout race acts as if it had no combativeness.
    /// </summary>
    public class BotPersonality
    {
        private const float DegreesToRadians = MathF.PI / 180f;
        /// <summary>
        /// The targeting controller's time step, its most search steps and the time its search starts from.
        /// </summary>
        private const float FiringSolutionTimeStep = 0.1f;
        private const int FiringSolutionMaxIterations = 30;
        private const float FiringSolutionStartingTime = 0.01f;
        /// <summary>
        /// Share of the most search steps kept at no aiming skill, and share added up to an aiming skill of 1.
        /// </summary>
        private const float FiringSolutionIterationsBase = 0.75f;
        private const float FiringSolutionIterationsPerAimingSkill = 0.25f;

        private readonly AIConstants AI;
        private readonly BotConstants Bot;
        private readonly BotDifficultyConstants BotDifficulty;
        private readonly bool IsHunter;
        public readonly float AimingSkill;
        public readonly float OriginalCombativeness;
        public readonly float TargetingErrorModifier;
        /// <summary>
        /// Longest flight, in seconds, the firing solution looks for.
        /// </summary>
        public readonly float FiringSolutionTimeLimit;
        public float Combativeness { get; private set; }
        /// <summary>
        /// Cosines of the flight cone, toward the destination's side and toward the other side.
        /// </summary>
        public float FlightConeWidth { get; private set; }
        public float OutsideFlightConeWidth { get; private set; }
        /// <summary>
        /// The difficulty's firing delay, longer for less combative bots.
        /// </summary>
        public float FiringDelay { get; private set; }
        /// <summary>
        /// The difficulty's delay before using a weapon just picked up, longer for less combative bots.
        /// </summary>
        public float PickupFiringDelay { get; private set; }
        private bool IsKnockoutWarned;

        public BotPersonality(AIConstants AI, BotConstants Bot, BotDifficultyConstants BotDifficulty, float AimingSkill, float Combativeness, bool IsHunter)
        {
            this.AI = AI;
            this.Bot = Bot;
            this.BotDifficulty = BotDifficulty;
            this.AimingSkill = AimingSkill;
            this.IsHunter = IsHunter;
            OriginalCombativeness = Combativeness;
            TargetingErrorModifier = GetTargetingErrorModifier(AimingSkill);
            FiringSolutionTimeLimit = GetFiringSolutionTimeLimit(AimingSkill);
            IsKnockoutWarned = false;

            SetCombativeness(Combativeness);
        }

        /// <summary>
        /// A warned bot loses its combativeness until the warning ends.
        /// </summary>
        public void SetKnockoutWarning(bool IsWarned)
        {
            if (IsWarned == IsKnockoutWarned)
            {
                return;
            }

            IsKnockoutWarned = IsWarned;
            if (IsWarned)
            {
                SetCombativeness(0f);
            }
            else
            {
                SetCombativeness(OriginalCombativeness);
            }
        }

        private void SetCombativeness(float NewCombativeness)
        {
            Combativeness = NewCombativeness;

            float TargetingCone = Bot.MinimumTargetingCone + Bot.TargetingConeVariance * Combativeness;
            if (IsHunter)
            {
                TargetingCone = Bot.HunterMinimumTargetingCone + Bot.HunterTargetingConeVariance * Combativeness;
            }

            float TargetingConeRadians = TargetingCone * DegreesToRadians;
            FlightConeWidth = MathF.Cos(TargetingConeRadians);
            OutsideFlightConeWidth = MathF.Cos(TargetingConeRadians * 0.5f);
            if (IsHunter)
            {
                OutsideFlightConeWidth = FlightConeWidth;
            }

            float DelayMultiplier = AI.MaxSkillBasedDelayIncrease - AI.SkillBasedDelayIncreaseRange * Combativeness;
            FiringDelay = BotDifficulty.FiringDelay * DelayMultiplier;
            PickupFiringDelay = BotDifficulty.PickupFiringDelay * DelayMultiplier;
        }

        /// <summary>
        /// Above 1, from three quarters down to half at 2. Up to 1, from twice at 0 to once at 0.5, then down to three quarters at 1.
        /// </summary>
        private static float GetTargetingErrorModifier(float AimingSkill)
        {
            if (AimingSkill > 1f)
            {
                return 0.75f - 0.25f * MathF.Min(AimingSkill - 1f, 1f);
            }

            float SkillGap = MathF.Abs((AimingSkill - 0.5f) * 2f);
            if (AimingSkill > 0.5f)
            {
                return 1f - 0.25f * SkillGap;
            }

            return 1f + SkillGap;
        }

        /// <summary>
        /// The search steps run from three quarters of the most at no aiming skill to all of them at 1, rounded down; each step adds the time step
        /// (SetAimingSkill, 0x82D3C530 in default.xex).
        /// </summary>
        private static float GetFiringSolutionTimeLimit(float AimingSkill)
        {
            float IterationsShare = FiringSolutionIterationsBase + FiringSolutionIterationsPerAimingSkill * MathF.Min(AimingSkill, 1f);
            int Iterations = (int)(IterationsShare * FiringSolutionMaxIterations);

            return FiringSolutionTimeStep * Iterations + FiringSolutionStartingTime;
        }
    }
}
