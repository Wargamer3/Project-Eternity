using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ActionPanelCardSpellDiscards : ActionPanelSpellDiscards
    {
        private readonly SorcererStreetCardSpellTarget CardSpellTarget;
        private readonly ManualSkill Spell;
        private readonly SpellActivationContext TargetSpellContext;

        public ActionPanelCardSpellDiscards(SorcererStreetMap Map, SorcererStreetCardSpellTarget CardSpellTarget, ManualSkill Spell, SpellActivationContext TargetSpellContext, int DiscardCost, Card[] ArrayDiscardChoice, List<Card> ListDiscardedCard, Card ChosenCard)
            : base(Map, TargetSpellContext.SpellUser, TargetSpellContext.CastingCard, TargetSpellContext.Source, DiscardCost, ArrayDiscardChoice, ListDiscardedCard, ChosenCard)
        {
            this.CardSpellTarget = CardSpellTarget;
            this.Spell = Spell;
            this.TargetSpellContext = TargetSpellContext;
        }

        protected override ActionPanelSpellDiscards NextChoice(int DiscardCost, Card[] ArrayDiscardChoice, List<Card> ListDiscardedCard, Card ExcludedCard)
        {
            return new ActionPanelCardSpellDiscards(Map, CardSpellTarget, Spell, TargetSpellContext, DiscardCost, ArrayDiscardChoice, ListDiscardedCard, ExcludedCard);
        }

        protected override void CastSpell(IReadOnlyList<Card> ListDiscardedCard)
        {
            CardSpellTarget.CastSpell(Spell, TargetSpellContext, ListDiscardedCard);
        }
    }
}
