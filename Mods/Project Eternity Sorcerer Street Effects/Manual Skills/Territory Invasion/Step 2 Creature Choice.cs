using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>The spell user picks the creature of their hand that invades the chosen territory. The confirmation comes next.</summary>
    public sealed class ActionPanelTerritoryInvasionCreatureChoice : ActionPanelSpellChoice
    {
        private readonly SorcererStreetTerritoryInvasionTarget InvasionTarget;
        private readonly ManualSkill Spell;
        private readonly SpellActivationContext TerritorySpellContext;
        private readonly List<Card> ListInvadingCreature;

        public ActionPanelTerritoryInvasionCreatureChoice(SorcererStreetMap Map, SorcererStreetTerritoryInvasionTarget InvasionTarget, ManualSkill Spell, SpellActivationContext TerritorySpellContext, List<Card> ListInvadingCreature)
            : base(Map, TerritorySpellContext.SpellUser, "Choose an invading creature", ListInvadingCreature.Count)
        {
            this.InvasionTarget = InvasionTarget;
            this.Spell = Spell;
            this.TerritorySpellContext = TerritorySpellContext;
            this.ListInvadingCreature = ListInvadingCreature;
        }

        // The AI goes to the creature its forecast chose.
        protected override int GetPreferredChoiceIndex()
        {
            SpellActivationContext AISelectedSpellContext = Map.PendingAISpellContext;
            if (AISelectedSpellContext == null)
            {
                return 0;
            }

            return ListInvadingCreature.IndexOf(AISelectedSpellContext.SelectedCard);
        }

        protected override string GetChoiceLabel(int ChoiceIndex)
        {
            return ListInvadingCreature[ChoiceIndex].Name;
        }

        protected override void Choose(int ChoiceIndex)
        {
            SpellActivationContext TargetSpellContext = new SpellActivationContext(TerritorySpellContext);
            TargetSpellContext.SelectedCard = ListInvadingCreature[ChoiceIndex];
            Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelTerritoryInvasionConfirm(Map, InvasionTarget, Spell, TargetSpellContext));
        }
    }
}
