using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>The spell user picks the cards discarded to pay for a spell cast on a player.</summary>
    public sealed class ActionPanelPlayerTargetDiscards : ActionPanelSpellDiscards
    {
        private readonly SorcererStreetPlayerTargetType PlayerTargetType;
        private readonly ManualSkill Spell;
        private readonly SpellActivationContext TargetSpellContext;

        public ActionPanelPlayerTargetDiscards(SorcererStreetMap Map, SorcererStreetPlayerTargetType PlayerTargetType, ManualSkill Spell, SpellActivationContext TargetSpellContext, int DiscardCost, Card[] ArrayDiscardChoice, List<Card> ListDiscardedCard)
            : base(Map, TargetSpellContext.SpellUser, TargetSpellContext.CastingCard, TargetSpellContext.Source, DiscardCost, ArrayDiscardChoice, ListDiscardedCard, null)
        {
            this.PlayerTargetType = PlayerTargetType;
            this.Spell = Spell;
            this.TargetSpellContext = TargetSpellContext;
        }

        protected override ActionPanelSpellDiscards NextChoice(int DiscardCost, Card[] ArrayDiscardChoice, List<Card> ListDiscardedCard, Card ExcludedCard)
        {
            return new ActionPanelPlayerTargetDiscards(Map, PlayerTargetType, Spell, TargetSpellContext, DiscardCost, ArrayDiscardChoice, ListDiscardedCard);
        }

        protected override void CastSpell(IReadOnlyList<Card> ListDiscardedCard)
        {
            PlayerTargetType.CastSpell(Spell, TargetSpellContext, ListDiscardedCard);
        }
    }
}
