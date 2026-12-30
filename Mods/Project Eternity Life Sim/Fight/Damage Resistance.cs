using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One resistance of a creature, as 5 against fire, or 10 against physical damage except silver.
    public sealed class DamageResistance
    {
        // The damage it counts against: a type, a group of types (DamageTypeGroups), or what else the damage is, as a spell's (StrikeRoll.GetDamageTraits).
        public readonly string DamageType;
        public readonly int Amount;
        // What gets through it, separated by |, with + between the names one damage must all have, as Force|Magical+Silver. Empty for none.
        public readonly string Exceptions;
        // It is twice as high against damage that isn't magical, as the one of a ghost.
        public readonly bool DoubledAgainstNonmagical;

        public DamageResistance(string DamageType, int Amount, string Exceptions, bool DoubledAgainstNonmagical)
        {
            this.DamageType = DamageType;
            this.Amount = Amount;
            this.Exceptions = Exceptions;
            this.DoubledAgainstNonmagical = DoubledAgainstNonmagical;
        }

        // Every resistance of the list is lowered by the amount. Those left at 0 go.
        public static void LowerAll(List<DamageResistance> ListResistance, int Loss)
        {
            if (Loss <= 0)
            {
                return;
            }

            for (int R = ListResistance.Count - 1; R >= 0; R--)
            {
                DamageResistance LoweredResistance = ListResistance[R];
                if (LoweredResistance.Amount <= Loss)
                {
                    ListResistance.RemoveAt(R);
                }
                else
                {
                    ListResistance[R] = new DamageResistance(LoweredResistance.DamageType, LoweredResistance.Amount - Loss, LoweredResistance.Exceptions, LoweredResistance.DoubledAgainstNonmagical);
                }
            }
        }

        // Takes the greatest resistance out of the list.
        public static void RemoveGreatest(List<DamageResistance> ListResistance)
        {
            DamageResistance GreatestResistance = null;
            foreach (DamageResistance OwnResistance in ListResistance)
            {
                if (GreatestResistance == null || OwnResistance.Amount > GreatestResistance.Amount)
                {
                    GreatestResistance = OwnResistance;
                }
            }

            ListResistance.Remove(GreatestResistance);
        }

        // The resistance against damage of the type that is also what the traits name, or 0 when it doesn't count against it.
        public int GetAmount(string ReceivedType, List<string> ListDamageTrait)
        {
            if (!IsNamed(DamageType, ReceivedType, ListDamageTrait) || IsExcepted(ReceivedType, ListDamageTrait))
            {
                return 0;
            }

            if (DoubledAgainstNonmagical && DamageTypeGroups.HasTrait(ListDamageTrait, DamageTypeGroups.NonmagicalAttacks))
            {
                return Amount * 2;
            }

            return Amount;
        }

        private bool IsExcepted(string ReceivedType, List<string> ListDamageTrait)
        {
            foreach (string ExceptedDamage in Exceptions.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (HasEveryName(ExceptedDamage, ReceivedType, ListDamageTrait))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HasEveryName(string ExceptedDamage, string ReceivedType, List<string> ListDamageTrait)
        {
            foreach (string RequiredName in ExceptedDamage.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (!IsNamed(RequiredName, ReceivedType, ListDamageTrait))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool IsNamed(string DamageName, string ReceivedType, List<string> ListDamageTrait)
        {
            return DamageTypeGroups.Covers(DamageName, ReceivedType) || DamageTypeGroups.HasTrait(ListDamageTrait, DamageName);
        }
    }
}
