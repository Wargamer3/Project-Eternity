using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>The spell user picks a card type among the target player's cards. The confirmation comes next.</summary>
    public sealed class ActionPanelCardSpellCardTypeChoice : ActionPanelSpellChoice
    {
        private readonly SorcererStreetCardSpellTarget CardSpellTarget;
        private readonly ManualSkill Spell;
        private readonly SpellActivationContext PlayerSpellContext;
        private readonly List<string> ListCardType;

        public ActionPanelCardSpellCardTypeChoice(SorcererStreetMap Map, SorcererStreetCardSpellTarget CardSpellTarget, ManualSkill Spell, SpellActivationContext PlayerSpellContext, List<string> ListCardType)
            : base(Map, PlayerSpellContext.SpellUser, "Choose a card type", ListCardType.Count)
        {
            this.CardSpellTarget = CardSpellTarget;
            this.Spell = Spell;
            this.PlayerSpellContext = PlayerSpellContext;
            this.ListCardType = ListCardType;
        }

        // The AI goes to the card type its forecast chose.
        protected override int GetPreferredChoiceIndex()
        {
            SpellActivationContext AISelectedSpellContext = Map.PendingAISpellContext;
            if (AISelectedSpellContext == null)
            {
                return 0;
            }

            return ListCardType.IndexOf(AISelectedSpellContext.SelectedCardType);
        }

        protected override string GetChoiceLabel(int ChoiceIndex)
        {
            return ListCardType[ChoiceIndex];
        }

        protected override void Choose(int ChoiceIndex)
        {
            string ChosenCardType = ListCardType[ChoiceIndex];
            SpellActivationContext TargetSpellContext = new SpellActivationContext(PlayerSpellContext);
            TargetSpellContext.SelectedCardType = ChosenCardType;
            Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelCardSpellConfirm(Map, CardSpellTarget, Spell, TargetSpellContext, "Cast on " + ChosenCardType + "?"));
        }
    }
}
