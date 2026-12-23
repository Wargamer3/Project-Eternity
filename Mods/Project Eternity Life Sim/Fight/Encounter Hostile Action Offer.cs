using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The answers to a hostile action before anything of it is rolled (Targeted By Hostile Action): those the foes it is taken against have without spending a reaction,
    /// from the spells that last on them, their feats or their traits, as a sanctuary that asks a save of whoever attacks its creature. They act one after the other,
    /// each once the save before it is over, until one makes the creature waste its action.
    /// </summary>
    public sealed class EncounterHostileActionOffer : EncounterSequence
    {
        private readonly Skirmish Fight;
        private readonly HostileAction AnsweredAction;
        private readonly ReactionTrigger Trigger;
        private readonly List<CharacterReaction> ListAnswer;
        private bool HasStarted;
        private int NextAnswerIndex;
        private EncounterSequence ActiveAnswer;

        public EncounterHostileActionOffer(Skirmish Fight, HostileAction AnsweredAction)
        {
            this.Fight = Fight;
            this.AnsweredAction = AnsweredAction;
            Trigger = new ReactionTrigger(AnsweredAction);
            ListAnswer = new List<CharacterReaction>();
        }

        public override void PlayStages()
        {
            if (!HasStarted)
            {
                HasStarted = true;
                foreach (PlayerCharacter AnsweringFoe in AnsweredAction.ListFoe)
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
                if (AnsweredAction.ActingCreature.CurrentHP <= 0)
                {
                    AnsweredAction.IsWasted = true;
                }

                if (AnsweredAction.IsWasted)
                {
                    Fight.Report(new CombatLogLine().AddCombatant(AnsweredAction.ActingCreature).AddText(" wastes its action."));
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
            LifeSimBattleContext BattleContext = LifeSimCharacterParams.GlobalParams.BattleContext;
            BattleContext.Self = Answer.Reactor;
            BattleContext.Opponent = AnsweredAction.ActingCreature;
            BattleContext.Roll = null;
            BattleContext.Fight = Fight;
            BattleContext.ThreatenedCreature = Answer.Reactor;
            BattleContext.TriggeringAction = AnsweredAction;
            if (Answer.ActsWithoutReaction && Answer.IsKept() && Answer.CanUse(Fight, LifeSimRequirement.TargetedByHostileActionRequirementName, Trigger))
            {
                ActiveAnswer = Answer.Activate(Fight, LifeSimRequirement.TargetedByHostileActionRequirementName, Trigger, null);
            }
        }
    }
}
