using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //The spell user takes the top card of target player's book. A full hand takes nothing.
    public sealed class TakeTopBookCardEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Take Top Book Card";

        private const int HandLimit = 6;

        public TakeTopBookCardEffect()
            : base(Name, false)
        {
        }

        public TakeTopBookCardEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void Save(BinaryWriter BW)
        {
        }

        public override bool CanActivate()
        {
            return Params.GlobalContext.SelfCreature.Owner.ListRemainingCardInDeck.Count > 0;
        }

        public override bool PreviewForAI()
        {
            if (Params.AIEffectPreview.SpellContext == null)
            {
                return false;
            }

            SpellActivationContext SpellContext = Params.AIEffectPreview.SpellContext;
            Player SpellUser = SpellContext.SpellUser;
            int HandSize = SpellUser.ListCardInHand.Count;
            if (SpellContext.HandSpell != null)
            {
                HandSize -= SpellContext.HandSpell.DiscardCost + 1;
            }

            if (HandSize >= HandLimit)
            {
                Params.AIEffectPreview.TargetExcludedByAI = true;
            }

            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(SpellBoardValue.GetExpectedDrawValue(SpellContext.Target.ListRemainingCardInDeck));
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            Player CardOwner = LocalContext.SelfCreature.Owner;
            Player SpellUser = LocalContext.SpellContext.SpellUser;
            if (CardOwner.ListRemainingCardInDeck.Count == 0 || SpellUser.ListCardInHand.Count >= HandLimit)
            {
                return null;
            }

            Card TakenCard = CardOwner.ListRemainingCardInDeck[0];
            CardOwner.ListRemainingCardInDeck.RemoveAt(0);
            SpellUser.ListCardInHand.Add(TakenCard);
            return "Take " + TakenCard.Name;
        }

        protected override BaseEffect DoCopy()
        {
            return new TakeTopBookCardEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
