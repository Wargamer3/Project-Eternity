using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ActionPanelTerritoryReplacementPlayerChoice : ActionPanelPlayerTargetChoice
    {
        private readonly SorcererStreetTerritoryReplacementTarget ReplacementTarget;
        private readonly ManualSkill Spell;
        private readonly SpellActivationContext SpellContext;

        public ActionPanelTerritoryReplacementPlayerChoice(SorcererStreetMap Map, SorcererStreetTerritoryReplacementTarget ReplacementTarget, ManualSkill Spell, SpellActivationContext SpellContext, List<Player> ListTargetPlayer)
            : base(Map, SpellContext.SpellUser, ListTargetPlayer)
        {
            this.ReplacementTarget = ReplacementTarget;
            this.Spell = Spell;
            this.SpellContext = SpellContext;
        }

        protected override void ChoosePlayer(Player TargetPlayer)
        {
            List<TerrainSorcererStreet> ListTargetTerritory = ReplacementTarget.GetTargetTerritories(Spell, SpellContext, TargetPlayer);
            Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelTerritoryReplacementTerritoryChoice(Map, ReplacementTarget, Spell, SpellContext, TargetPlayer, ListTargetTerritory));
        }
    }
}
