using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // An active spell lessens a condition a creature it affects is about to gain, as confidence lessens fear.
    public sealed class ActiveSpellConditionRelief
    {
        // The conditions, separated by commas, whose value it lowers.
        public readonly string ValueConditionNames;
        // The conditions, separated by commas, whose duration it shortens, by as many rounds and never below 1.
        public readonly string RoundConditionNames;
        public readonly int Amount;
        // The value it leaves at least. 0 when it can keep the creature from gaining the condition.
        public readonly int MinimumValue;
        // The degree of the save that gave the condition, or several separated by |, that ends the spell for the creature once it lessened it. Always for any condition,
        // whatever gave it. Empty for a spell that goes on.
        public readonly string EndsSpellWhen;

        public ActiveSpellConditionRelief(string ValueConditionNames, string RoundConditionNames, int Amount, int MinimumValue, string EndsSpellWhen)
        {
            this.ValueConditionNames = ValueConditionNames;
            this.RoundConditionNames = RoundConditionNames;
            this.Amount = Amount;
            this.MinimumValue = MinimumValue;
            this.EndsSpellWhen = EndsSpellWhen;
        }

        public bool Relieves(string ConditionName)
        {
            return BattleCondition.Listed(ValueConditionNames, ConditionName) || BattleCondition.Listed(RoundConditionNames, ConditionName);
        }

        public int GetValue(string ConditionName, int Value)
        {
            if (!BattleCondition.Listed(ValueConditionNames, ConditionName))
            {
                return Value;
            }

            return Math.Min(Value, Math.Max(MinimumValue, Value - Amount));
        }

        public int GetRounds(string ConditionName, int Rounds)
        {
            if (Rounds <= 0 || !BattleCondition.Listed(RoundConditionNames, ConditionName))
            {
                return Rounds;
            }

            return Math.Max(1, Rounds - Amount);
        }
    }
}
