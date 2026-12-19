using Microsoft.Xna.Framework.Content;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ItemTransferAnimation : BattleAbilityAnimation
    {
        public readonly string AnimationPath;
        public readonly Card TransferredItem;

        public ItemTransferAnimation(BattleCreatureInfo PreviousHolder, string AnimationPath, Card TransferredItem)
            : base(PreviousHolder)
        {
            this.AnimationPath = AnimationPath;
            this.TransferredItem = TransferredItem;
        }

        public override void Start(BattleAbilityPlayback Playback, ContentManager Content)
        {
            CreatureCardAnimation CardAnimation = new CreatureCardAnimation(AnimationPath, AnimatedCreature, Playback.IsOnRight(AnimatedCreature), false, false, Content);
            CardAnimation.SetPresentedCard(TransferredItem, Playback.GetOpponent(AnimatedCreature));
            Playback.PlayCardAnimation(CardAnimation);
        }
    }
}
