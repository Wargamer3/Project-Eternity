using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The start of an action whose cost is paid, before anything of it is rolled: the flat check the conditions of its user ask, then what answers it without a reaction, first
    /// the spells that last on its user, its feats and its traits (Uses An Action), then those of the foes it is taken against (Targeted By Hostile Action), as a sanctuary that
    /// asks a save of whoever attacks its creature. They act one after the other, each once the save before it is over, until one makes the creature waste its action.
    /// </summary>
    public sealed class EncounterActionStart : EncounterSequence
    {
        private readonly Skirmish Fight;
        private readonly CreatureAction StartedAction;
        private readonly ReactionTrigger Trigger;
        private readonly List<CharacterReaction> ListAnswer;
        private bool HasStarted;
        private int NextAnswerIndex;
        private EncounterSequence ActiveAnswer;

        public EncounterActionStart(Skirmish Fight, CreatureAction StartedAction)
        {
            this.Fight = Fight;
            this.StartedAction = StartedAction;
            Trigger = new ReactionTrigger(StartedAction);
            ListAnswer = new List<CharacterReaction>();
        }

        public override void PlayStages()
        {
            if (!HasStarted)
            {
                HasStarted = true;
                StartedAction.Begin(Fight);
                if (FightRoll.FailsActionFlatCheck(Fight, StartedAction))
                {
                    StartedAction.IsWasted = true;
                    IsComplete = true;
                    return;
                }

                ListAnswer.AddRange(StartedAction.ActingCreature.GetReactions());
                foreach (PlayerCharacter AnsweringFoe in StartedAction.ListFoe)
                {
                    if (AnsweringFoe.CurrentHP > 0)
                    {
                        ListAnswer.AddRange(AnsweringFoe.GetReactions());
                    }
                }
            }

            while (!IsComplete)
            {
                if (ActiveAnswer != null && !ActiveAnswer.IsComplete)
                {
                    return;
                }

                ActiveAnswer = null;
                if (StartedAction.ActingCreature.CurrentHP <= 0)
                {
                    StartedAction.IsWasted = true;
                }

                if (StartedAction.IsWasted)
                {
                    Fight.Report(new CombatLogLine().AddCombatant(StartedAction.ActingCreature).AddText(" wastes its action, ").AddAction(StartedAction.Name).AddText("."));
                    IsComplete = true;
                }
                else if (NextAnswerIndex < ListAnswer.Count)
                {
                    StartAnswer(ListAnswer[NextAnswerIndex]);
                    NextAnswerIndex++;
                }
                else
                {
                    IsComplete = true;
                }
            }
        }

        private void StartAnswer(CharacterReaction Answer)
        {
            string MomentName = LifeSimRequirement.TargetedByHostileActionRequirementName;
            if (Answer.Reactor == StartedAction.ActingCreature)
            {
                MomentName = LifeSimRequirement.UsesAnActionRequirementName;
            }

            LifeSimBattleContext BattleContext = LifeSimCharacterParams.GlobalParams.BattleContext;
            BattleContext.Self = Answer.Reactor;
            BattleContext.Opponent = StartedAction.ActingCreature;
            BattleContext.Roll = null;
            BattleContext.Fight = Fight;
            BattleContext.ThreatenedCreature = Answer.Reactor;
            BattleContext.TriggeringAction = StartedAction;
            if (Answer.ActsWithoutReaction && Answer.IsKept() && Answer.CanUse(Fight, MomentName, Trigger))
            {
                ActiveAnswer = Answer.Activate(Fight, MomentName, Trigger, null);
            }
        }
    }
}
