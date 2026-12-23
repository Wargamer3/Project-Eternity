using System;
using System.IO;
using System.Text;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The names of Dark Cloud 2's items and monsters by their numbers, for the editor: its tables only hold numbers.
    /// </summary>
    public static class DarkCloud2Names
    {
        private static readonly SortedDictionary<int, string> DicItemName = ReadItemNames();
        private static readonly SortedDictionary<int, string> DicMonsterName = ReadMonsterNames();

        /// <summary>
        /// The number and the name, such as 297 Fire Gem; the number alone when nothing has it.
        /// </summary>
        public static string GetItemText(int ItemNumber)
        {
            return GetText(DicItemName, ItemNumber);
        }

        public static string GetMonsterText(int MonsterNumber)
        {
            return GetText(DicMonsterName, MonsterNumber);
        }

        public static bool HasItem(int ItemNumber)
        {
            return DicItemName.ContainsKey(ItemNumber);
        }

        public static bool HasMonster(int MonsterNumber)
        {
            return DicMonsterName.ContainsKey(MonsterNumber);
        }

        public static List<int> GetItemNumbers()
        {
            return new List<int>(DicItemName.Keys);
        }

        public static List<int> GetMonsterNumbers()
        {
            return new List<int>(DicMonsterName.Keys);
        }

        private static string GetText(SortedDictionary<int, string> DicName, int Number)
        {
            string Name;
            if (DicName.TryGetValue(Number, out Name))
            {
                return Number + " " + Name;
            }

            return Number.ToString();
        }

        private static SortedDictionary<int, string> ReadItemNames()
        {
            SortedDictionary<int, string> DicName = new SortedDictionary<int, string>();
            foreach (DarkCloud2ItemInfo ActiveInfo in new DarkCloud2ItemTable(new List<string>()).GetInfos())
            {
                if (ActiveInfo.Name.Length > 0)
                {
                    DicName.Add(ActiveInfo.ItemNumber, ActiveInfo.Name);
                }
            }

            return DicName;
        }

        private static SortedDictionary<int, string> ReadMonsterNames()
        {
            SortedDictionary<int, string> DicName = new SortedDictionary<int, string>();
            if (!Directory.Exists(BrightSky2Content.MonstersPath))
            {
                return DicName;
            }

            foreach (string MonsterPath in Directory.GetFiles(BrightSky2Content.MonstersPath, "*" + Monster.FileExtension))
            {
                FileStream FS = new FileStream(MonsterPath, FileMode.Open, FileAccess.Read);
                BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);
                Monster ActiveMonster = new Monster(BR);
                BR.Close();
                FS.Close();
                DicName[ActiveMonster.Number] = ActiveMonster.Name;
            }

            return DicName;
        }
    }
}
