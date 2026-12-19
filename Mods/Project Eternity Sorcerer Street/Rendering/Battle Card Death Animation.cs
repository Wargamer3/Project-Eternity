using FMOD;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public static class BattleCardDeathAnimation
    {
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

                if (DeathAnimationPath == VoiceOnlyAnimationPath)
                {
                    Context.AbilityPlayback.QueueAnimation(new CreatureDeathVoice(DefeatedCreature));
                }
                else
                {
                    Context.AbilityPlayback.QueueAnimation(new CreatureDeathAnimation(DefeatedCreature, DeathAnimationPath));
                }
            }

            DefeatedCreature.PendingCardDeathAnimationPath = null;
        }

        public static FMODSound PlayDeathSound(CreatureCard DefeatedCreature)
        {
            if (GameScreen.FMODSystem == null)
            {
                return null;
            }

            string DeathSoundPath = DefeatedCreature.GetDeathSoundPath();
            if (DeathSoundPath == null)
            {
                return null;
            }

            FMODSound DeathSound = new FMODSound(GameScreen.FMODSystem, DeathSoundPath);
            DeathSound.SetLoop(false);
            DeathSound.Play();
            return DeathSound;
        }
    }
}
