using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The level characters find an item at, from what it does: the rank of its spells, the runes of a weapon, or the worth of a gem.
    public static class TreasureLevel
    {
        // One of a kind, or with a will of its own.
        static readonly string[] ArrayUnusualTrait = new string[] { "Cursed", "Intelligent", "Rare", "Unique" };

        // The level of consumables worth as much.
        static readonly Dictionary<string, int> DicLevelByGemTag = new Dictionary<string, int>
        {
            { "Gem/Lesser Semiprecious", 0 },
            { "Gem/Moderate Semiprecious", 1 },
            { "Gem/Greater Semiprecious", 3 },
            { "Gem/Lesser Precious", 8 },
            { "Gem/Moderate Precious", 11 },
            { "Gem/Greater Precious", 15 },
        };

        static readonly Dictionary<string, int> DicLevelByRune = new Dictionary<string, int>
        {
            { "Weapon Potency +1", 2 },
            { "Striking", 4 },
            { "Weapon Potency +2", 10 },
            { "Greater Striking", 12 },
            { "Weapon Potency +3", 16 },
            { "Major Striking", 19 },
        };

        public static bool HasLevel(Weapon MagicWeapon)
        {
            return !IsUnusual(MagicWeapon.ListTraitsRelativePath) && GetLevel(MagicWeapon) > 0;
        }

        // The level of its strongest potency or striking rune, 0 without any.
        public static int GetLevel(Weapon MagicWeapon)
        {
            int Level = 0;
            foreach (string TraitPath in MagicWeapon.ListTraitsRelativePath)
            {
                int RuneLevel;
                if (DicLevelByRune.TryGetValue(SaveEffect.GetTraitName(TraitPath), out RuneLevel))
                {
                    Level = Math.Max(Level, RuneLevel);
                }
            }

            return Level;
        }

        public static bool HasLevel(Item MagicItem)
        {
            return !IsUnusual(MagicItem.ListTraitsRelativePath) && (MagicItem.HeldSpellRank > 0 || MagicItem.ListStaffSpell.Count > 0 || GetGemTag(MagicItem).Length > 0);
        }

        public static int GetLevel(Item MagicItem)
        {
            if (MagicItem.ListStaffSpell.Count > 0)
            {
                return GetHighestRank(MagicItem.ListStaffSpell) * 2 + 2;
            }

            if (MagicItem.HeldSpellRank == 0)
            {
                return DicLevelByGemTag[GetGemTag(MagicItem)];
            }

            // A scroll casts its spell once. A wand casts it every day, and one with a spell of its own adds something to it.
            if (MagicItem.UsesPerDay == 0)
            {
                return MagicItem.HeldSpellRank * 2 - 1;
            }

            if (MagicItem.HoldsChosenSpell())
            {
                return MagicItem.HeldSpellRank * 2 + 1;
            }

            return MagicItem.HeldSpellRank * 2 + 2;
        }

        static int GetHighestRank(List<StaffSpell> ListStaffSpell)
        {
            int HighestRank = 0;
            foreach (StaffSpell CastSpell in ListStaffSpell)
            {
                HighestRank = Math.Max(HighestRank, CastSpell.Rank);
            }

            return HighestRank;
        }

        // Empty for an item that is no gem.
        static string GetGemTag(Item MagicItem)
        {
            foreach (string ItemTag in MagicItem.ArrayTags)
            {
                if (DicLevelByGemTag.ContainsKey(ItemTag))
                {
                    return ItemTag;
                }
            }

            return string.Empty;
        }

        static bool IsUnusual(List<string> ListTraitPath)
        {
            foreach (string UnusualTrait in ArrayUnusualTrait)
            {
                if (SaveEffect.HasTraitName(ListTraitPath, UnusualTrait))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
