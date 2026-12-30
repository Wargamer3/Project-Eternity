using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A d20 a creature rolls as each of its turns starts and can use instead of the roll of a check, before the next one. Each one it uses makes the next one better, and the spell
    // that gives them ends once a turn goes by without.
    public sealed class SpellKeptRoll
    {
        private const string EveryCheck = "Attack,Perception,Fortitude,Reflex,Will,Skill";

        private readonly int MaximumBonus;
        // 0 before its first turn.
        public int Natural;
        // The status bonus to the check the roll is used for.
        private int Bonus;
        private bool IsUsed;
        // The next check of the creature uses the roll.
        public bool IsArmed;

        public SpellKeptRoll(int MaximumBonus)
        {
            this.MaximumBonus = MaximumBonus;
        }

        public bool CanArm()
        {
            return Natural > 0 && !IsUsed && !IsArmed;
        }

        // A turn of the creature starts, with a new roll. False when it didn't use the last one.
        public bool StartTurn(int NewNatural)
        {
            if (Natural > 0 && !IsUsed)
            {
                return false;
            }

            if (Natural > 0)
            {
                Bonus = Math.Min(Bonus + 1, MaximumBonus);
            }

            Natural = NewNatural;
            IsUsed = false;
            IsArmed = false;
            return true;
        }

        // What the check rolls instead.
        public int Use()
        {
            IsUsed = true;
            IsArmed = false;
            return Natural;
        }

        public int GetBonus(string RollName)
        {
            if (IsArmed && BattleCondition.Listed(EveryCheck, RollName))
            {
                return Bonus;
            }

            return 0;
        }
    }
}
