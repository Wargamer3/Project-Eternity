using System.Collections.Generic;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// A spell with Synthesis chooses its discarded card before its target, which can change with it.
    /// </summary>
    public sealed class ActionPanelSynthesisDiscard : ActionPanelSpellCardChoice
    {
        private readonly SpellActivationContext SpellContext;
        private readonly List<Card> ListDiscardChoice;

        public ActionPanelSynthesisDiscard(SorcererStreetMap Map, SpellActivationContext SpellContext, List<Card> ListDiscardChoice)
            : base(Map, SpellContext.SpellUser, SpellContext.SpellUser, "Choose a card to discard", ListDiscardChoice.Count)
        {
            this.SpellContext = SpellContext;
            this.ListDiscardChoice = ListDiscardChoice;
            foreach (Card DiscardChoice in ListDiscardChoice)
            {
                if (SpellContext.HandSpell.IsSynthesizedBy(Map, SpellContext, DiscardChoice))
                {
                    ListSynthesisCard.Add(DiscardChoice);
                }
            }
        }

        protected override int GetPreferredChoiceIndex()
        {
            return ListDiscardChoice.IndexOf(Map.PendingAISpellContext.ListDiscardedCard[0]);
        }

        protected override Card GetChoiceCard(int ChoiceIndex)
        {
            return ListDiscardChoice[ChoiceIndex];
        }

        protected override void Choose(int ChoiceIndex)
        {
            SpellContext.ListDiscardedCard = new List<Card>() { ListDiscardChoice[ChoiceIndex] };
            ManualSkill Spell = SpellContext.HandSpell.GetSpellForDiscard(Map, SpellContext);
            Map.SorcererStreetParams.GlobalSpellContext = SpellContext;
            if (!Spell.Target.CanActivateOnTarget(Spell))
            {
                ActionPanelSpellChoiceMessage.ShowCastFailure(Map, SpellContext.SpellUser, SpellContext.CastingCard, SpellContext.Source, "No eligible targets for this spell.");
                return;
            }

            Map.SorcererStreetParams.GlobalSpellContext = SpellContext;
            Spell.ActiveSkillFromMenu();
        }
    }
}
