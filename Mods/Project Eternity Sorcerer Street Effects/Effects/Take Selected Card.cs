using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class TakeSelectedCardEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Take Selected Card";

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
            AISpellResourcesEstimates ResourceEstimates = Params.AISpellPreview.ResourceEstimates;

            ResourceEstimates.EstimateTakingSelectedCard(out bool SelectedCardEstimated);
            return SelectedCardEstimated;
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
