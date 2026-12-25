using System.IO;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //The spell user takes a random card from target player's hand. A full hand takes nothing.
    public sealed class TakeRandomHandCardEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Take Random Hand Card";

        private const int HandLimit = 6;

        public TakeRandomHandCardEffect()
            : base(Name, false)
        {
        }

        public TakeRandomHandCardEffect(SorcererStreetBattleParams Params)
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
            return Params.GlobalContext.SelfCreature.Owner.ListCardInHand.Count > 0;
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

            long TakenCardValue = SpellBoardValue.GetExpectedHandCardValueForAI(SpellContext.Target, SpellContext.SpellUser);
            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(TakenCardValue - SpellBoardValue.GetTargetGoldEstimateForSpellUser(SpellContext, TakenCardValue));
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            Player CardOwner = LocalContext.SelfCreature.Owner;
            Player SpellUser = LocalContext.SpellContext.SpellUser;
            if (CardOwner.ListCardInHand.Count == 0 || SpellUser.ListCardInHand.Count >= HandLimit)
            {
                return null;
            }

            int CardIndex = RandomHelper.Next(CardOwner.ListCardInHand.Count);
            Card TakenCard = CardOwner.ListCardInHand[CardIndex];
            CardOwner.ListCardInHand.RemoveAt(CardIndex);
            SpellUser.ListCardInHand.Add(TakenCard);
            return "Take " + TakenCard.Name;
        }

        protected override BaseEffect DoCopy()
        {
            return new TakeRandomHandCardEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
