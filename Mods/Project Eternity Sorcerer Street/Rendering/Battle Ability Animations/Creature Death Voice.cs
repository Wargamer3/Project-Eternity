using Microsoft.Xna.Framework.Content;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class CreatureDeathVoice : BattleAbilityAnimation
    {
        public CreatureDeathVoice(BattleCreatureInfo DefeatedCreature)
            : base(DefeatedCreature)
        {
        }

        public override void Start(BattleAbilityPlayback Playback, ContentManager Content)
        {
            AnimatedCreature.HideBattleCard = true;
            Playback.WaitForDeathSound(BattleCardDeathAnimation.PlayDeathSound(AnimatedCreature.Creature));
        }
    }
}
