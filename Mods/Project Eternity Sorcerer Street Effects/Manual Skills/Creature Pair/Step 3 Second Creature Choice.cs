using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ActionPanelCreaturePairSecondCreatureChoice : ActionPanelSpellChoice
    {
        private readonly SorcererStreetCreaturePairTarget CreaturePairTarget;
        private readonly ManualSkill Spell;
        private readonly List<SpellActivationContext> ListCreaturePair;

        public ActionPanelCreaturePairSecondCreatureChoice(SorcererStreetMap Map, SorcererStreetCreaturePairTarget CreaturePairTarget, ManualSkill Spell, Player SpellUser, List<SpellActivationContext> ListCreaturePair)
            : base(Map, SpellUser, "Choose a second territory", ListCreaturePair.Count)
        {
            this.CreaturePairTarget = CreaturePairTarget;
            this.Spell = Spell;
            this.ListCreaturePair = ListCreaturePair;
        }

        protected override int GetPreferredChoiceIndex()
        {
            SpellActivationContext AISelectedSpellContext = Map.PendingAISpellContext;
            if (AISelectedSpellContext == null)
            {
                return 0;
            }

            for (int C = 0; C < ListCreaturePair.Count; C++)
            {
                if (ListCreaturePair[C].SecondaryTerrain == AISelectedSpellContext.SecondaryTerrain)
                {
                    return C;
                }
            }

            return 0;
        }

        protected override string GetChoiceLabel(int ChoiceIndex)
        {
            TerrainSorcererStreet SecondTerritory = ListCreaturePair[ChoiceIndex].SecondaryTerrain;
            return SecondTerritory.DefendingCreature.Name + " [" + SecondTerritory.GridPosition + "]";
        }

        protected override void Choose(int ChoiceIndex)
        {
            Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelCreaturePairConfirm(Map, CreaturePairTarget, Spell, ListCreaturePair[ChoiceIndex]));
        }
    }
}
