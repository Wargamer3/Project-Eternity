using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public abstract class ActionPanelSpellDiscards : ActionPanelSpellCardChoice
    {
        private readonly Card[] ArrayDiscardChoice;
        private readonly List<Card> ListDiscardedCard;
        private readonly Card ExcludedCard;
        private readonly int DiscardCost;
        private readonly Player SpellUser;
        private readonly Card CastingCard;
        private readonly SpellSource Source;

        protected ActionPanelSpellDiscards(SorcererStreetMap Map, Player SpellUser, Card CastingCard, SpellSource Source, int DiscardCost, Card[] ArrayDiscardChoice, List<Card> ListDiscardedCard, Card ExcludedCard)
            : base(Map, SpellUser, SpellUser, "Choose discard " + (ListDiscardedCard.Count + 1) + " of " + DiscardCost, ArrayDiscardChoice.Length)
        {
            this.ArrayDiscardChoice = ArrayDiscardChoice;
            this.ListDiscardedCard = ListDiscardedCard;
            this.ExcludedCard = ExcludedCard;
            this.DiscardCost = DiscardCost;
            this.SpellUser = SpellUser;
            this.CastingCard = CastingCard;
            this.Source = Source;
        }

        protected override void Choose(int ChoiceIndex)
        {
            ListDiscardedCard.Add(ArrayDiscardChoice[ChoiceIndex]);
            if (ListDiscardedCard.Count == DiscardCost)
            {
                CastSpell(ListDiscardedCard);
                return;
            }

            Card[] ArrayNextDiscardChoice = GetDiscardChoices(SpellUser, CastingCard, ListDiscardedCard, ExcludedCard);
            if (ArrayNextDiscardChoice.Length < DiscardCost - ListDiscardedCard.Count)
            {
                ActionPanelSpellChoiceMessage.ShowCastFailure(Map, SpellUser, CastingCard, Source, "Not enough cards to pay the discard cost.");
                return;
            }

            Map.ListActionMenuChoice.AddToPanelListAndSelect(NextChoice(DiscardCost, ArrayNextDiscardChoice, ListDiscardedCard, ExcludedCard));
        }

        protected abstract ActionPanelSpellDiscards NextChoice(int DiscardCost, Card[] ArrayDiscardChoice, List<Card> ListDiscardedCard, Card ExcludedCard);

        protected abstract void CastSpell(IReadOnlyList<Card> ListDiscardedCard);

        /// <summary>
        /// Number of cards still to discard, none when a Synthesis already chose them.
        /// </summary>
        public static int GetDiscardCost(SorcererStreetMap Map, SpellActivationContext SpellContext)
        {
            SpellCard Spell = SpellContext.HandSpell;
            if (Spell == null || SpellContext.ListDiscardedCard != null)
            {
                return 0;
            }

            if (Spell.DiscardCost > 0 && (Map.IsOnlineClient || Map.OnlineServer != null))
            {
                throw new NotSupportedException("Spell discard choices are not implemented for online play.");
            }
            return Spell.DiscardCost;
        }

        public static Card[] GetDiscardChoices(Player SpellUser, Card CastingCard, List<Card> ListDiscardedCard, Card ExcludedCard)
        {
            List<Card> ListDiscardChoice = new List<Card>();
            foreach (Card CardInHand in SpellUser.ListCardInHand)
            {
                if (CardInHand != CastingCard && CardInHand != ExcludedCard && !ListDiscardedCard.Contains(CardInHand))
                {
                    ListDiscardChoice.Add(CardInHand);
                }
            }
            return ListDiscardChoice.ToArray();
        }

        protected override Card GetChoiceCard(int ChoiceIndex)
        {
            return ArrayDiscardChoice[ChoiceIndex];
        }
    }
}
