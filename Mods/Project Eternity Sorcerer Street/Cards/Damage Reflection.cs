using System;
using System.Globalization;
using static ProjectEternity.Core.Operators;
using static ProjectEternity.GameScreens.SorcererStreetScreen.ActionPanelBattleAttackDamagePhase;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class DamageReflection
    {
        public readonly AttackTypes[] ArrayReflectType;
        public readonly NumberTypes SignOperator;
        public readonly string Value;
        public readonly bool IncreasesExistingReflection;

        public DamageReflection(AttackTypes[] ArrayReflectType, NumberTypes SignOperator, string Value, bool IncreasesExistingReflection)
        {
            this.ArrayReflectType = ArrayReflectType;
            this.SignOperator = SignOperator;
            this.Value = Value;
            this.IncreasesExistingReflection = IncreasesExistingReflection;
        }

        public bool IsSameReflection(DamageReflection Other)
        {
            if (SignOperator != Other.SignOperator || Value != Other.Value || IncreasesExistingReflection != Other.IncreasesExistingReflection
                || ArrayReflectType.Length != Other.ArrayReflectType.Length)
            {
                return false;
            }

            for (int T = 0; T < ArrayReflectType.Length; T++)
            {
                if (ArrayReflectType[T] != Other.ArrayReflectType[T])
                {
                    return false;
                }
            }

            return true;
        }

        public bool AppliesTo(CardAbilities AttackerAbilities)
        {
            foreach (AttackTypes ReflectType in ArrayReflectType)
            {
                if (IsAttackOfType(ReflectType, AttackerAbilities))
                {
                    return true;
                }
            }

            return false;
        }

        public double GetReflectedDamage(int IncomingDamage, double ExistingReflectedDamage)
        {
            double ParsedValue = double.Parse(Value, CultureInfo.InvariantCulture);
            if (IncreasesExistingReflection && ExistingReflectedDamage > 0)
            {
                if (SignOperator == NumberTypes.Relative)
                {
                    return ExistingReflectedDamage + ExistingReflectedDamage * ParsedValue / 100d;
                }

                return ExistingReflectedDamage + ParsedValue;
            }

            double ReflectedDamage = ParsedValue;
            if (SignOperator == NumberTypes.Relative)
            {
                ReflectedDamage = IncomingDamage * ParsedValue / 100d;
            }

            return Math.Max(ExistingReflectedDamage, ReflectedDamage);
        }
    }
}
