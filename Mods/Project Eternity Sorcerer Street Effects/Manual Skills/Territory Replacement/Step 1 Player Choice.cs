using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ActionPanelTerritoryReplacementPlayerChoice : ActionPanelSpellChoice
    {
        private readonly SorcererStreetTerritoryReplacementTarget ReplacementTarget;
        private readonly ManualSkill Spell;
        private readonly SpellActivationContext SpellContext;
        private readonly List<Player> ListTargetPlayer;

        public ActionPanelTerritoryReplacementPlayerChoice(SorcererStreetMap Map, SorcererStreetTerritoryReplacementTarget ReplacementTarget, ManualSkill Spell, SpellActivationContext SpellContext, List<Player> ListTargetPlayer)
            : base(Map, SpellContext.SpellUser, "Choose a Cepter", ListTargetPlayer.Count)
        {
            this.ReplacementTarget = ReplacementTarget;
            this.Spell = Spell;
            this.SpellContext = SpellContext;
            this.ListTargetPlayer = ListTargetPlayer;
        }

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
            Player TargetPlayer = ListTargetPlayer[ChoiceIndex];
            List<TerrainSorcererStreet> ListTargetTerritory = ReplacementTarget.GetTargetTerritories(Spell, SpellContext, TargetPlayer);
            Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelTerritoryReplacementTerritoryChoice(Map, ReplacementTarget, Spell, SpellContext, TargetPlayer, ListTargetTerritory));
        }
    }
}
