using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Asks the spell user to confirm the player a spell is cast on. Yes goes on to pay and cast.</summary>
    public sealed class ActionPanelPlayerTargetConfirm : ActionPanelSpellChoice
    {
        private readonly SorcererStreetPlayerTargetType PlayerTargetType;
        private readonly ManualSkill Spell;
        private readonly SpellActivationContext TargetSpellContext;

        public ActionPanelPlayerTargetConfirm(SorcererStreetMap Map, SorcererStreetPlayerTargetType PlayerTargetType, ManualSkill Spell, SpellActivationContext TargetSpellContext, string Prompt)
            : base(Map, TargetSpellContext.SpellUser, Prompt, 2)
        {
            this.PlayerTargetType = PlayerTargetType;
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
                PlayerTargetType.PayDiscardsAndCastSpell(Spell, TargetSpellContext);
            }
        }
    }
}
