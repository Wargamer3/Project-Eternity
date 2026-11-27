using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>The spell user picks which player a spell is cast on.</summary>
    public sealed class ActionPanelSelectPlayerSpell : ActionPanelSpellChoice
    {
        private readonly SorcererStreetPlayerTargetType PlayerTargetType;
        private readonly ManualSkill Spell;
        private readonly SpellActivationContext SpellContext;
        private readonly List<Player> ListTargetPlayer;

        public ActionPanelSelectPlayerSpell(SorcererStreetMap Map, SorcererStreetPlayerTargetType PlayerTargetType, ManualSkill Spell, SpellActivationContext SpellContext, List<Player> ListTargetPlayer)
            : base(Map, SpellContext.SpellUser, "Choose a Cepter", ListTargetPlayer.Count)
        {
            this.PlayerTargetType = PlayerTargetType;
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
            SpellActivationContext TargetSpellContext = new SpellActivationContext(SpellContext);
            TargetSpellContext.Target = TargetPlayer;
            Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelPlayerTargetConfirm(Map, PlayerTargetType, Spell, TargetSpellContext, "Cast on " + TargetPlayer.Name + "?"));
        }
    }
}
