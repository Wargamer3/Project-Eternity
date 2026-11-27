using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Asks the spell user to confirm the player, card or card type a spell is cast on. Yes goes on to pay and cast. No goes back to the card choice when the spell has one.</summary>
    public sealed class ActionPanelCardSpellConfirm : ActionPanelSpellChoice
    {
        private readonly SorcererStreetCardSpellTarget CardSpellTarget;
        private readonly ManualSkill Spell;
        private readonly SpellActivationContext TargetSpellContext;

        public ActionPanelCardSpellConfirm(SorcererStreetMap Map, SorcererStreetCardSpellTarget CardSpellTarget, ManualSkill Spell, SpellActivationContext TargetSpellContext, string Prompt)
            : base(Map, TargetSpellContext.SpellUser, Prompt, 2)
        {
            this.CardSpellTarget = CardSpellTarget;
            this.Spell = Spell;
            this.TargetSpellContext = TargetSpellContext;
            HoldsForConfirm = true;
        }

        protected override string GetChoiceLabel(int ChoiceIndex)
        {
            if (ChoiceIndex == 0)
            {
                return "Yes";
            }

            return "No";
        }

        protected override void Choose(int ChoiceIndex)
        {
            if (ChoiceIndex == 0)
            {
                CardSpellTarget.PayDiscardsAndCastSpell(Spell, TargetSpellContext);
            }
            else if (CardSpellTarget.Choice != SorcererStreetCardSpellTarget.CardChoices.None)
            {
                SpellActivationContext PlayerSpellContext = new SpellActivationContext(TargetSpellContext);
                PlayerSpellContext.SelectedCard = null;
                PlayerSpellContext.SelectedCardType = null;
                CardSpellTarget.OpenCardChoice(Spell, PlayerSpellContext);
            }
        }
    }
}
