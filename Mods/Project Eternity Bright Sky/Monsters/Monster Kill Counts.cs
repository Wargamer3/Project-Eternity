using System;
using System.Collections.Generic;
using System.IO;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// How many monsters of each number the party defeated (CMonsterBook).
    /// </summary>
    public class MonsterKillCounts
    {
        private const int HighestCount = 60000;

        private readonly Dictionary<int, int> DicCountByNumber;

        public MonsterKillCounts()
        {
            DicCountByNumber = new Dictionary<int, int>();
        }

        public void Add(int MonsterNumber)
        {
            DicCountByNumber[MonsterNumber] = Math.Min(HighestCount, GetCount(MonsterNumber) + 1);
        }

        public int GetCount(int MonsterNumber)
        {
            int Count;
            if (DicCountByNumber.TryGetValue(MonsterNumber, out Count))
            {
                return Count;
            }

            return 0;
        }

        public List<int> GetMonsterNumbers()
        {
            return new List<int>(DicCountByNumber.Keys);
        }

        public void Save(BinaryWriter BW)
        {
            BrightSky2SaveData.WriteValues(BW, DicCountByNumber);
        }

        public void Load(BinaryReader BR)
        {
            BrightSky2SaveData.ReadValues(BR, DicCountByNumber);
        }
    }
}
