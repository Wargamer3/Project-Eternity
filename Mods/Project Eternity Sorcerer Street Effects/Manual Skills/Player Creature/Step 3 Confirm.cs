using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Asks the spell user to confirm the creature a spell is cast through. Yes goes on to pay and cast. No goes back to the territory choice.</summary>
    public sealed class ActionPanelPlayerCreatureConfirm : ActionPanelSpellChoice
    {
        private readonly SorcererStreetPlayerCreatureTarget PlayerCreatureTarget;
        private readonly ManualSkill Spell;
        private readonly SpellActivationContext TargetSpellContext;

        public ActionPanelPlayerCreatureConfirm(SorcererStreetMap Map, SorcererStreetPlayerCreatureTarget PlayerCreatureTarget, ManualSkill Spell, SpellActivationContext TargetSpellContext)
            : base(Map, TargetSpellContext.SpellUser, "Cast on " + TargetSpellContext.Terrain.DefendingCreature.Name + "?", 2)
        {
            this.PlayerCreatureTarget = PlayerCreatureTarget;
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
                PlayerCreatureTarget.PayDiscardsAndCastSpell(Spell, TargetSpellContext);
            }
            else
            {
                Player TargetPlayer = TargetSpellContext.Target;
                List<TerrainSorcererStreet> ListTargetTerritory = PlayerCreatureTarget.GetTargetTerritories(Spell, TargetSpellContext, TargetPlayer);
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelPlayerCreatureTerritoryChoice(Map, PlayerCreatureTarget, Spell, TargetSpellContext, TargetPlayer, ListTargetTerritory));
            }
        }
    }
}
