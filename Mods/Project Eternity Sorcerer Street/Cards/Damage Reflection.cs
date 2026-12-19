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
                if (ReflectsAttackType(ReflectType, AttackerAbilities))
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

        private static bool ReflectsAttackType(AttackTypes ReflectType, CardAbilities AttackerAbilities)
        {
            switch (ReflectType)
            {
                case AttackTypes.Scrolls:
                    return AttackerAbilities.ScrollAttack;

                case AttackTypes.All:
                case AttackTypes.NonScrolls:
                    return !AttackerAbilities.ScrollAttack;

                case AttackTypes.Neutral:
                    return HasNonScrollAffinity(AttackerAbilities, CreatureCard.ElementalAffinity.Neutral);

                case AttackTypes.Fire:
                    return HasNonScrollAffinity(AttackerAbilities, CreatureCard.ElementalAffinity.Fire);

                case AttackTypes.Water:
                    return HasNonScrollAffinity(AttackerAbilities, CreatureCard.ElementalAffinity.Water);

                case AttackTypes.Earth:
                    return HasNonScrollAffinity(AttackerAbilities, CreatureCard.ElementalAffinity.Earth);

                case AttackTypes.Air:
                    return HasNonScrollAffinity(AttackerAbilities, CreatureCard.ElementalAffinity.Air);

                default:
                    return false;
            }
        }

        private static bool HasNonScrollAffinity(CardAbilities AttackerAbilities, CreatureCard.ElementalAffinity Affinity)
        {
            return !AttackerAbilities.ScrollAttack && Array.IndexOf(AttackerAbilities.ArrayElementAffinity, Affinity) >= 0;
        }
    }
}
