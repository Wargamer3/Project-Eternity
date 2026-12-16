using System.Collections.Generic;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Plays the preparation steps where there are no panels: the battle tester and the AI's battle forecast. The steps are listed in the order the battle panels open each other, and each step runs the rule of its panel.</summary>
    public sealed class SimulatedBattlePreparation
    {
        public enum PreparationSteps
        {
            Protection, Entry, CreatureTransformation, PlayerTransformation,
            ItemTransformation, CreatureCombination, AttackOrder, FirstAttacker,
            CreatureModifier, PlayerEnchantModifier, CreatureEnchantModifier, ItemModifier,
            LandBonus, Boost,
        }

        private readonly SorcererStreetBattleContext Battle;
        private readonly List<PreparationSteps> ListStep;
        private readonly List<bool> ListStepIsInvaderTurn;
        private readonly int LandBonusStepIndex;
        private int NextStepIndex;

        // The step whose abilities are playing or have just finished. Read them only once HasStartedStep is true.
        public bool HasStartedStep;
        public PreparationSteps StartedStep;
        public bool StartedStepIsInvaderTurn;
        public bool IsComplete;

        public SimulatedBattlePreparation(SorcererStreetBattleContext Battle)
        {
            this.Battle = Battle;

            Battle.Items.CommitBattleItems();

            ListStep = new List<PreparationSteps>();
            ListStepIsInvaderTurn = new List<bool>();

            AddStep(PreparationSteps.Protection, true);
            AddStep(PreparationSteps.Protection, false);

            AddStep(PreparationSteps.Entry, true);
            AddStep(PreparationSteps.Entry, false);

            AddStep(PreparationSteps.CreatureTransformation, true);
            AddStep(PreparationSteps.PlayerTransformation, true);
            AddStep(PreparationSteps.ItemTransformation, true);
            AddStep(PreparationSteps.CreatureCombination, true);

            AddStep(PreparationSteps.CreatureTransformation, false);
            AddStep(PreparationSteps.PlayerTransformation, false);
            AddStep(PreparationSteps.ItemTransformation, false);
            AddStep(PreparationSteps.CreatureCombination, false);

            AddStep(PreparationSteps.AttackOrder, true);
            AddStep(PreparationSteps.AttackOrder, false);
            AddStep(PreparationSteps.FirstAttacker, true);

            AddStep(PreparationSteps.CreatureModifier, true);
            AddStep(PreparationSteps.PlayerEnchantModifier, true);
            AddStep(PreparationSteps.CreatureEnchantModifier, true);
            AddStep(PreparationSteps.ItemModifier, true);

            LandBonusStepIndex = ListStep.Count;
            AddStep(PreparationSteps.LandBonus, false);

            AddStep(PreparationSteps.CreatureModifier, false);
            AddStep(PreparationSteps.PlayerEnchantModifier, false);
            AddStep(PreparationSteps.CreatureEnchantModifier, false);
            AddStep(PreparationSteps.ItemModifier, false);

            AddStep(PreparationSteps.Boost, true);
            AddStep(PreparationSteps.Boost, false);
        }

        private void AddStep(PreparationSteps Step, bool IsInvaderTurn)
        {
            ListStep.Add(Step);
            ListStepIsInvaderTurn.Add(IsInvaderTurn);
        }

        public void StartNextPhase()
        {
            if (Battle.AbilitySequence.HasPendingAbility)
            {
                return;
            }

            if (Battle.HasDisplacedCreature())
            {
                IsComplete = true;
                return;
            }

            if (HasStartedStep && IsModifierStep(StartedStep) && Battle.HasCreatureWithoutHP())
            {
                if (!StartedStepIsInvaderTurn)
                {
                    IsComplete = true;
                    return;
                }

                NextStepIndex = LandBonusStepIndex;
            }

            if (NextStepIndex >= ListStep.Count)
            {
                IsComplete = true;
                return;
            }

            HasStartedStep = true;
            StartedStep = ListStep[NextStepIndex];
            StartedStepIsInvaderTurn = ListStepIsInvaderTurn[NextStepIndex];
            NextStepIndex++;

            switch (StartedStep)
            {
                case PreparationSteps.Protection:
                    StartStepAbilities(ActionPanelBattleProtectionPhase.RequirementName);
                    return;

                case PreparationSteps.Entry:
                    StartStepAbilities(ActionPanelBattleStartPhase.RequirementName);
                    return;

                case PreparationSteps.CreatureTransformation:
                    StartStepAbilities(ActionPanelBattleCreatureTransformationPhase.RequirementName);
                    return;

                case PreparationSteps.PlayerTransformation:
                    StartStepAbilities(ActionPanelBattlePlayerTransformationPhase.RequirementName);
                    return;

                case PreparationSteps.ItemTransformation:
                    StartStepAbilities(ActionPanelBattleItemTransformationPhase.RequirementName);
                    return;

                case PreparationSteps.CreatureCombination:
                    StartStepAbilities(ActionPanelBattleCreatureCombinationPhase.RequirementName);
                    return;

                case PreparationSteps.AttackOrder:
                    StartStepAbilities(ActionPanelBattleAttackOrderPhase.RequirementName);
                    return;

                case PreparationSteps.FirstAttacker:
                    ActionPanelBattleFirstAttackerPhase.SetFirstAttacker(Battle);
                    return;

                case PreparationSteps.CreatureModifier:
                    StartStepAbilities(ActionPanelBattleCreatureModifierPhase.RequirementName);
                    return;

                case PreparationSteps.PlayerEnchantModifier:
                    StartStepAbilities(ActionPanelBattlePlayerEnchantModifierPhase.RequirementName);
                    return;

                case PreparationSteps.CreatureEnchantModifier:
                    StartStepAbilities(ActionPanelBattleCreatureEnchantModifierPhase.RequirementName);
                    return;

                case PreparationSteps.ItemModifier:
                    StartStepAbilities(ActionPanelBattleItemModifierPhase.RequirementName);
                    return;

                case PreparationSteps.LandBonus:
                    ActionPanelBattleLandBonusPhase.ApplyLandBonus(Battle);
                    return;

                case PreparationSteps.Boost:
                    ActionPanelBattleBoostPhase.StartBoostAbilities(Battle, StartedStepIsInvaderTurn);
                    return;
            }
        }

        private void StartStepAbilities(string RequirementName)
        {
            Battle.SetBattleAbilityOwnerForTurn(StartedStepIsInvaderTurn);
            Battle.AbilitySequence.StartAbilities(RequirementName);
        }

        private static bool IsModifierStep(PreparationSteps FinishedStep)
        {
            switch (FinishedStep)
            {
                case PreparationSteps.CreatureModifier:
                case PreparationSteps.PlayerEnchantModifier:
                case PreparationSteps.CreatureEnchantModifier:
                case PreparationSteps.ItemModifier:
                    return true;

                default:
                    return false;
            }
        }
    }
}
