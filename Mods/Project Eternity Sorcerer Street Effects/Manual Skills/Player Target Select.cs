using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ActionPanelSelectPlayerSpell : ActionPanelPlayerTargetChoice
    {
        private readonly SorcererStreetPlayerTargetType PlayerTargetType;
        private readonly ManualSkill Spell;
        private readonly SpellActivationContext SpellContext;

        public ActionPanelSelectPlayerSpell(SorcererStreetMap Map, SorcererStreetPlayerTargetType PlayerTargetType, ManualSkill Spell, SpellActivationContext SpellContext, List<Player> ListTargetPlayer)
            : base(Map, SpellContext.SpellUser, ListTargetPlayer)
        {
            this.PlayerTargetType = PlayerTargetType;
            this.Spell = Spell;
            this.SpellContext = SpellContext;
        }

        protected override void ChoosePlayer(Player TargetPlayer)
        {
            SpellActivationContext TargetSpellContext = new SpellActivationContext(SpellContext);
            TargetSpellContext.Target = TargetPlayer;
            Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelPlayerTargetConfirm(Map, PlayerTargetType, Spell, TargetSpellContext, "Cast on " + TargetPlayer.Name + "?"));
        }
    }
}
