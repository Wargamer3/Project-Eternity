using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Asks the spell user to confirm the creature to move. Yes goes on to pay and cast. No goes back to the choice of the creature to move.</summary>
    public sealed class ActionPanelCreatureMovementConfirm : ActionPanelSpellChoice
    {
        private readonly SorcererStreetCreatureMovementTarget MovementTarget;
        private readonly ManualSkill Spell;
        private readonly SpellActivationContext TargetSpellContext;
        private readonly List<TerrainSorcererStreet> ListMovableTerritory;

        public ActionPanelCreatureMovementConfirm(SorcererStreetMap Map, SorcererStreetCreatureMovementTarget MovementTarget, ManualSkill Spell, SpellActivationContext TargetSpellContext, List<TerrainSorcererStreet> ListMovableTerritory)
            : base(Map, TargetSpellContext.SpellUser, "Cast on " + TargetSpellContext.Terrain.DefendingCreature.Name + "?", 2)
        {
            this.MovementTarget = MovementTarget;
            this.Spell = Spell;
            this.TargetSpellContext = TargetSpellContext;
            this.ListMovableTerritory = ListMovableTerritory;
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
                MovementTarget.PayDiscardsAndCastSpell(Spell, TargetSpellContext);
            }
            else
            {
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelCreatureMovementSourceChoice(Map, MovementTarget, Spell, TargetSpellContext, ListMovableTerritory));
            }
        }
    }
}
