using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ActionPanelCardSpellPlayerChoice : ActionPanelPlayerTargetChoice
    {
        private readonly SorcererStreetCardSpellTarget CardSpellTarget;
        private readonly ManualSkill Spell;
        private readonly SpellActivationContext SpellContext;

        public ActionPanelCardSpellPlayerChoice(SorcererStreetMap Map, SorcererStreetCardSpellTarget CardSpellTarget, ManualSkill Spell, SpellActivationContext SpellContext, List<Player> ListTargetPlayer)
            : base(Map, SpellContext.SpellUser, ListTargetPlayer)
        {
            this.CardSpellTarget = CardSpellTarget;
            this.Spell = Spell;
            this.SpellContext = SpellContext;
        }

        protected override void ChoosePlayer(Player TargetPlayer)
        {
            SpellActivationContext PlayerSpellContext = new SpellActivationContext(SpellContext);
            PlayerSpellContext.Target = TargetPlayer;
            PlayerSpellContext.Location = CardSpellTarget.Location;
            CardSpellTarget.OpenCardChoice(Spell, PlayerSpellContext);
        }
    }
}
