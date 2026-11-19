using System.Collections.Generic;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public abstract class ActionPanelSpellConfirmation : ActionPanelSorcererStreet
    {
        protected readonly Player SpellUser;
        protected readonly SpellCard HandSpell;
        protected readonly TerritoryAbilityCast TerritoryAbility;
        protected readonly Card CastingCard;

        protected SpellActivationContext SpellContext;

        protected ActionPanelSpellConfirmation(string Name, SorcererStreetMap Map, bool IsSubMenu, SpellActivationContext SpellContext)
            : base(Name, Map, IsSubMenu)
        {
            this.SpellContext = SpellContext;
            SpellUser = SpellContext.SpellUser;
            HandSpell = SpellContext.HandSpell;
            TerritoryAbility = SpellContext.TerritoryAbility;
            CastingCard = SpellContext.CastingCard;
        }

        protected void ChooseDiscards()
        {
            int DiscardCost = ActionPanelSpellDiscards.GetDiscardCost(Map, HandSpell);
            List<Card> ListDiscardedCard = new List<Card>(DiscardCost);
            if (DiscardCost == 0)
            {
                CastSpell(ListDiscardedCard);
                return;
            }

            Card[] ArrayDiscardChoice = ActionPanelSpellDiscards.GetDiscardChoices(SpellUser, CastingCard, ListDiscardedCard, null);
            if (ArrayDiscardChoice.Length < DiscardCost)
            {
                ActionPanelSpellChoiceMessage.ShowCastFailure(Map, SpellUser, CastingCard, TerritoryAbility, "Not enough cards to pay the discard cost.");
                return;
            }

            AddToPanelListAndSelect(new ConfirmationDiscards(this, DiscardCost, ArrayDiscardChoice, ListDiscardedCard));
        }

        protected abstract void CastSpell(IReadOnlyList<Card> ListDiscardedCard);

        private sealed class ConfirmationDiscards : ActionPanelSpellDiscards
        {
            private readonly ActionPanelSpellConfirmation Confirmation;

            public ConfirmationDiscards(ActionPanelSpellConfirmation Confirmation, int DiscardCost, Card[] ArrayDiscardChoice, List<Card> ListDiscardedCard)
                : base(Confirmation.Map, Confirmation.SpellUser, Confirmation.CastingCard, DiscardCost, ArrayDiscardChoice, ListDiscardedCard, null)
            {
                this.Confirmation = Confirmation;
            }

            protected override ActionPanelSpellDiscards NextChoice(int DiscardCost, Card[] ArrayDiscardChoice, List<Card> ListDiscardedCard, Card ExcludedCard)
            {
                return new ConfirmationDiscards(Confirmation, DiscardCost, ArrayDiscardChoice, ListDiscardedCard);
            }

            protected override void CastSpell(IReadOnlyList<Card> ListDiscardedCard)
            {
                Confirmation.CastSpell(ListDiscardedCard);
            }
        }
    }
}
