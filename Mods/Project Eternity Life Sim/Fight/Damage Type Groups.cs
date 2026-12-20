using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The damage types a name covers: a type itself, All for every type, Physical for bludgeoning, piercing and slashing, and Energy for acid, cold, electricity,
    // fire, force, sonic, vitality and void.
    public static class DamageTypeGroups
    {
        public const string All = "All";
        public const string Physical = "Physical";
        public const string Energy = "Energy";

        private static readonly string[] ArrayPhysicalType = { "Bludgeoning", "Piercing", "Slashing" };
        private static readonly string[] ArrayEnergyType = { "Acid", "Cold", "Electricity", "Fire", "Force", "Sonic", "Vitality", "Void" };

        public static bool Covers(string ListedType, string DamageType)
        {
            if (string.Equals(ListedType, All, StringComparison.OrdinalIgnoreCase) || string.Equals(ListedType, DamageType, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (string.Equals(ListedType, Physical, StringComparison.OrdinalIgnoreCase))
            {
                return IsListed(ArrayPhysicalType, DamageType);
            }

            if (string.Equals(ListedType, Energy, StringComparison.OrdinalIgnoreCase))
            {
                return IsListed(ArrayEnergyType, DamageType);
            }

            return false;
        }

        // True when one of the types, separated by |, covers the damage type.
        public static bool CoversAny(string ListedTypes, string DamageType)
        {
            foreach (string ListedType in ListedTypes.Split('|'))
            {
                if (Covers(ListedType.Trim(), DamageType))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsListed(string[] ArrayType, string DamageType)
        {
            foreach (string ListedType in ArrayType)
            {
                if (string.Equals(ListedType, DamageType, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
