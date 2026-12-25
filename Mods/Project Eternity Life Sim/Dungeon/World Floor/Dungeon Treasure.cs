using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Chooses what the chests of a floor hold: gear near the level of the characters who come to it, one of a kind of treasure as often as of
    // another. A treasure is a row of the gear catalog, followed by the spell it holds for one made with its spell, as
    // "Items/Pathfinder 2e/Scrolls/1st-rank Scroll|Pathfinder 2e/Heal".
    public sealed class DungeonTreasure
    {
        public enum Kinds { Gem, Scroll, Wand, Staff, Weapon }

        // How far under and over the level of the characters a treasure is, and how far over it the best one is.
        const int LevelsUnder = 3;
        const int LevelsOver = 1;
        const int BestLevelsOver = 2;
        const char SpellSeparator = '|';

        // The folders of each kind.
        static readonly string[][] ArrayKindFolders = new string[][]
        {
            new string[] { "Items/Pathfinder 2e/Gems/" },
            new string[] { "Items/Pathfinder 2e/Scrolls/" },
            new string[] { "Items/Pathfinder 2e/Magic Wands/", "Items/Pathfinder 2e/Specialty Wands/", "Items/Pathfinder 2e/Wands/" },
            new string[] { "Items/Pathfinder 2e/Staves/" },
            new string[] { "Weapons/Pathfinder 2e/Specific Magic Weapons/" },
        };

        readonly int CharacterLevel;
        readonly Random Dice;
        readonly List<string> ListGearRow;

        public DungeonTreasure(int CharacterLevel, Random Dice)
        {
            this.CharacterLevel = CharacterLevel;
            this.Dice = Dice;
            ListGearRow = new List<string>();
            AddRows(GearCatalog.GearKinds.Item);
            AddRows(GearCatalog.GearKinds.Weapon);
        }

        public static bool IsTreasure(string ChestItem)
        {
            GearCatalog.GearKinds Kind;
            string GearPath;
            return GearCatalog.ReadRow(ChestItem, out Kind, out GearPath);
        }

        // False when the character can't carry it. Result says what happened.
        public static bool Give(string Treasure, PlayerCharacter Receiver, out string Result)
        {
            string[] ArrayPart = Treasure.Split(SpellSeparator);
            string SpellPath = string.Empty;
            if (ArrayPart.Length > 1)
            {
                SpellPath = ArrayPart[1];
            }

            GearCatalog.GearKinds Kind;
            string GearPath;
            GearCatalog.ReadRow(ArrayPart[0], out Kind, out GearPath);
            return InventoryEditing.AddGear(Receiver, Kind, GearPath, 1, SpellPath, out Result);
        }

        // One of the kinds the room keeps, or anything when there is none of them near the level of the characters. The best ones are over that level.
        public string Choose(DungeonRoomKind RoomKind, bool IsBest)
        {
            List<Kinds> ListAnyKind = new List<Kinds>(Enum.GetValues<Kinds>());
            List<Kinds> ListRoomKind = new List<Kinds>(RoomKind.ListTreasureKind);
            if (!OffersBonusWeapon())
            {
                ListAnyKind.Remove(Kinds.Weapon);
                ListRoomKind.Remove(Kinds.Weapon);
            }

            string Treasure = string.Empty;
            if (IsBest)
            {
                Treasure = ChooseAmong(ListRoomKind, CharacterLevel + 1, CharacterLevel + BestLevelsOver);
                if (Treasure.Length == 0)
                {
                    Treasure = ChooseAmong(ListAnyKind, CharacterLevel + 1, CharacterLevel + BestLevelsOver);
                }
            }

            if (Treasure.Length == 0)
            {
                Treasure = ChooseAmong(ListRoomKind, CharacterLevel - LevelsUnder, CharacterLevel + LevelsOver);
            }

            if (Treasure.Length == 0)
            {
                Treasure = ChooseAmong(ListAnyKind, CharacterLevel - LevelsUnder, CharacterLevel + LevelsOver);
            }

            return Treasure;
        }

        // Every magic weapon a chest holds has a bonus of its own, which the rules of the world can make rare.
        bool OffersBonusWeapon()
        {
            int Chance = LifeSimCharacterParams.Rules.BonusWeaponChance;
            return Chance >= 100 || Dice.Next(100) < Chance;
        }

        // Looks through the kinds in a random order. Empty when none has gear between the levels.
        string ChooseAmong(List<Kinds> ListKind, int LowestLevel, int HighestLevel)
        {
            List<Kinds> ListLeft = new List<Kinds>(ListKind);
            string Treasure = string.Empty;
            while (Treasure.Length == 0 && ListLeft.Count > 0)
            {
                Kinds Kind = ListLeft[Dice.Next(ListLeft.Count)];
                ListLeft.Remove(Kind);
                Treasure = ChooseFrom(ArrayKindFolders[Convert.ToInt32(Kind)], LowestLevel, HighestLevel);
            }

            return Treasure;
        }

        void AddRows(GearCatalog.GearKinds Kind)
        {
            List<string> ListGearPath = new List<string>();
            GearCatalog.CopyPaths(Kind, ListGearPath);
            foreach (string GearPath in ListGearPath)
            {
                ListGearRow.Add(GearCatalog.GetRowPrefix(Kind) + GearPath);
            }
        }

        // Reads the gear of the folders in a random order, up to the first between the levels. Empty when there is none.
        string ChooseFrom(string[] ArrayFolder, int LowestLevel, int HighestLevel)
        {
            List<string> ListRow = new List<string>();
            foreach (string Folder in ArrayFolder)
            {
                foreach (string GearRow in ListGearRow)
                {
                    if (GearRow.StartsWith(Folder, StringComparison.Ordinal))
                    {
                        ListRow.Add(GearRow);
                    }
                }
            }

            while (ListRow.Count > 0)
            {
                string GearRow = ListRow[Dice.Next(ListRow.Count)];
                ListRow.Remove(GearRow);
                string Treasure = CreateTreasure(GearRow, LowestLevel, HighestLevel);
                if (Treasure.Length > 0)
                {
                    return Treasure;
                }
            }

            return string.Empty;
        }

        // Empty when the gear isn't between the levels.
        string CreateTreasure(string GearRow, int LowestLevel, int HighestLevel)
        {
            GearCatalog.GearKinds Kind;
            string GearPath;
            GearCatalog.ReadRow(GearRow, out Kind, out GearPath);
            if (Kind == GearCatalog.GearKinds.Weapon)
            {
                Weapon MagicWeapon = new Weapon(GearPath, null);
                if (TreasureLevel.HasLevel(MagicWeapon) && IsBetween(TreasureLevel.GetLevel(MagicWeapon), LowestLevel, HighestLevel))
                {
                    return GearRow;
                }

                return string.Empty;
            }

            Item MagicItem = new Item(GearPath, null);
            if (!TreasureLevel.HasLevel(MagicItem) || !IsBetween(TreasureLevel.GetLevel(MagicItem), LowestLevel, HighestLevel))
            {
                return string.Empty;
            }

            if (MagicItem.HoldsChosenSpell())
            {
                return GearRow + SpellSeparator + ChooseSpell(MagicItem);
            }

            return GearRow;
        }

        static bool IsBetween(int Level, int LowestLevel, int HighestLevel)
        {
            return Level >= LowestLevel && Level <= HighestLevel;
        }

        // A spell of the item's own rank.
        string ChooseSpell(Item HoldingItem)
        {
            List<Spell> ListChoice = new List<Spell>();
            foreach (Spell HoldableSpell in InventoryEditing.GetHoldableSpells(HoldingItem))
            {
                if (HoldableSpell.Rank == HoldingItem.HeldSpellRank)
                {
                    ListChoice.Add(HoldableSpell);
                }
            }

            return ListChoice[Dice.Next(ListChoice.Count)].RelativePath;
        }
    }
}
