using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>The spell user picks the first creature of a two-creature spell. The choice of the second creature comes next.</summary>
    public sealed class ActionPanelCreaturePairFirstCreatureChoice : ActionPanelSpellChoice
    {
        private readonly SorcererStreetCreaturePairTarget CreaturePairTarget;
        private readonly ManualSkill Spell;
        private readonly Player SpellUser;
        private readonly List<SpellActivationContext> ListCreaturePair;
        private readonly List<TerrainSorcererStreet> ListFirstTerritory;

        public ActionPanelCreaturePairFirstCreatureChoice(SorcererStreetMap Map, SorcererStreetCreaturePairTarget CreaturePairTarget, ManualSkill Spell, Player SpellUser, List<SpellActivationContext> ListCreaturePair, List<TerrainSorcererStreet> ListFirstTerritory)
            : base(Map, SpellUser, "Choose a territory", ListFirstTerritory.Count)
        {
            this.CreaturePairTarget = CreaturePairTarget;
            this.Spell = Spell;
            this.SpellUser = SpellUser;
            this.ListCreaturePair = ListCreaturePair;
            this.ListFirstTerritory = ListFirstTerritory;
        }

        // The AI goes to the first creature its forecast chose.
        protected override int GetPreferredChoiceIndex()
        {
            SpellActivationContext AISelectedSpellContext = Map.PendingAISpellContext;
            if (AISelectedSpellContext == null)
            {
                return 0;
            }

            return ListFirstTerritory.IndexOf(AISelectedSpellContext.Terrain);
        }

        protected override string GetChoiceLabel(int ChoiceIndex)
        {
            TerrainSorcererStreet FirstTerritory = ListFirstTerritory[ChoiceIndex];
            return FirstTerritory.DefendingCreature.Name + " [" + FirstTerritory.GridPosition + "]";
        }

        protected override void Choose(int ChoiceIndex)
        {
            TerrainSorcererStreet FirstTerritory = ListFirstTerritory[ChoiceIndex];
            List<SpellActivationContext> ListCreaturePairWithFirstTerritory = new List<SpellActivationContext>();
            foreach (SpellActivationContext CreaturePair in ListCreaturePair)
            {
                if (CreaturePair.Terrain == FirstTerritory)
                {
                    ListCreaturePairWithFirstTerritory.Add(CreaturePair);
                }
            }

            Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelCreaturePairSecondCreatureChoice(Map, CreaturePairTarget, Spell, SpellUser, ListCreaturePairWithFirstTerritory));
        }
    }
}
