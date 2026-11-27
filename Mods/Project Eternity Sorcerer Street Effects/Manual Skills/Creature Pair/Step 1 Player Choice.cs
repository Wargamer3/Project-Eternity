using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>The spell user picks the player a two-creature spell is cast on. The choice of the first creature comes next.</summary>
    public sealed class ActionPanelCreaturePairPlayerChoice : ActionPanelSpellChoice
    {
        private readonly SorcererStreetCreaturePairTarget CreaturePairTarget;
        private readonly ManualSkill Spell;
        private readonly SpellActivationContext SpellContext;
        private readonly List<Player> ListTargetPlayer;

        public ActionPanelCreaturePairPlayerChoice(SorcererStreetMap Map, SorcererStreetCreaturePairTarget CreaturePairTarget, ManualSkill Spell, SpellActivationContext SpellContext, List<Player> ListTargetPlayer)
            : base(Map, SpellContext.SpellUser, "Choose a Cepter", ListTargetPlayer.Count)
        {
            this.CreaturePairTarget = CreaturePairTarget;
            this.Spell = Spell;
            this.SpellContext = SpellContext;
            this.ListTargetPlayer = ListTargetPlayer;
        }

        // The AI goes to the player its forecast chose.
        protected override int GetPreferredChoiceIndex()
        {
            SpellActivationContext AISelectedSpellContext = Map.PendingAISpellContext;
            if (AISelectedSpellContext == null)
            {
                return 0;
            }

            return ListTargetPlayer.IndexOf(AISelectedSpellContext.Target);
        }

        protected override string GetChoiceLabel(int ChoiceIndex)
        {
            return ListTargetPlayer[ChoiceIndex].Name;
        }

        protected override void Choose(int ChoiceIndex)
        {
            List<SpellActivationContext> ListCreaturePair = CreaturePairTarget.GetCreaturePairs(Spell, SpellContext, ListTargetPlayer[ChoiceIndex]);
            Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelCreaturePairFirstCreatureChoice(Map, CreaturePairTarget, Spell, SpellContext.SpellUser, ListCreaturePair, CreaturePairTarget.GetFirstTerritories(ListCreaturePair)));
        }
    }
}
