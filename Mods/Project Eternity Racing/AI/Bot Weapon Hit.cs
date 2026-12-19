using System;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The time a bot spends recovering from weapon blasts, during which it neither steers nor uses its weapon.
    /// Each hit adds its force, in simulation units, times AIForceToTimeScale and the difficulty's collision delay factor, at least the minimum hit delay,
    /// then multiplied by VelocityHitDelayMultiplier in a velocity race. The delays add up to the maximum hit delay.
    /// The cannon ball blast is the only weapon that delays a bot here. Natively, air blasts only delay the bots flagged as affected by them,
    /// which no bot is, and the projectiles' physical contacts and the level mines that also delay them do not exist in this game.
    /// </summary>
    public class BotWeaponHit
    {
        /// <summary>
        /// A hit with no more force than this is ignored.
        /// </summary>
        private const float MinimumHitForce = 1e-8f;

        private readonly AIConstants AI;
        private readonly BotDifficultyConstants BotDifficulty;
        private readonly RacingMap.RaceModes RaceMode;
        /// <summary>
        /// Seconds of recovery left.
        /// </summary>
        public float HitTimer { get; private set; }

        public BotWeaponHit(AIConstants AI, BotDifficultyConstants BotDifficulty, RacingMap.RaceModes RaceMode)
        {
            this.AI = AI;
            this.BotDifficulty = BotDifficulty;
            this.RaceMode = RaceMode;

            HitTimer = 0f;
        }

        public void AddHit(float HitForce)
        {
            if (HitForce <= MinimumHitForce)
            {
                return;
            }

            float HitDelay = MathF.Max(HitForce * AI.AIForceToTimeScale * BotDifficulty.CollisionDelayFactor, BotDifficulty.MinWeaponHitDelay);
            if (RaceMode == RacingMap.RaceModes.Velocity)
            {
                HitDelay *= AI.VelocityHitDelayMultiplier;
            }

            HitTimer = MathF.Min(HitTimer + HitDelay, BotDifficulty.MaxWeaponHitDelay);
        }

        public bool IsRecovering()
        {
            return HitTimer > 0f;
        }

        public void UpdateRecovery(float DeltaTime)
        {
            HitTimer = MathF.Max(HitTimer - DeltaTime, 0f);
        }
    }
}
