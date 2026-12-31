using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The champions of the fan patch Dark Cloud Enhanced (MiniBoss.cs): one floor in three, a monster comes bigger, stronger and always angry. It gives
    /// more ABS and money, and always leaves something good behind. Flying monsters, those that hold the floor's key and those that leave nothing are
    /// never champions.
    /// </summary>
    public class DungeonChampion
    {
        public const string WarningMessage = "A mysterious enemy lurks around. Be careful!";

        /// <summary>
        /// What a champion has more of than its kind.
        /// </summary>
        public const float Size = 1.5f;
        public const int LifeRate = 3;
        public const int AbsRate = 3;
        public const int MoneyRate = 3;

        /// <summary>
        /// The share of a thrown item's damage it takes.
        /// </summary>
        public const float ItemDamageRate = 0.1f;

        private const int ChampionChance = 30;
        private const int BackFloorKeyChance = 35;
        private const int WeaponChance = 15;
        private const int AttachmentChance = 50;
        private const int LuckyChance = 30;

        /// <summary>
        /// The item that opens the back floors of each dungeon.
        /// </summary>
        private static readonly string[] ArrayBackFloorKey = { "Tram Oil", "Sun Dew", "Flapping Fish", "Secret Path Key", "Bravery Launch", "Flapping Duster",
            "Crystal Eyeball" };

        private static readonly string[] ArrayLuckyAttachment = { "Garnet", "Amethyst", "Aquamarine", "Diamond", "Emerald", "Pearl", "Ruby", "Peridot", "Sapphire", "Opal",
            "Topaz", "Turquoise" };

        private static readonly string[] ArrayAttachment = { "Fire", "Ice", "Thunder", "Wind", "Holy", "Attack", "Endurance", "Speed", "Magic", "Dragon Slayer", "Undead Buster",
            "Sea Killer", "Stone Breaker", "Plant Buster", "Beast Buster", "Sky Hunter", "Metal Breaker", "Mimic Breaker", "Mage Slayer" };

        private static readonly string[] ArrayLuckyItem = { "Stamina Drink", "Powerup Powder", "Dran's Feather" };
        private static readonly string[] ArrayItem = { "Anti-Freeze Amulet", "Anti-Curse Amulet", "Anti-Goo Amulet", "Antidote Amulet" };

        /// <summary>
        /// What it leaves.
        /// </summary>
        public readonly DungeonBoxItem Treasure;

        private DungeonChampion(DungeonBoxItem Treasure)
        {
            this.Treasure = Treasure;
        }

        /// <summary>
        /// Makes one of the floor's monsters a champion when the floor has one, and returns it, or null.
        /// </summary>
        public static DungeonMonster Choose(List<DungeonMonster> ListMonster, int DungeonNumber, DungeonBoxItemSet FloorItems, Random ChampionRandom)
        {
            if (ChampionRandom.Next(100) >= ChampionChance)
            {
                return null;
            }

            List<DungeonMonster> ListChoice = new List<DungeonMonster>();
            foreach (DungeonMonster ActiveMonster in ListMonster)
            {
                if (CanBeChampion(ActiveMonster))
                {
                    ListChoice.Add(ActiveMonster);
                }
            }

            if (ListChoice.Count == 0)
            {
                return null;
            }

            DungeonMonster ChosenMonster = ListChoice[ChampionRandom.Next(ListChoice.Count)];
            ChosenMonster.BecomeChampion(new DungeonChampion(ChooseTreasure(DungeonNumber, FloorItems, ChampionRandom)));
            return ChosenMonster;
        }

        public static bool CanBeChampion(DungeonMonster ActiveMonster)
        {
            return ActiveMonster.IsAlive && !ActiveMonster.IsHiddenInBox && ActiveMonster.HeldKeyName.Length == 0 && ActiveMonster.Definition.DropsItems
                && ActiveMonster.Definition.Kind != Monster.MonsterKinds.NoLockOn && ActiveMonster.Definition.Family != Monster.MonsterFamilies.Sky;
        }

        /// <summary>
        /// The key of the back floors first, then a weapon of the floor's boxes, then an attachment, and an item when none of these come.
        /// </summary>
        private static DungeonBoxItem ChooseTreasure(int DungeonNumber, DungeonBoxItemSet FloorItems, Random ChampionRandom)
        {
            if (DungeonNumber >= 0 && DungeonNumber < ArrayBackFloorKey.Length && ChampionRandom.Next(100) < BackFloorKeyChance)
            {
                return new DungeonBoxItem(DungeonBoxItem.BoxItemKinds.Item, ArrayBackFloorKey[DungeonNumber], 0);
            }

            List<DungeonBoxItem> ListWeapon = GetWeapons(FloorItems);
            if (ListWeapon.Count > 0 && ChampionRandom.Next(100) < WeaponChance)
            {
                return ListWeapon[ChampionRandom.Next(ListWeapon.Count)];
            }

            if (ChampionRandom.Next(100) < AttachmentChance)
            {
                return new DungeonBoxItem(DungeonBoxItem.BoxItemKinds.Attachment, ChooseName(ArrayLuckyAttachment, ArrayAttachment, ChampionRandom), 0);
            }

            return new DungeonBoxItem(DungeonBoxItem.BoxItemKinds.Item, ChooseName(ArrayLuckyItem, ArrayItem, ChampionRandom), 0);
        }

        public static List<DungeonBoxItem> GetWeapons(DungeonBoxItemSet FloorItems)
        {
            List<DungeonBoxItem> ListWeapon = new List<DungeonBoxItem>();
            if (FloorItems == null)
            {
                return ListWeapon;
            }

            foreach (DungeonBoxItem ActiveItem in FloorItems.ListItem)
            {
                if (ActiveItem.Kind == DungeonBoxItem.BoxItemKinds.Weapon)
                {
                    ListWeapon.Add(ActiveItem);
                }
            }

            return ListWeapon;
        }

        private static string ChooseName(string[] ArrayLuckyName, string[] ArrayName, Random ChampionRandom)
        {
            if (ChampionRandom.Next(100) < LuckyChance)
            {
                return ArrayLuckyName[ChampionRandom.Next(ArrayLuckyName.Length)];
            }

            return ArrayName[ChampionRandom.Next(ArrayName.Length)];
        }
    }
}
