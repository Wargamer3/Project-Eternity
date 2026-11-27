using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>The spell user picks which territory of the target player a spell is cast through. The confirmation comes next.</summary>
    public sealed class ActionPanelPlayerCreatureTerritoryChoice : ActionPanelSpellChoice
    {
        private readonly SorcererStreetPlayerCreatureTarget PlayerCreatureTarget;
        private readonly ManualSkill Spell;
        private readonly SpellActivationContext SpellContext;
        private readonly Player TargetPlayer;
        private readonly List<TerrainSorcererStreet> ListTargetTerritory;

        public ActionPanelPlayerCreatureTerritoryChoice(SorcererStreetMap Map, SorcererStreetPlayerCreatureTarget PlayerCreatureTarget, ManualSkill Spell, SpellActivationContext SpellContext, Player TargetPlayer, List<TerrainSorcererStreet> ListTargetTerritory)
            : base(Map, SpellContext.SpellUser, "Choose a territory", ListTargetTerritory.Count)
        {
            this.PlayerCreatureTarget = PlayerCreatureTarget;
            this.Spell = Spell;
            this.SpellContext = SpellContext;
            this.TargetPlayer = TargetPlayer;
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
            SpellActivationContext TargetSpellContext = new SpellActivationContext(SpellContext);
            TargetSpellContext.Target = TargetPlayer;
            TargetSpellContext.Terrain = ListTargetTerritory[ChoiceIndex];
            Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelPlayerCreatureConfirm(Map, PlayerCreatureTarget, Spell, TargetSpellContext));
        }
    }
}
