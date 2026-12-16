namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Queues the animation that removes a defeated combatant's card from the battle screen.</summary>
    public static class BattleCardDeathAnimation
    {
        // Stored as a card's death animation path when its death only plays the death sound.
        public const string VoiceOnlyAnimationPath = ":voice-only";
        private const string DefaultInvaderAnimationPath = "Sorcerer Street/Impact Burst Invader Card Death";
        private const string DefaultDefenderAnimationPath = "Sorcerer Street/Impact Burst Defender Card Death";

        public static bool HasCardDeath(BattleCreatureInfo DefeatedCreature)
        {
            return DefeatedCreature.FinalHP <= 0 && !DefeatedCreature.DisplacedFromBattle && !DefeatedCreature.DefeatReturnSucceeded;
        }

        public static void QueueCardDeathAnimation(SorcererStreetBattleContext Context, BattleCreatureInfo DefeatedCreature)
        {
            if (HasCardDeath(DefeatedCreature))
            {
                string DeathAnimationPath = DefeatedCreature.PendingCardDeathAnimationPath;
                if (string.IsNullOrWhiteSpace(DeathAnimationPath))
                {
                    DeathAnimationPath = DefaultInvaderAnimationPath;
                    if (DefeatedCreature == Context.DefenderCreature)
                    {
                        DeathAnimationPath = DefaultDefenderAnimationPath;
                    }
                }

                Context.AbilityPlayback.QueueAnimation(new BattleAbilityAnimation(DefeatedCreature, DeathAnimationPath, null, null, true, -1, true));
            }

            DefeatedCreature.PendingCardDeathAnimationPath = null;
        }
    }
}
