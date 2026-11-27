using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>The spell user picks the territory the creature moves to. The confirmation comes next.</summary>
    public sealed class ActionPanelCreatureMovementDestinationChoice : ActionPanelSpellChoice
    {
        private readonly SorcererStreetCreatureMovementTarget MovementTarget;
        private readonly ManualSkill Spell;
        private readonly SpellActivationContext SourceSpellContext;
        private readonly List<TerrainSorcererStreet> ListDestinationTerritory;
        private readonly List<TerrainSorcererStreet> ListMovableTerritory;

        public ActionPanelCreatureMovementDestinationChoice(SorcererStreetMap Map, SorcererStreetCreatureMovementTarget MovementTarget, ManualSkill Spell,
            SpellActivationContext SourceSpellContext, List<TerrainSorcererStreet> ListDestinationTerritory, List<TerrainSorcererStreet> ListMovableTerritory)
            : base(Map, SourceSpellContext.SpellUser, "Choose a second territory", ListDestinationTerritory.Count)
        {
            this.MovementTarget = MovementTarget;
            this.Spell = Spell;
            this.SourceSpellContext = SourceSpellContext;
            this.ListDestinationTerritory = ListDestinationTerritory;
            this.ListMovableTerritory = ListMovableTerritory;
        }

        // The AI goes to the destination its forecast chose.
        protected override int GetPreferredChoiceIndex()
        {
            SpellActivationContext AISelectedSpellContext = Map.PendingAISpellContext;
            if (AISelectedSpellContext == null)
            {
                return 0;
            }

            return ListDestinationTerritory.IndexOf(AISelectedSpellContext.SecondaryTerrain);
        }

        protected override string GetChoiceLabel(int ChoiceIndex)
        {
            TerrainSorcererStreet DestinationTerritory = ListDestinationTerritory[ChoiceIndex];
            if (DestinationTerritory.DefendingCreature == null)
            {
                return "Vacant land [" + DestinationTerritory.GridPosition + "]";
            }

            return DestinationTerritory.DefendingCreature.Name + " [" + DestinationTerritory.GridPosition + "]";
        }

        protected override void Choose(int ChoiceIndex)
        {
            SpellActivationContext TargetSpellContext = new SpellActivationContext(SourceSpellContext);
            TargetSpellContext.SecondaryTerrain = ListDestinationTerritory[ChoiceIndex];
            Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelCreatureMovementConfirm(Map, MovementTarget, Spell, TargetSpellContext, ListMovableTerritory));
        }
    }
}
