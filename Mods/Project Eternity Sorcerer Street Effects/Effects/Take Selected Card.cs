using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class TakeSelectedCardEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Take Selected Card";
        private const int MaximumHeldCardsBase = 3;
        private const int EffectivenessPerHeldCard = 3;

        public TakeSelectedCardEffect()
            : base(Name, false)
        {
        }

        public TakeSelectedCardEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void Save(BinaryWriter BW)
        {
        }

        public override bool PreviewForAI()
        {
            if (Params.AIEffectPreview.SpellContext == null)
            {
                return false;
            }

            SpellActivationContext SpellContext = Params.AIEffectPreview.SpellContext;
            if (SpellContext.Location == SpellActivationContext.CardLocations.Hand && SpellContext.Target != SpellContext.SpellUser && HasEnoughOfStolenTypeAI(SpellContext))
            {
                Params.AIEffectPreview.TargetExcludedByAI = true;
            }

            AISpellResourcesEstimates ResourceEstimates = Params.AIEffectPreview.ResourceEstimates;
            ResourceEstimates.EstimateTakingSelectedCard(out bool SelectedCardEstimated);
            return SelectedCardEstimated;
        }

        private bool HasEnoughOfStolenTypeAI(SpellActivationContext SpellContext)
        {
            string StolenCardType = SpellContext.SelectedCardType;
            if (SpellContext.SelectedCard != null)
            {
                StolenCardType = SpellContext.SelectedCard.CardType;
            }

            int MaximumHeldCards = MaximumHeldCardsBase - Params.AIEffectPreview.SpellUserPreferences.SpellEffectiveness / EffectivenessPerHeldCard;
            return SpellContext.SpellUser.GetHandCardCount(StolenCardType) > MaximumHeldCards;
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            SpellActivationContext TargetSpellContext = LocalContext.SpellContext;
            Player CardOwner = TargetSpellContext.Target;
            Card SelectedCard = TargetSpellContext.SelectedCard;
            List<Card> ListSourceCard = CardOwner.ListRemainingCardInDeck;
            if (TargetSpellContext.Location == SpellActivationContext.CardLocations.Hand)
            {
                ListSourceCard = CardOwner.ListCardInHand;
            }
            if (!ListSourceCard.Remove(SelectedCard))
            {
                return null;
            }

            TargetSpellContext.SpellUser.ListCardInHand.Add(SelectedCard);
            return "Take " + SelectedCard.Name;
        }

        protected override BaseEffect DoCopy()
        {
            return new TakeSelectedCardEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
