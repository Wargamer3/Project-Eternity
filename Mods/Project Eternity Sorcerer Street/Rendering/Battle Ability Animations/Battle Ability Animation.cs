using Microsoft.Xna.Framework.Content;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public abstract class BattleAbilityAnimation
    {
        public readonly BattleCreatureInfo AnimatedCreature;

        protected BattleAbilityAnimation(BattleCreatureInfo AnimatedCreature)
        {
            this.AnimatedCreature = AnimatedCreature;
        }

        public abstract void Start(BattleAbilityPlayback Playback, ContentManager Content);
    }
}
