using FMOD;
using Microsoft.Xna.Framework.Content;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class CreatureDeathAnimation : BattleAbilityAnimation
    {
        public readonly string AnimationPath;

        public CreatureDeathAnimation(BattleCreatureInfo DefeatedCreature, string AnimationPath)
            : base(DefeatedCreature)
        {
            this.AnimationPath = AnimationPath;
        }

        public override void Start(BattleAbilityPlayback Playback, ContentManager Content)
        {
            CreatureCardAnimation CardAnimation = new CreatureCardAnimation(AnimationPath, AnimatedCreature, Playback.IsOnRight(AnimatedCreature), false, true, Content);
            Playback.PlayCardAnimation(CardAnimation);
            AnimatedCreature.HideBattleCard = true;

            FMODSound DeathSound = BattleCardDeathAnimation.PlayDeathSound(AnimatedCreature.Creature);
            if (DeathSound != null)
            {
                Playback.KeepSoundPlaying(DeathSound);
            }
        }
    }
}
