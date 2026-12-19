using Microsoft.Xna.Framework.Content;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class CreatureDisplacementAnimation : BattleAbilityAnimation
    {
        private const string DisplacementMessage = "Blown away";
        public readonly string AnimationPath;

        public CreatureDisplacementAnimation(BattleCreatureInfo DisplacedCreature, string AnimationPath)
            : base(DisplacedCreature)
        {
            this.AnimationPath = AnimationPath;
        }

        public override void Start(BattleAbilityPlayback Playback, ContentManager Content)
        {
            CreatureCardAnimation CardAnimation = new CreatureCardAnimation(AnimationPath, AnimatedCreature, Playback.IsOnRight(AnimatedCreature), false, true, Content);
            CardAnimation.SetPresentedCard(AnimatedCreature.Creature, null);
            Playback.PlayCardAnimation(CardAnimation);
            if (AnimatedCreature.DisplacedFromBattle)
            {
                Playback.ShowMessage(AnimatedCreature, DisplacementMessage);
            }
        }
    }
}
