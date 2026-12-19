using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ActionPanelCreaturePairConfirm : ActionPanelSpellChoice
    {
        private readonly SorcererStreetCreaturePairTarget CreaturePairTarget;
        private readonly ManualSkill Spell;
        private readonly SpellActivationContext TargetSpellContext;

        public ActionPanelCreaturePairConfirm(SorcererStreetMap Map, SorcererStreetCreaturePairTarget CreaturePairTarget, ManualSkill Spell, SpellActivationContext TargetSpellContext)
            : base(Map, TargetSpellContext.SpellUser, "Cast on " + TargetSpellContext.Terrain.DefendingCreature.Name + "?", 2)
        {
            this.CreaturePairTarget = CreaturePairTarget;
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
                CreaturePairTarget.PayDiscardsAndCastSpell(Spell, TargetSpellContext);
            }
            else
            {
                List<SpellActivationContext> ListCreaturePair = CreaturePairTarget.GetCreaturePairs(Spell, TargetSpellContext, TargetSpellContext.Target);
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelCreaturePairFirstCreatureChoice(Map, CreaturePairTarget, Spell, TargetSpellContext.SpellUser, ListCreaturePair, CreaturePairTarget.GetFirstTerritories(ListCreaturePair)));
            }
        }
    }
}
