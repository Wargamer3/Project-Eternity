using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // An action its user can use for free on a creature right after something else, as a push behind a block: its user is asked whether to use it, then its user or the
    // creature chooses among the options of the action, one after the other until one is taken.
    public sealed class OfferedFollowUpAction : EncounterSequence
    {
        public enum Stages { OfferAction, WaitForDecision, OfferOption, WaitForOption, PlayAction }

        private readonly Skirmish Fight;
        private readonly CastableSpell FollowUpAction;
        private readonly PlayerCharacter Target;
        private readonly PlayerCharacter OptionChooser;
        private Stages Stage;
        private EncounterDecision ActiveDecision;
        private List<string> ListOption;
        private int OfferedOptionIndex;
        private EncounterFollowUpAction ChosenAction;

        public OfferedFollowUpAction(Skirmish Fight, CastableSpell FollowUpAction, PlayerCharacter Target, bool TargetChooses)
        {
            this.Fight = Fight;
            this.FollowUpAction = FollowUpAction;
            this.Target = Target;
            OptionChooser = FollowUpAction.SpellUser;
            if (TargetChooses)
            {
                OptionChooser = Target;
            }

            Stage = Stages.OfferAction;
        }

        public override void PlayStages()
        {
            if (Stage == Stages.OfferAction)
            {
                PlayerCharacter ActionUser = FollowUpAction.SpellUser;
                if (ActionUser.CurrentHP <= 0 || Target.CurrentHP <= 0 || !FollowUpAction.CanCast() || !FollowUpAction.CanTarget(Fight, Target, 0))
                {
                    IsComplete = true;
                    return;
                }

                ActiveDecision = Fight.AskCombatDecision(ActionUser, ActionUser.Name + " can use " + FollowUpAction.CastSpell.Name + " on " + Target.Name + ".",
                    "Use " + FollowUpAction.CastSpell.Name, "Decline");
                Stage = Stages.WaitForDecision;
            }

            if (Stage == Stages.WaitForDecision)
            {
                if (!ActiveDecision.Answered)
                {
                    return;
                }

                if (!ActiveDecision.Accepted)
                {
                    IsComplete = true;
                    return;
                }

                ListOption = FollowUpAction.GetReactionCastChoices();
                Stage = Stages.OfferOption;
            }

            while (Stage == Stages.OfferOption || Stage == Stages.WaitForOption)
            {
                if (Stage == Stages.OfferOption)
                {
                    OfferOption();
                }
                else if (!ActiveDecision.Answered)
                {
                    return;
                }
                else
                {
                    TakeOptionAnswer();
                }
            }

            ChosenAction.PlayStages();
            IsComplete = ChosenAction.IsComplete;
        }

        // The last option left needs no question.
        private void OfferOption()
        {
            int OptionsLeft = ListOption.Count - OfferedOptionIndex;
            if (OptionsLeft <= 1)
            {
                StartAction();
                return;
            }

            string DeclineLabel = "Other";
            if (OptionsLeft == 2)
            {
                DeclineLabel = ListOption[OfferedOptionIndex + 1];
            }

            ActiveDecision = Fight.AskCombatDecision(OptionChooser, OptionChooser.Name + " chooses what " + FollowUpAction.CastSpell.Name + " does to " + Target.Name + ".",
                ListOption[OfferedOptionIndex], DeclineLabel);
            Stage = Stages.WaitForOption;
        }

        private void TakeOptionAnswer()
        {
            if (ActiveDecision.Accepted)
            {
                StartAction();
                return;
            }

            OfferedOptionIndex++;
            Stage = Stages.OfferOption;
        }

        private void StartAction()
        {
            CastableSpell OptionAction = FollowUpAction;
            if (ListOption.Count > 0)
            {
                OptionAction = FollowUpAction.CreateWithChoice(ListOption[OfferedOptionIndex]);
            }

            ChosenAction = new EncounterFollowUpAction(Fight, OptionAction, Target);
            Stage = Stages.PlayAction;
        }
    }
}
