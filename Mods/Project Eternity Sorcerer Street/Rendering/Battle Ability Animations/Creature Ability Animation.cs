using Microsoft.Xna.Framework.Content;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class CreatureAbilityAnimation : BattleAbilityAnimation
    {
        public readonly string AnimationPath;
        public readonly Card PresentedCard;
        public readonly int CardArtworkChangeFrame;

        public CreatureAbilityAnimation(BattleCreatureInfo AnimatedCreature, string AnimationPath)
            : this(AnimatedCreature, AnimationPath, null, -1)
        {
        }

        public CreatureAbilityAnimation(BattleCreatureInfo AnimatedCreature, string AnimationPath, Card PresentedCard)
            : this(AnimatedCreature, AnimationPath, PresentedCard, -1)
        {
        }

        public CreatureAbilityAnimation(BattleCreatureInfo AnimatedCreature, string AnimationPath, int CardArtworkChangeFrame)
            : this(AnimatedCreature, AnimationPath, null, CardArtworkChangeFrame)
        {
        }

        private CreatureAbilityAnimation(BattleCreatureInfo AnimatedCreature, string AnimationPath, Card PresentedCard, int CardArtworkChangeFrame)
            : base(AnimatedCreature)
        {
            this.AnimationPath = AnimationPath;
            this.PresentedCard = PresentedCard;
            this.CardArtworkChangeFrame = CardArtworkChangeFrame;
        }

        public override void Start(BattleAbilityPlayback Playback, ContentManager Content)
        {
            CreatureCardAnimation CardAnimation = new CreatureCardAnimation(AnimationPath, AnimatedCreature, Playback.IsOnRight(AnimatedCreature), false, false, Content);
            CardAnimation.SetPresentedCard(PresentedCard, null);
            Playback.PlayCardAnimation(CardAnimation);
            CardAnimation.Animation.SetCardArtworkChangeFrame(CardArtworkChangeFrame);
        }
    }
}
