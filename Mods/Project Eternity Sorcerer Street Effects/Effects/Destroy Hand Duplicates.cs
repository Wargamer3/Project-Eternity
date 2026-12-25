using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Destroys the cards the target player holds at least twice.
    /// </summary>
    public sealed class DestroyHandDuplicatesEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Destroy Hand Duplicates";

        public DestroyHandDuplicatesEffect()
            : this(null)
        {
        }

        public DestroyHandDuplicatesEffect(SorcererStreetBattleParams Params)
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
            return true;
        }

        public override bool PreviewForAI()
        {
            SpellActivationContext SpellContext = Params.AIEffectPreview.SpellContext;
            if (SpellContext == null)
            {
                return false;
            }

            long DuplicateValue = 0;
            foreach (Card DuplicateCard in GetDuplicateCards(SpellContext.Target, SpellContext.CastingCard))
            {
                if (!SpellBoardValue.IsUnknownToAI(DuplicateCard, SpellContext.Target, SpellContext.SpellUser))
                {
                    DuplicateValue += SpellBoardValue.GetCardValueForAI(DuplicateCard);
                }
            }

            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(SpellBoardValue.GetTargetGoldEstimateForSpellUser(SpellContext, -DuplicateValue));
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            Player CardOwner = LocalContext.SelfCreature.Owner;
            List<Card> ListDuplicateCard = GetDuplicateCards(CardOwner, LocalContext.SpellContext.CastingCard);
            foreach (Card DuplicateCard in ListDuplicateCard)
            {
                CardOwner.ListCardInHand.Remove(DuplicateCard);
            }

            return "Destroy " + ListDuplicateCard.Count + " Cards";
        }

        private static List<Card> GetDuplicateCards(Player CardOwner, Card CastingCard)
        {
            List<Card> ListDuplicateCard = new List<Card>();
            foreach (Card HandCard in CardOwner.ListCardInHand)
            {
                if (HandCard != CastingCard && CountCopies(CardOwner, HandCard, CastingCard) > 1)
                {
                    ListDuplicateCard.Add(HandCard);
                }
            }

            return ListDuplicateCard;
        }

        private static int CountCopies(Player CardOwner, Card CopiedCard, Card CastingCard)
        {
            int CopyCount = 0;
            foreach (Card HandCard in CardOwner.ListCardInHand)
            {
                if (HandCard != CastingCard && HandCard.CardType == CopiedCard.CardType && HandCard.Path == CopiedCard.Path)
                {
                    CopyCount++;
                }
            }

            return CopyCount;
        }

        protected override BaseEffect DoCopy()
        {
            return new DestroyHandDuplicatesEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
