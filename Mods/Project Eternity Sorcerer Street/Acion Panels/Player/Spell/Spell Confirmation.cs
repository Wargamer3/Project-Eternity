using System.Collections.Generic;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public abstract class ActionPanelSpellConfirmation : ActionPanelSorcererStreet
    {
        protected readonly Player SpellUser;
        protected readonly SpellCard HandSpell;
        protected readonly TerritoryAbilitySource TerritoryAbility;
        protected readonly Card CastingCard;

        protected SpellActivationContext SpellContext;

        protected ActionPanelSpellConfirmation(string Name, SorcererStreetMap Map, bool IsSubMenu, SpellActivationContext SpellContext)
            : base(Name, Map, IsSubMenu && !SpellContext.SpellUser.IsAIControlled())
        {
            this.SpellContext = SpellContext;
            SpellUser = SpellContext.SpellUser;
            HandSpell = SpellContext.HandSpell;
            TerritoryAbility = SpellContext.TerritoryAbility;
            CastingCard = SpellContext.CastingCard;
        }

        protected void ChooseDiscards()
        {
            int DiscardCost = ActionPanelSpellDiscards.GetDiscardCost(Map, SpellContext);
            List<Card> ListDiscardedCard = new List<Card>(DiscardCost);
            if (DiscardCost == 0)
            {
                CastSpell(ListDiscardedCard);
                return;
            }

            Card[] ArrayDiscardChoice = ActionPanelSpellDiscards.GetDiscardChoices(SpellUser, CastingCard, ListDiscardedCard, null);
            if (ArrayDiscardChoice.Length < DiscardCost)
            {
                ActionPanelSpellChoiceMessage.ShowCastFailure(Map, SpellUser, CastingCard, SpellContext.Source, "Not enough cards to pay the discard cost.");
                return;
            }

            AddToPanelListAndSelect(new ActionPanelSpellConfirmationDiscards(Map, this, SpellUser, CastingCard, SpellContext.Source, DiscardCost, ArrayDiscardChoice, ListDiscardedCard));
        }

        public abstract void CastSpell(IReadOnlyList<Card> ListDiscardedCard);
    }
}
