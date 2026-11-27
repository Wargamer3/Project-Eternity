using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>The spell user picks the cards discarded to pay for an invasion spell. The creature sent to invade is not offered.</summary>
    public sealed class ActionPanelTerritoryInvasionDiscards : ActionPanelSpellDiscards
    {
        private readonly SorcererStreetTerritoryInvasionTarget InvasionTarget;
        private readonly ManualSkill Spell;
        private readonly SpellActivationContext TargetSpellContext;

        public ActionPanelTerritoryInvasionDiscards(SorcererStreetMap Map, SorcererStreetTerritoryInvasionTarget InvasionTarget, ManualSkill Spell, SpellActivationContext TargetSpellContext, int DiscardCost, Card[] ArrayDiscardChoice, List<Card> ListDiscardedCard)
            : base(Map, TargetSpellContext.SpellUser, TargetSpellContext.CastingCard, TargetSpellContext.Source, DiscardCost, ArrayDiscardChoice, ListDiscardedCard, TargetSpellContext.SelectedCard)
        {
            this.InvasionTarget = InvasionTarget;
            this.Spell = Spell;
            this.TargetSpellContext = TargetSpellContext;
        }

        protected override ActionPanelSpellDiscards NextChoice(int DiscardCost, Card[] ArrayDiscardChoice, List<Card> ListDiscardedCard, Card ExcludedCard)
        {
            return new ActionPanelTerritoryInvasionDiscards(Map, InvasionTarget, Spell, TargetSpellContext, DiscardCost, ArrayDiscardChoice, ListDiscardedCard);
        }

        protected override void CastSpell(IReadOnlyList<Card> ListDiscardedCard)
        {
            InvasionTarget.CastSpell(Spell, TargetSpellContext, ListDiscardedCard);
        }
    }
}
