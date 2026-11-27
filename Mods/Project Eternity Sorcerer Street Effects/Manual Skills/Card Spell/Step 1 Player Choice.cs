using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>The spell user picks the player whose cards a spell is cast on. The card choice comes next.</summary>
    public sealed class ActionPanelCardSpellPlayerChoice : ActionPanelSpellChoice
    {
        private readonly SorcererStreetCardSpellTarget CardSpellTarget;
        private readonly ManualSkill Spell;
        private readonly SpellActivationContext SpellContext;
        private readonly List<Player> ListTargetPlayer;

        public ActionPanelCardSpellPlayerChoice(SorcererStreetMap Map, SorcererStreetCardSpellTarget CardSpellTarget, ManualSkill Spell, SpellActivationContext SpellContext, List<Player> ListTargetPlayer)
            : base(Map, SpellContext.SpellUser, "Choose a Cepter", ListTargetPlayer.Count)
        {
            this.CardSpellTarget = CardSpellTarget;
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
            SpellActivationContext PlayerSpellContext = new SpellActivationContext(SpellContext);
            PlayerSpellContext.Target = ListTargetPlayer[ChoiceIndex];
            PlayerSpellContext.Location = CardSpellTarget.Location;
            CardSpellTarget.OpenCardChoice(Spell, PlayerSpellContext);
        }
    }
}
