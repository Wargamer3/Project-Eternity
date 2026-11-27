using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Asks the spell user to confirm the creature sent to invade. Yes goes on to pay and cast. No goes back to the territory choice.</summary>
    public sealed class ActionPanelTerritoryInvasionConfirm : ActionPanelSpellChoice
    {
        private readonly SorcererStreetTerritoryInvasionTarget InvasionTarget;
        private readonly ManualSkill Spell;
        private readonly SpellActivationContext TargetSpellContext;

        public ActionPanelTerritoryInvasionConfirm(SorcererStreetMap Map, SorcererStreetTerritoryInvasionTarget InvasionTarget, ManualSkill Spell, SpellActivationContext TargetSpellContext)
            : base(Map, TargetSpellContext.SpellUser, "Cast on " + TargetSpellContext.SelectedCard.Name + "?", 2)
        {
            this.InvasionTarget = InvasionTarget;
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
                InvasionTarget.PayDiscardsAndCastSpell(Spell, TargetSpellContext);
            }
            else
            {
                List<TerrainSorcererStreet> ListTargetTerritory = InvasionTarget.GetTargetTerritories(Spell, TargetSpellContext);
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelTerritoryInvasionTerritoryChoice(Map, InvasionTarget, Spell, TargetSpellContext, ListTargetTerritory));
            }
        }
    }
}
