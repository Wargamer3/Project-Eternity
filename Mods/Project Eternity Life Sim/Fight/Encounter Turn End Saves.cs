using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The saves a creature attempts at the end of its turn, each rolled with the reactions to it (DefensiveSave): the save of each condition that has one, which
    /// ends it on a success, then, as a round of its afflictions goes by, the save of each affliction whose stage ended.
    /// </summary>
    public sealed class EncounterTurnEndSaves : EncounterSequence
    {
        public enum Stages { SaveAgainstConditions, SaveAgainstAfflictions }

        private readonly Skirmish Fight;
        private readonly PlayerCharacter Who;
        private readonly List<ActiveCondition> ListRecoveryCondition;
        private int NextConditionIndex;
        private ActiveCondition SavedCondition;
        private List<ActiveAffliction> ListDueAffliction;
        private int NextAfflictionIndex;
        private ActiveAffliction SavedAffliction;
        private DefensiveSave PendingSave;
        private Stages Stage;

        public EncounterTurnEndSaves(Skirmish Fight, PlayerCharacter Who)
        {
            this.Fight = Fight;
            this.Who = Who;
            ListRecoveryCondition = ConditionRules.GetTurnEndRecoveryConditions(Who, Fight);
            Stage = Stages.SaveAgainstConditions;
        }

        public override void PlayStages()
        {
            if (Stage == Stages.SaveAgainstConditions)
            {
                if (!SaveAgainstConditions())
                {
                    return;
                }

                ListDueAffliction = Who.Afflictions.AdvanceRoundToSaves(Fight);
                Stage = Stages.SaveAgainstAfflictions;
            }

            if (SaveAgainstAfflictions())
            {
                IsComplete = true;
            }
        }

        // False while a save waits for the reactions to it.
        private bool SaveAgainstConditions()
        {
            while (true)
            {
                if (PendingSave != null)
                {
                    if (!PendingSave.HasResult())
                    {
                        return false;
                    }

                    if (ConditionRules.ApplyRecoverySave(Who, SavedCondition, PendingSave.GetResult().Degree, Fight))
                    {
                        ConditionRules.EndRecoveredCondition(Who, SavedCondition);
                    }

                    PendingSave = null;
                }

                if (NextConditionIndex >= ListRecoveryCondition.Count)
                {
                    return true;
                }

                SavedCondition = ListRecoveryCondition[NextConditionIndex];
                NextConditionIndex++;
                if (Who.Combat.Conditions.Contains(SavedCondition))
                {
                    PendingSave = Fight.RollDefensiveSave(ConditionRules.CreateRecoverySaveEffect(Who, SavedCondition), Who, SavedCondition.RecoverySave, RandomHelper.Next(20) + 1,
                        Who.Combat.GetSaveModifier(SavedCondition.RecoverySave, 0), 0, SavedCondition.RecoveryDifficulty, 0);
                }
            }
        }

        // False while a save waits for the reactions to it.
        private bool SaveAgainstAfflictions()
        {
            while (true)
            {
                if (PendingSave != null)
                {
                    if (!PendingSave.HasResult())
                    {
                        return false;
                    }

                    Who.Afflictions.ApplyStageSave(SavedAffliction, PendingSave.GetResult().Degree, Fight);
                    PendingSave = null;
                }

                if (NextAfflictionIndex >= ListDueAffliction.Count)
                {
                    return true;
                }

                SavedAffliction = ListDueAffliction[NextAfflictionIndex];
                NextAfflictionIndex++;
                if (Who.Afflictions.ListAffliction.Contains(SavedAffliction))
                {
                    string Save = SavedAffliction.Asset.Save;
                    PendingSave = Fight.RollDefensiveSave(Who.Afflictions.CreateStageSaveEffect(SavedAffliction), Who, Save, RandomHelper.Next(20) + 1,
                        Who.Combat.GetSaveModifier(Save, 0), 0, SavedAffliction.DifficultyClass, 0);
                }
            }
        }
    }
}
