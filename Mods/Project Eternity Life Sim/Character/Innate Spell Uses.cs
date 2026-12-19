using System;
using System.IO;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How many times the character cast each of its innate spells since its daily preparations.
    public sealed class InnateSpellUses
    {
        private readonly Dictionary<string, int> DicUseCountBySpellPath;

        public InnateSpellUses()
        {
            DicUseCountBySpellPath = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        }

        public int GetUseCount(string SpellPath)
        {
            int UseCount;
            DicUseCountBySpellPath.TryGetValue(SpellPath, out UseCount);
            return UseCount;
        }

        public void Use(string SpellPath)
        {
            DicUseCountBySpellPath[SpellPath] = GetUseCount(SpellPath) + 1;
        }

        // Daily preparations: every innate spell can be cast again.
        public void Refresh()
        {
            DicUseCountBySpellPath.Clear();
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(DicUseCountBySpellPath.Count);
            foreach (KeyValuePair<string, int> SpellUseCount in DicUseCountBySpellPath)
            {
                BW.Write(SpellUseCount.Key);
                BW.Write(SpellUseCount.Value);
            }
        }

        public void Read(BinaryReader BR)
        {
            DicUseCountBySpellPath.Clear();
            int SpellCount = BR.ReadInt32();
            for (int S = 0; S < SpellCount; S++)
            {
                string SpellPath = BR.ReadString();
                DicUseCountBySpellPath.Add(SpellPath, BR.ReadInt32());
            }
        }
    }
}
