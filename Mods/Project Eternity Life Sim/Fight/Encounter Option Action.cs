using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // An action that goes on from the result of another one (EncounterFollowUpAction). Its user chooses among its options first, when it has several.
    public sealed class EncounterOptionAction : EncounterSequence
    {
        private readonly Skirmish Fight;
        private readonly CastableSpell FollowUpAction;
        private readonly PlayerCharacter Creature;
        private List<string> ListOption;
        private EncounterDecision OptionDecision;
        private EncounterFollowUpAction ChosenAction;

        public EncounterOptionAction(Skirmish Fight, CastableSpell FollowUpAction, PlayerCharacter Creature)
        {
            this.Fight = Fight;
            this.FollowUpAction = FollowUpAction;
            this.Creature = Creature;
        }

        public override void PlayStages()
        {
            if (ListOption == null)
            {
                AskOption();
            }

            if (OptionDecision != null && !OptionDecision.Answered)
            {
                return;
            }

            if (ChosenAction == null)
            {
                ChosenAction = new EncounterFollowUpAction(Fight, CreateChosenAction(), Creature);
            }

            ChosenAction.PlayStages();
            IsComplete = ChosenAction.IsComplete;
        }

        // The last option is the one taken when the others are declined.
        private void AskOption()
        {
            ListOption = FollowUpAction.GetReactionCastChoices();
            if (ListOption.Count > 1 && Creature.CurrentHP > 0)
            {
                PlayerCharacter ActionUser = FollowUpAction.SpellUser;
                OptionDecision = Fight.AskCombatDecision(ActionUser, ActionUser.Name + " chooses what " + FollowUpAction.CastSpell.Name + " does to " + Creature.Name + ".",
                    ListOption.GetRange(0, ListOption.Count - 1), ListOption[ListOption.Count - 1]);
            }
        }

        private CastableSpell CreateChosenAction()
        {
            if (ListOption.Count == 0)
            {
                return FollowUpAction;
            }

            int OptionIndex = 0;
            if (OptionDecision != null)
            {
                OptionIndex = ListOption.Count - 1;
                if (OptionDecision.Accepted)
                {
                    OptionIndex = OptionDecision.AcceptedIndex;
                }
            }

            CastableSpell OptionAction = FollowUpAction.CreateWithChoice(ListOption[OptionIndex]);
            OptionAction.FollowedSpell = FollowUpAction.FollowedSpell;
            return OptionAction;
        }
    }
}
