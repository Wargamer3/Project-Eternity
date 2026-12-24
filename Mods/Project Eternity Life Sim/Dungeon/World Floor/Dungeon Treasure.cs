using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Chooses what the chests of a floor hold: gear near the level of the characters who come to it, one of a kind of treasure as often as of
    // another. A treasure is a row of the gear catalog, followed by the spell it holds for one made with its spell, as
    // "Items/Pathfinder 2e/Scrolls/1st-rank Scroll|Pathfinder 2e/Heal".
    public sealed class DungeonTreasure
    {
        // How far under and over the level of the characters a treasure is.
        const int LevelsUnder = 3;
        const int LevelsOver = 1;
        const char SpellSeparator = '|';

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

        public string Choose()
        {
            List<string[]> ListKind = new List<string[]>(ArrayKindFolders);
            string Treasure = string.Empty;
            while (Treasure.Length == 0 && ListKind.Count > 0)
            {
                string[] ArrayFolder = ListKind[Dice.Next(ListKind.Count)];
                ListKind.Remove(ArrayFolder);
                Treasure = ChooseFrom(ArrayFolder);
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

        // Reads the gear of the folders in a random order, up to the first near enough to the level of the characters. Empty when there is none.
        string ChooseFrom(string[] ArrayFolder)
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
                string Treasure = CreateTreasure(GearRow);
                if (Treasure.Length > 0)
                {
                    return Treasure;
                }
            }

            return string.Empty;
        }

        // Empty when the gear isn't near the level of the characters.
        string CreateTreasure(string GearRow)
        {
            GearCatalog.GearKinds Kind;
            string GearPath;
            GearCatalog.ReadRow(GearRow, out Kind, out GearPath);
            if (Kind == GearCatalog.GearKinds.Weapon)
            {
                Weapon MagicWeapon = new Weapon(GearPath, null);
                if (TreasureLevel.HasLevel(MagicWeapon) && IsNear(TreasureLevel.GetLevel(MagicWeapon)))
                {
                    return GearRow;
                }

                return string.Empty;
            }

            Item MagicItem = new Item(GearPath, null);
            if (!TreasureLevel.HasLevel(MagicItem) || !IsNear(TreasureLevel.GetLevel(MagicItem)))
            {
                return string.Empty;
            }

            if (MagicItem.HoldsChosenSpell())
            {
                return GearRow + SpellSeparator + ChooseSpell(MagicItem);
            }

            return GearRow;
        }

        bool IsNear(int Level)
        {
            return Level >= CharacterLevel - LevelsUnder && Level <= CharacterLevel + LevelsOver;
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
