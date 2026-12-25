using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The user of a spell chooses the creature the action that follows it is used on, or declines. The creatures are those the action can target once its turn comes.
    public sealed class SpellChosenAction : EncounterSequence
    {
        private readonly Skirmish Fight;
        private readonly CastableSpell ChosenAction;
        private readonly bool HarmsTarget;
        private readonly bool AsksUser;
        // How far from the user of the spell the creature can be, in feet. Negative for the range of the action alone.
        private readonly int RangeFeet;
        // Null until the user is asked.
        private SpellTargetChoice Choice;
        // Null until the creature is known.
        private EncounterFollowUpAction ActionUse;

        public SpellChosenAction(Skirmish Fight, CastableSpell ChosenAction, bool HarmsTarget, bool AsksUser, int RangeFeet)
        {
            this.Fight = Fight;
            this.ChosenAction = ChosenAction;
            this.HarmsTarget = HarmsTarget;
            this.AsksUser = AsksUser;
            this.RangeFeet = RangeFeet;
        }

        public override void PlayStages()
        {
            if (Choice == null)
            {
                Choice = new SpellTargetChoice(ChosenAction.SpellUser, "You can use", ChosenAction, GetTargets(), HarmsTarget);
                if (Choice.ListTarget.Count == 0)
                {
                    Choice.Answer(null);
                }
                else if (AsksUser)
                {
                    Choice = Fight.AskTarget(Choice);
                }
                else
                {
                    Choice.Answer(Choice.ListTarget[0]);
                }
            }

            if (!Choice.Answered)
            {
                return;
            }

            if (Choice.ChosenTarget == null)
            {
                IsComplete = true;
                return;
            }

            if (ActionUse == null)
            {
                ActionUse = new EncounterFollowUpAction(Fight, ChosenAction, Choice.ChosenTarget);
            }

            ActionUse.PlayStages();
            IsComplete = ActionUse.IsComplete;
        }

        // Whether the action can target a creature is prepared as a cast of its own, while the spell may still be the one being cast.
        private List<PlayerCharacter> GetTargets()
        {
            List<PlayerCharacter> ListTarget = new List<PlayerCharacter>();
            LifeSimSpellCasts SpellCasts = LifeSimCharacterParams.GlobalParams.SpellCasts;
            SpellCasts.BeginNestedCast();
            if (ChosenAction.CanCast())
            {
                foreach (PlayerCharacter Body in Fight.Bodies)
                {
                    bool IsInRange = RangeFeet < 0 || OverworldEncounter.IsWithinRange(ChosenAction.SpellUser, Body, RangeFeet);
                    if (Body.CurrentHP > 0 && IsInRange && ChosenAction.CanTarget(Fight, Body, 0))
                    {
                        ListTarget.Add(Body);
                    }
                }
            }

            SpellCasts.EndNestedCast();
            return ListTarget;
        }
    }
}
