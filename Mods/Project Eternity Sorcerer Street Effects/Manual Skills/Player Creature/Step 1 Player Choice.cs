using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ActionPanelPlayerCreaturePlayerChoice : ActionPanelPlayerTargetChoice
    {
        private readonly SorcererStreetPlayerCreatureTarget PlayerCreatureTarget;
        private readonly ManualSkill Spell;
        private readonly SpellActivationContext SpellContext;

        public ActionPanelPlayerCreaturePlayerChoice(SorcererStreetMap Map, SorcererStreetPlayerCreatureTarget PlayerCreatureTarget, ManualSkill Spell, SpellActivationContext SpellContext, List<Player> ListTargetPlayer)
            : base(Map, SpellContext.SpellUser, ListTargetPlayer)
        {
            this.PlayerCreatureTarget = PlayerCreatureTarget;
            this.Spell = Spell;
            this.SpellContext = SpellContext;
        }

        protected override void ChoosePlayer(Player TargetPlayer)
        {
            List<TerrainSorcererStreet> ListTargetTerritory = PlayerCreatureTarget.GetTargetTerritories(Spell, SpellContext, TargetPlayer);
            Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelPlayerCreatureTerritoryChoice(Map, PlayerCreatureTarget, Spell, SpellContext, TargetPlayer, ListTargetTerritory));
        }
    }
}
