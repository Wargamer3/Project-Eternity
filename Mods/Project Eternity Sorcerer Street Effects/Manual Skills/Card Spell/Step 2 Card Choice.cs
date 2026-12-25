using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ActionPanelCardSpellCardChoice : ActionPanelSpellCardChoice
    {
        private readonly SorcererStreetCardSpellTarget CardSpellTarget;
        private readonly ManualSkill Spell;
        private readonly SpellActivationContext PlayerSpellContext;
        private readonly List<Card> ListEligibleCard;

        public ActionPanelCardSpellCardChoice(SorcererStreetMap Map, SorcererStreetCardSpellTarget CardSpellTarget, ManualSkill Spell, SpellActivationContext PlayerSpellContext, List<Card> ListEligibleCard, string Prompt)
            : base(Map, PlayerSpellContext.SpellUser, GetHandOwner(PlayerSpellContext), Prompt, ListEligibleCard.Count)
        {
            this.CardSpellTarget = CardSpellTarget;
            this.Spell = Spell;
            this.PlayerSpellContext = PlayerSpellContext;
            this.ListEligibleCard = ListEligibleCard;
        }

        private static Player GetHandOwner(SpellActivationContext PlayerSpellContext)
        {
            if (PlayerSpellContext.Location == SpellActivationContext.CardLocations.Hand)
            {
                return PlayerSpellContext.Target;
            }

            return null;
        }

        protected override int GetPreferredChoiceIndex()
        {
            SpellActivationContext AISelectedSpellContext = Map.PendingAISpellContext;
            if (AISelectedSpellContext == null)
            {
                return 0;
            }

            return ListEligibleCard.IndexOf(AISelectedSpellContext.SelectedCard);
        }

        protected override Card GetChoiceCard(int ChoiceIndex)
        {
            return ListEligibleCard[ChoiceIndex];
        }

        protected override void Choose(int ChoiceIndex)
        {
            Card ChosenCard = ListEligibleCard[ChoiceIndex];
            SpellActivationContext TargetSpellContext = new SpellActivationContext(PlayerSpellContext);
            TargetSpellContext.SelectedCard = ChosenCard;
            Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelCardSpellConfirm(Map, CardSpellTarget, Spell, TargetSpellContext, "Cast on " + GetChoiceLabel(ChoiceIndex) + "?"));
        }
    }
}
