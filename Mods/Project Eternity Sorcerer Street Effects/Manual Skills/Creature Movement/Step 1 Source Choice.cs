using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>The spell user picks the territory of the creature to move. The destination choice comes next.</summary>
    public sealed class ActionPanelCreatureMovementSourceChoice : ActionPanelSpellChoice
    {
        private readonly SorcererStreetCreatureMovementTarget MovementTarget;
        private readonly ManualSkill Spell;
        private readonly SpellActivationContext SpellContext;
        private readonly List<TerrainSorcererStreet> ListMovableTerritory;

        public ActionPanelCreatureMovementSourceChoice(SorcererStreetMap Map, SorcererStreetCreatureMovementTarget MovementTarget, ManualSkill Spell, SpellActivationContext SpellContext, List<TerrainSorcererStreet> ListMovableTerritory)
            : base(Map, SpellContext.SpellUser, "Choose a territory", ListMovableTerritory.Count)
        {
            this.MovementTarget = MovementTarget;
            this.Spell = Spell;
            this.SpellContext = SpellContext;
            this.ListMovableTerritory = ListMovableTerritory;
        }

        // The AI goes to the territory its forecast chose.
        protected override int GetPreferredChoiceIndex()
        {
            SpellActivationContext AISelectedSpellContext = Map.PendingAISpellContext;
            if (AISelectedSpellContext == null)
            {
                return 0;
            }

            return ListMovableTerritory.IndexOf(AISelectedSpellContext.Terrain);
        }

        protected override string GetChoiceLabel(int ChoiceIndex)
        {
            TerrainSorcererStreet SourceTerritory = ListMovableTerritory[ChoiceIndex];
            return SourceTerritory.DefendingCreature.Name + " [" + SourceTerritory.GridPosition + "]";
        }

        protected override void Choose(int ChoiceIndex)
        {
            TerrainSorcererStreet SourceTerritory = ListMovableTerritory[ChoiceIndex];
            SpellActivationContext SourceSpellContext = new SpellActivationContext(SpellContext);
            SourceSpellContext.Target = SpellContext.SpellUser;
            SourceSpellContext.Terrain = SourceTerritory;
            List<TerrainSorcererStreet> ListDestinationTerritory = MovementTarget.GetDestinationTerritories(Spell, SourceTerritory, SpellContext.SpellUser, SpellContext.SpellType);
            Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelCreatureMovementDestinationChoice(Map, MovementTarget, Spell, SourceSpellContext, ListDestinationTerritory, ListMovableTerritory));
        }
    }
}
