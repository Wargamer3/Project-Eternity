using ProjectEternity.Core.Skill;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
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

        public override void Draw(CustomSpriteBatch g)
        {
            MenuHelper.DrawConfirmationWindow(g, Map.fntMenuText, "Is this correct?", ActionMenuCursor);
        }
    }
}
