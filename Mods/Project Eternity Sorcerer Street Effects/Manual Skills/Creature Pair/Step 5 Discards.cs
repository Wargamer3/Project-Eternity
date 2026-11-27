using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>The spell user picks the cards discarded to pay for a spell cast on two creatures.</summary>
    public sealed class ActionPanelCreaturePairDiscards : ActionPanelSpellDiscards
    {
        private readonly SorcererStreetCreaturePairTarget CreaturePairTarget;
        private readonly ManualSkill Spell;
        private readonly SpellActivationContext TargetSpellContext;

        public ActionPanelCreaturePairDiscards(SorcererStreetMap Map, SorcererStreetCreaturePairTarget CreaturePairTarget, ManualSkill Spell, SpellActivationContext TargetSpellContext, int DiscardCost, Card[] ArrayDiscardChoice, List<Card> ListDiscardedCard)
            : base(Map, TargetSpellContext.SpellUser, TargetSpellContext.CastingCard, TargetSpellContext.Source, DiscardCost, ArrayDiscardChoice, ListDiscardedCard, null)
        {
            this.CreaturePairTarget = CreaturePairTarget;
            this.Spell = Spell;
            this.TargetSpellContext = TargetSpellContext;
        }

        protected override ActionPanelSpellDiscards NextChoice(int DiscardCost, Card[] ArrayDiscardChoice, List<Card> ListDiscardedCard, Card ExcludedCard)
        {
            return new ActionPanelCreaturePairDiscards(Map, CreaturePairTarget, Spell, TargetSpellContext, DiscardCost, ArrayDiscardChoice, ListDiscardedCard);
        }

        protected override void CastSpell(IReadOnlyList<Card> ListDiscardedCard)
        {
            CreaturePairTarget.CastSpell(Spell, TargetSpellContext, ListDiscardedCard);
        }
    }
}
