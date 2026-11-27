using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>The spell user picks the creature of the target player's hand that takes the territory. The confirmation comes next.</summary>
    public sealed class ActionPanelTerritoryReplacementCreatureChoice : ActionPanelSpellChoice
    {
        private readonly SorcererStreetTerritoryReplacementTarget ReplacementTarget;
        private readonly ManualSkill Spell;
        private readonly SpellActivationContext TerritorySpellContext;
        private readonly List<Card> ListReplacementCreature;

        public ActionPanelTerritoryReplacementCreatureChoice(SorcererStreetMap Map, SorcererStreetTerritoryReplacementTarget ReplacementTarget, ManualSkill Spell, SpellActivationContext TerritorySpellContext, List<Card> ListReplacementCreature)
            : base(Map, TerritorySpellContext.SpellUser, "Choose a replacement creature", ListReplacementCreature.Count)
        {
            this.ReplacementTarget = ReplacementTarget;
            this.Spell = Spell;
            this.TerritorySpellContext = TerritorySpellContext;
            this.ListReplacementCreature = ListReplacementCreature;
        }

        // The AI goes to the creature its forecast chose.
        protected override int GetPreferredChoiceIndex()
        {
            SpellActivationContext AISelectedSpellContext = Map.PendingAISpellContext;
            if (AISelectedSpellContext == null)
            {
                return 0;
            }

            return ListReplacementCreature.IndexOf(AISelectedSpellContext.SelectedCard);
        }

        protected override string GetChoiceLabel(int ChoiceIndex)
        {
            return ListReplacementCreature[ChoiceIndex].Name;
        }

        protected override void Choose(int ChoiceIndex)
        {
            SpellActivationContext TargetSpellContext = new SpellActivationContext(TerritorySpellContext);
            TargetSpellContext.SelectedCard = ListReplacementCreature[ChoiceIndex];
            Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelTerritoryReplacementConfirm(Map, ReplacementTarget, Spell, TargetSpellContext));
        }
    }
}
