using System;
using System.Collections.Generic;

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
        private static readonly string[] ArrayOtherType = { "Bleed", "Mental", "Poison", "Spirit" };
        // What a resistance against the damage of spells is listed as, whatever the type of that damage.
        public const string Spells = "Spells";
        // What a resistance against the damage of critical hits, or against precision damage, is listed as.
        public const string CriticalHits = "Critical Hits";
        public const string Precision = "Precision";
        // What damage can be besides its type, for the defenses of the creature it hurts (StrikeRoll.GetDamageTraits).
        public const string Magical = "Magical";
        public const string NonmagicalAttacks = "Nonmagical Attacks";
        public const string NonlethalAttacks = "Nonlethal Attacks";
        public const string AreaDamage = "Area Damage";
        public const string SplashDamage = "Splash Damage";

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

        // The names of the groups the type of damage belongs to.
        public static List<string> GetGroups(string DamageType)
        {
            List<string> ListGroup = new List<string>();
            ListGroup.Add(All);
            if (IsListed(ArrayPhysicalType, DamageType))
            {
                ListGroup.Add(Physical);
            }
            else if (IsListed(ArrayEnergyType, DamageType))
            {
                ListGroup.Add(Energy);
            }

            return ListGroup;
        }

        // The words of the logs for what a defense counts against.
        public static string GetShownName(string DamageName)
        {
            if (DamageName == All || DamageName == Physical || DamageName == Energy)
            {
                return DamageName.ToLowerInvariant() + " damage";
            }

            return DamageName.ToLowerInvariant();
        }

        // True when the damage is what the name says, among the traits it was given.
        public static bool HasTrait(List<string> ListDamageTrait, string TraitName)
        {
            foreach (string DamageTrait in ListDamageTrait)
            {
                if (string.Equals(DamageTrait, TraitName, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        // True for the name of a type of damage, such as Fire, and false for one of another trait, such as Water.
        public static bool IsDamageType(string TypeName)
        {
            return IsListed(ArrayPhysicalType, TypeName) || IsListed(ArrayEnergyType, TypeName) || IsListed(ArrayOtherType, TypeName);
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

        // The types of damage none of the listed ones is: the other physical types, or the other energy types when every physical one is listed.
        public static List<string> GetOtherTypes(List<string> ListDamageType)
        {
            List<string> ListOtherType = GetUnlistedTypes(ArrayPhysicalType, ListDamageType);
            if (ListOtherType.Count == 0)
            {
                return GetUnlistedTypes(ArrayEnergyType, ListDamageType);
            }

            return ListOtherType;
        }

        // Every type of damage the name counts for: itself, or those of its group.
        public static List<string> GetCoveredTypes(string DamageName)
        {
            List<string> ListKnownType = new List<string>(ArrayPhysicalType);
            ListKnownType.AddRange(ArrayEnergyType);
            List<string> ListCoveredType = new List<string>();
            foreach (string KnownType in ListKnownType)
            {
                if (Covers(DamageName, KnownType))
                {
                    ListCoveredType.Add(KnownType);
                }
            }

            return ListCoveredType;
        }

        private static List<string> GetUnlistedTypes(string[] ArrayType, List<string> ListDamageType)
        {
            List<string> ListUnlistedType = new List<string>();
            foreach (string KnownType in ArrayType)
            {
                if (!IsListed(ListDamageType.ToArray(), KnownType))
                {
                    ListUnlistedType.Add(KnownType);
                }
            }

            return ListUnlistedType;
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
