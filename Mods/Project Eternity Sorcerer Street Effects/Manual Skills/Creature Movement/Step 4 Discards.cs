using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>The spell user picks the cards discarded to pay for a spell that moves a creature.</summary>
    public sealed class ActionPanelCreatureMovementDiscards : ActionPanelSpellDiscards
    {
        private readonly SorcererStreetCreatureMovementTarget MovementTarget;
        private readonly ManualSkill Spell;
        private readonly SpellActivationContext TargetSpellContext;

        public ActionPanelCreatureMovementDiscards(SorcererStreetMap Map, SorcererStreetCreatureMovementTarget MovementTarget, ManualSkill Spell, SpellActivationContext TargetSpellContext, int DiscardCost, Card[] ArrayDiscardChoice, List<Card> ListDiscardedCard)
            : base(Map, TargetSpellContext.SpellUser, TargetSpellContext.CastingCard, TargetSpellContext.Source, DiscardCost, ArrayDiscardChoice, ListDiscardedCard, null)
        {
            this.MovementTarget = MovementTarget;
            this.Spell = Spell;
            this.TargetSpellContext = TargetSpellContext;
        }

        protected override ActionPanelSpellDiscards NextChoice(int DiscardCost, Card[] ArrayDiscardChoice, List<Card> ListDiscardedCard, Card ExcludedCard)
        {
            return new ActionPanelCreatureMovementDiscards(Map, MovementTarget, Spell, TargetSpellContext, DiscardCost, ArrayDiscardChoice, ListDiscardedCard);
        }

        protected override void CastSpell(IReadOnlyList<Card> ListDiscardedCard)
        {
            MovementTarget.CastSpell(Spell, TargetSpellContext, ListDiscardedCard);
        }
    }
}
