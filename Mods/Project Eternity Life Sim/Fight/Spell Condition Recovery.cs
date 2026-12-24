using System;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A save the creature a spell acts on attempts at once to recover from a condition, as if it had spent an action to, with the amount each degree lowers the condition by.
    public sealed class SpellConditionRecovery
    {
        private readonly string ConditionName;
        private readonly int CriticalSuccessAmount;
        public readonly int SuccessAmount;
        private readonly int FailureAmount;

        public SpellConditionRecovery(string ConditionName, int CriticalSuccessAmount, int SuccessAmount, int FailureAmount)
        {
            this.ConditionName = ConditionName;
            this.CriticalSuccessAmount = CriticalSuccessAmount;
            this.SuccessAmount = SuccessAmount;
            this.FailureAmount = FailureAmount;
        }

        // True when the creature has such a condition to recover from.
        public bool CanHelp(PlayerCharacter Creature)
        {
            ActiveCondition RecoverableCondition = ConditionRules.GetActionRecoverableCondition(Creature);
            return RecoverableCondition != null && string.Equals(RecoverableCondition.Name, ConditionName, StringComparison.OrdinalIgnoreCase);
        }

        // Nothing happens to a creature that has no such condition to recover from.
        public void Attempt(PlayerCharacter Creature, Skirmish Fight)
        {
            if (CanHelp(Creature))
            {
                ConditionRules.AttemptActionRecoverySave(Creature, ConditionRules.GetActionRecoverableCondition(Creature), Fight, RandomHelper.Next(20) + 1, CriticalSuccessAmount, SuccessAmount, FailureAmount);
            }
        }
    }
}
