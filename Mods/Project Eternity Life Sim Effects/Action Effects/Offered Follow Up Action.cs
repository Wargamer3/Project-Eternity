using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // An action its user can use for free on a creature right after something else, as a push behind a block: its user is asked whether to use it, then its user or the
    // creature chooses among the options of the action, one after the other until one is taken.
    public sealed class OfferedFollowUpAction : EncounterSequence
    {
        public enum Stages { OfferAction, WaitForDecision, WaitForOption, PlayAction }

        private readonly Skirmish Fight;
        private readonly CastableSpell FollowUpAction;
        private readonly PlayerCharacter Target;
        private readonly PlayerCharacter OptionChooser;
        private Stages Stage;
        private EncounterDecision ActiveDecision;
        private List<string> ListOption;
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
            LifeSimSpellCasts SpellCasts = LifeSimCharacterParams.GlobalParams.SpellCasts;
            SpellCasts.BeginNestedCast();
            PlayOfferStages();
            SpellCasts.EndNestedCast();
        }

        private void PlayOfferStages()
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
                OfferOptions();
            }

            if (Stage == Stages.WaitForOption)
            {
                if (!ActiveDecision.Answered)
                {
                    return;
                }

                TakeOptionAnswer();
            }

            ChosenAction.PlayStages();
            IsComplete = ChosenAction.IsComplete;
        }

        // The last option is the one taken when the others are declined.
        private void OfferOptions()
        {
            if (ListOption.Count <= 1)
            {
                StartAction(0);
                return;
            }

            ActiveDecision = Fight.AskCombatDecision(OptionChooser, OptionChooser.Name + " chooses what " + FollowUpAction.CastSpell.Name + " does to " + Target.Name + ".",
                ListOption.GetRange(0, ListOption.Count - 1), ListOption[ListOption.Count - 1]);
            Stage = Stages.WaitForOption;
        }

        private void TakeOptionAnswer()
        {
            if (ActiveDecision.Accepted)
            {
                StartAction(ActiveDecision.AcceptedIndex);
            }
            else
            {
                StartAction(ListOption.Count - 1);
            }
        }

        private void StartAction(int OptionIndex)
        {
            CastableSpell OptionAction = FollowUpAction;
            if (ListOption.Count > 0)
            {
                OptionAction = FollowUpAction.CreateWithChoice(ListOption[OptionIndex]);
            }

            ChosenAction = new EncounterFollowUpAction(Fight, OptionAction, Target);
            Stage = Stages.PlayAction;
        }
    }
}
