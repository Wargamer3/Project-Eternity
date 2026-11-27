using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>The spell user picks the enemy territory to invade. The choice of the invading creature comes next.</summary>
    public sealed class ActionPanelTerritoryInvasionTerritoryChoice : ActionPanelSpellChoice
    {
        private readonly SorcererStreetTerritoryInvasionTarget InvasionTarget;
        private readonly ManualSkill Spell;
        private readonly SpellActivationContext SpellContext;
        private readonly List<TerrainSorcererStreet> ListTargetTerritory;

        public ActionPanelTerritoryInvasionTerritoryChoice(SorcererStreetMap Map, SorcererStreetTerritoryInvasionTarget InvasionTarget, ManualSkill Spell, SpellActivationContext SpellContext, List<TerrainSorcererStreet> ListTargetTerritory)
            : base(Map, SpellContext.SpellUser, "Choose a territory", ListTargetTerritory.Count)
        {
            this.InvasionTarget = InvasionTarget;
            this.Spell = Spell;
            this.SpellContext = SpellContext;
            this.ListTargetTerritory = ListTargetTerritory;
        }

        // The AI goes to the territory its forecast chose.
        protected override int GetPreferredChoiceIndex()
        {
            SpellActivationContext AISelectedSpellContext = Map.PendingAISpellContext;
            if (AISelectedSpellContext == null)
            {
                return 0;
            }

            return ListTargetTerritory.IndexOf(AISelectedSpellContext.Terrain);
        }

        protected override string GetChoiceLabel(int ChoiceIndex)
        {
            TerrainSorcererStreet TargetTerritory = ListTargetTerritory[ChoiceIndex];
            return TargetTerritory.DefendingCreature.Name + " [" + TargetTerritory.GridPosition + "]";
        }

        protected override void Choose(int ChoiceIndex)
        {
            SpellActivationContext TerritorySpellContext = new SpellActivationContext(SpellContext);
            TerritorySpellContext.Target = SpellContext.SpellUser;
            TerritorySpellContext.Terrain = ListTargetTerritory[ChoiceIndex];
            List<Card> ListInvadingCreature = InvasionTarget.GetInvadingCreatures(SpellContext.SpellUser);
            Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelTerritoryInvasionCreatureChoice(Map, InvasionTarget, Spell, TerritorySpellContext, ListInvadingCreature));
        }
    }
}
