using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ActionPanelCreaturePairPlayerChoice : ActionPanelPlayerTargetChoice
    {
        private readonly SorcererStreetCreaturePairTarget CreaturePairTarget;
        private readonly ManualSkill Spell;
        private readonly SpellActivationContext SpellContext;

        public ActionPanelCreaturePairPlayerChoice(SorcererStreetMap Map, SorcererStreetCreaturePairTarget CreaturePairTarget, ManualSkill Spell, SpellActivationContext SpellContext, List<Player> ListTargetPlayer)
            : base(Map, SpellContext.SpellUser, ListTargetPlayer)
        {
            this.CreaturePairTarget = CreaturePairTarget;
            this.Spell = Spell;
            this.SpellContext = SpellContext;
        }

        protected override void ChoosePlayer(Player TargetPlayer)
        {
            List<SpellActivationContext> ListCreaturePair = CreaturePairTarget.GetCreaturePairs(Spell, SpellContext, TargetPlayer);
            Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelCreaturePairFirstCreatureChoice(Map, CreaturePairTarget, Spell, SpellContext.SpellUser, ListCreaturePair, CreaturePairTarget.GetFirstTerritories(ListCreaturePair)));
        }
    }
}
