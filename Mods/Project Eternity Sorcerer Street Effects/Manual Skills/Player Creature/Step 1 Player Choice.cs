using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>The spell user picks the player a spell is cast on. The territory choice comes next.</summary>
    public sealed class ActionPanelPlayerCreaturePlayerChoice : ActionPanelSpellChoice
    {
        private readonly SorcererStreetPlayerCreatureTarget PlayerCreatureTarget;
        private readonly ManualSkill Spell;
        private readonly SpellActivationContext SpellContext;
        private readonly List<Player> ListTargetPlayer;

        public ActionPanelPlayerCreaturePlayerChoice(SorcererStreetMap Map, SorcererStreetPlayerCreatureTarget PlayerCreatureTarget, ManualSkill Spell, SpellActivationContext SpellContext, List<Player> ListTargetPlayer)
            : base(Map, SpellContext.SpellUser, "Choose a Cepter", ListTargetPlayer.Count)
        {
            this.PlayerCreatureTarget = PlayerCreatureTarget;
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
            Player TargetPlayer = ListTargetPlayer[ChoiceIndex];
            List<TerrainSorcererStreet> ListTargetTerritory = PlayerCreatureTarget.GetTargetTerritories(Spell, SpellContext, TargetPlayer);
            Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelPlayerCreatureTerritoryChoice(Map, PlayerCreatureTarget, Spell, SpellContext, TargetPlayer, ListTargetTerritory));
        }
    }
}
