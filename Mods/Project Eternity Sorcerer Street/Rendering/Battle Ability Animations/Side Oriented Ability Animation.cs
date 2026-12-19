using Microsoft.Xna.Framework.Content;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SideOrientedAbilityAnimation : BattleAbilityAnimation
    {
        public readonly string AnimationPath;
        public readonly Card PresentedCard;

        public SideOrientedAbilityAnimation(BattleCreatureInfo AnimatedCreature, string AnimationPath, Card PresentedCard)
            : base(AnimatedCreature)
        {
            this.AnimationPath = AnimationPath;
            this.PresentedCard = PresentedCard;
        }

        public override void Start(BattleAbilityPlayback Playback, ContentManager Content)
        {
            CreatureCardAnimation CardAnimation = new CreatureCardAnimation(AnimationPath, AnimatedCreature, Playback.IsOnRight(AnimatedCreature), false, true, Content);
            CardAnimation.SetPresentedCard(PresentedCard, null);
            Playback.PlayCardAnimation(CardAnimation);
        }
    }
}
