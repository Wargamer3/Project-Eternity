using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Asks the spell user to confirm the replacement creature. Yes goes on to pay and cast. No goes back to the territory choice.</summary>
    public sealed class ActionPanelTerritoryReplacementConfirm : ActionPanelSpellChoice
    {
        private readonly SorcererStreetTerritoryReplacementTarget ReplacementTarget;
        private readonly ManualSkill Spell;
        private readonly SpellActivationContext TargetSpellContext;

        public ActionPanelTerritoryReplacementConfirm(SorcererStreetMap Map, SorcererStreetTerritoryReplacementTarget ReplacementTarget, ManualSkill Spell, SpellActivationContext TargetSpellContext)
            : base(Map, TargetSpellContext.SpellUser, "Cast on " + TargetSpellContext.SelectedCard.Name + "?", 2)
        {
            this.ReplacementTarget = ReplacementTarget;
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
                ReplacementTarget.PayDiscardsAndCastSpell(Spell, TargetSpellContext);
            }
            else
            {
                Player TargetPlayer = TargetSpellContext.Target;
                List<TerrainSorcererStreet> ListTargetTerritory = ReplacementTarget.GetTargetTerritories(Spell, TargetSpellContext, TargetPlayer);
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelTerritoryReplacementTerritoryChoice(Map, ReplacementTarget, Spell, TargetSpellContext, TargetPlayer, ListTargetTerritory));
            }
        }
    }
}
