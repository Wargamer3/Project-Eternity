using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ActionPanelTerritoryReplacementTerritoryChoice : ActionPanelSpellChoice
    {
        private readonly SorcererStreetTerritoryReplacementTarget ReplacementTarget;
        private readonly ManualSkill Spell;
        private readonly SpellActivationContext SpellContext;
        private readonly Player TargetPlayer;
        private readonly List<TerrainSorcererStreet> ListTargetTerritory;

        public ActionPanelTerritoryReplacementTerritoryChoice(SorcererStreetMap Map, SorcererStreetTerritoryReplacementTarget ReplacementTarget, ManualSkill Spell, SpellActivationContext SpellContext, Player TargetPlayer, List<TerrainSorcererStreet> ListTargetTerritory)
            : base(Map, SpellContext.SpellUser, "Choose a territory", ListTargetTerritory.Count)
        {
            this.ReplacementTarget = ReplacementTarget;
            this.Spell = Spell;
            this.SpellContext = SpellContext;
            this.TargetPlayer = TargetPlayer;
            this.ListTargetTerritory = ListTargetTerritory;
        }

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
            TerritorySpellContext.Target = TargetPlayer;
            TerritorySpellContext.Terrain = ListTargetTerritory[ChoiceIndex];
            List<Card> ListReplacementCreature = ReplacementTarget.GetReplacementCreatures(TargetPlayer);
            Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelTerritoryReplacementCreatureChoice(Map, ReplacementTarget, Spell, TerritorySpellContext, ListReplacementCreature));
        }
    }
}
