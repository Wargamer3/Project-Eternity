using System.Collections.Generic;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>The result of a battle. The game plays its steps with the result panels; the battle tester and the AI's battle forecast, which have no panels, play the same steps here in the order those panels open each other.</summary>
    public sealed class SimulatedBattleResult
    {
        public enum ResultSteps
        {
            End, EarlyResult, ItemDefeatDamage, Regeneration,
            AfterOpponentRegeneration, ItemDefeatDamageAfterRecovery, AfterRecovery, DefeatRewards,
            ItemDefeatRewards, Victory, VictoryEnd, AfterBattleRewards,
            LateDefeat, CardDeath, DefeatedItemDiscard, InvaderTransformationRestore,
            DefenderTransformationRestore, ItemDiscard,
        }

        public readonly SorcererStreetBattleContext Battle;
        // Null in the AI's forecast, which plays on copies and has no board.
        public readonly SorcererStreetMap Map;
        private readonly List<ResultSteps> ListStep;
        private readonly List<int> ListStepAttackOrderIndex;
        private int NextStepIndex;
        private int StartedStepAttackOrderIndex;
        private bool VictoryStepHasWinner;

        public bool VictoryStarted;
        public bool Started;
        public bool VictoryCompletedThisStep;
        public bool HasWinner;

        public bool IsComplete
        {
            get
            {
                return NextStepIndex >= ListStep.Count;
            }
        }

        // The step the next advance will play. Read them only while IsComplete is false.
        public ResultSteps NextStep
        {
            get
            {
                return ListStep[NextStepIndex];
            }
        }

        public int NextStepAttackOrderIndex
        {
            get
            {
                return ListStepAttackOrderIndex[NextStepIndex];
            }
        }

        public SimulatedBattleResult(SorcererStreetBattleContext Battle, SorcererStreetMap Map)
        {
            this.Battle = Battle;
            this.Map = Map;

            ListStep = new List<ResultSteps>();
            ListStepAttackOrderIndex = new List<int>();

            AddStep(ResultSteps.End, 0);
            AddStep(ResultSteps.End, 1);

            AddStep(ResultSteps.EarlyResult, 0);
            AddStep(ResultSteps.EarlyResult, 1);

            AddStep(ResultSteps.ItemDefeatDamage, 0);
            AddStep(ResultSteps.ItemDefeatDamage, 1);

            AddStep(ResultSteps.Regeneration, 0);
            AddStep(ResultSteps.AfterOpponentRegeneration, 0);
            AddStep(ResultSteps.Regeneration, 1);
            AddStep(ResultSteps.AfterOpponentRegeneration, 1);

            AddStep(ResultSteps.ItemDefeatDamageAfterRecovery, 0);
            AddStep(ResultSteps.ItemDefeatDamageAfterRecovery, 1);

            AddStep(ResultSteps.AfterRecovery, 0);
            AddStep(ResultSteps.AfterRecovery, 1);

            AddStep(ResultSteps.DefeatRewards, 0);
            AddStep(ResultSteps.ItemDefeatRewards, 0);
            AddStep(ResultSteps.Victory, 0);
            AddStep(ResultSteps.VictoryEnd, 0);
            AddStep(ResultSteps.AfterBattleRewards, 0);

            AddStep(ResultSteps.DefeatRewards, 1);
            AddStep(ResultSteps.ItemDefeatRewards, 1);
            AddStep(ResultSteps.Victory, 1);
            AddStep(ResultSteps.VictoryEnd, 1);
            AddStep(ResultSteps.AfterBattleRewards, 1);

            AddStep(ResultSteps.LateDefeat, 0);
            AddStep(ResultSteps.LateDefeat, 1);

            AddStep(ResultSteps.CardDeath, 0);
            AddStep(ResultSteps.DefeatedItemDiscard, 0);

            AddStep(ResultSteps.InvaderTransformationRestore, 0);
            AddStep(ResultSteps.DefenderTransformationRestore, 0);

            AddStep(ResultSteps.ItemDiscard, 0);
        }

        private void AddStep(ResultSteps Step, int AttackOrderIndex)
        {
            ListStep.Add(Step);
            ListStepAttackOrderIndex.Add(AttackOrderIndex);
        }

        // The host advances only after its bars and queued animations have finished.
        public void AdvanceBattleSequence()
        {
            Started = true;
            VictoryCompletedThisStep = false;
            if (IsComplete)
            {
                return;
            }

            ResultSteps StartedStep = ListStep[NextStepIndex];
            StartedStepAttackOrderIndex = ListStepAttackOrderIndex[NextStepIndex];
            NextStepIndex++;

            switch (StartedStep)
            {
                case ResultSteps.End:
                    Battle.StartCreatureAbilities(Battle.GetCreatureInAttackOrder(StartedStepAttackOrderIndex), ActionPanelBattleEndPhase.RequirementName);
                    return;

                case ResultSteps.EarlyResult:
                    ActionPanelBattleEarlyResultPhase.StartEarlyResultAbilities(Battle, StartedStepAttackOrderIndex);
                    return;

                case ResultSteps.ItemDefeatDamage:
                    Battle.StartDefeatedCreatureAbilities(Battle.GetCreatureInAttackOrder(StartedStepAttackOrderIndex), ActionPanelBattleItemDefeatDamagePhase.RequirementName);
                    return;

                case ResultSteps.Regeneration:
                    ActionPanelBattleRegenerationPhase.ApplyRegeneration(Battle, StartedStepAttackOrderIndex);
                    return;

                case ResultSteps.AfterOpponentRegeneration:
                    ActionPanelBattleAfterOpponentRegenerationPhase.StartAfterOpponentRegenerationAbilities(Battle, StartedStepAttackOrderIndex);
                    return;

                case ResultSteps.ItemDefeatDamageAfterRecovery:
                    Battle.StartDefeatedCreatureAbilities(Battle.GetCreatureInAttackOrder(StartedStepAttackOrderIndex), ActionPanelBattleItemDefeatDamagePhase.RequirementName);
                    return;

                case ResultSteps.AfterRecovery:
                    Battle.StartCreatureAbilities(Battle.GetCreatureInAttackOrder(StartedStepAttackOrderIndex), ActionPanelBattleAfterRecoveryPhase.RequirementName);
                    return;

                case ResultSteps.DefeatRewards:
                    Battle.StartDefeatedCreatureAbilities(Battle.GetCreatureInAttackOrder(StartedStepAttackOrderIndex), ActionPanelBattleDefeatRewardsPhase.RequirementName);
                    return;

                case ResultSteps.ItemDefeatRewards:
                    Battle.StartDefeatedCreatureAbilities(Battle.GetCreatureInAttackOrder(StartedStepAttackOrderIndex), ActionPanelBattleItemDefeatRewardsPhase.RequirementName);
                    return;

                case ResultSteps.Victory:
                    VictoryStarted = true;
                    VictoryStepHasWinner = ActionPanelBattleVictoryPhase.HasDefeatedOpponent(Battle, StartedStepAttackOrderIndex);
                    if (VictoryStepHasWinner)
                    {
                        HasWinner = true;
                    }

                    ActionPanelBattleVictoryPhase.StartVictoryAbilities(Battle, StartedStepAttackOrderIndex);
                    return;

                case ResultSteps.VictoryEnd:
                    // The winner's victory abilities are over: a battle played without a board counts the creature it destroyed now.
                    VictoryCompletedThisStep = VictoryStepHasWinner;
                    return;

                case ResultSteps.AfterBattleRewards:
                    Battle.StartCreatureAbilities(Battle.GetCreatureInAttackOrder(StartedStepAttackOrderIndex), ActionPanelBattleAfterBattleRewardsPhase.RequirementName);
                    return;

                case ResultSteps.LateDefeat:
                    Battle.StartDefeatedCreatureAbilities(Battle.GetCreatureInAttackOrder(StartedStepAttackOrderIndex), ActionPanelBattleLateDefeatPhase.RequirementName);
                    return;

                case ResultSteps.CardDeath:
                    BattleCardDeathAnimation.QueueCardDeathAnimation(Battle, Battle.InvaderCreature);
                    BattleCardDeathAnimation.QueueCardDeathAnimation(Battle, Battle.DefenderCreature);
                    return;

                case ResultSteps.DefeatedItemDiscard:
                    BattleItemDiscardAnimation.QueueDefeatedItemDiscard(Battle, Battle.InvaderCreature);
                    BattleItemDiscardAnimation.QueueDefeatedItemDiscard(Battle, Battle.DefenderCreature);
                    return;

                case ResultSteps.InvaderTransformationRestore:
                    ActionPanelBattleTransformationRestorePhase.RestoreTransformedCreature(Battle, Battle.InvaderCreature);
                    return;

                case ResultSteps.DefenderTransformationRestore:
                    ActionPanelBattleTransformationRestorePhase.RestoreTransformedCreature(Battle, Battle.DefenderCreature);
                    return;

                case ResultSteps.ItemDiscard:
                    BattleItemDiscardAnimation.QueueItemDiscard(Battle, Battle.InvaderCreature);
                    BattleItemDiscardAnimation.QueueItemDiscard(Battle, Battle.DefenderCreature);
                    return;
            }
        }
    }
}
