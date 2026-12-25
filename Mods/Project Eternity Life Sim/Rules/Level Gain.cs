using System.Collections.Generic;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a character gains from a level on, such as a bonus to its saving throws: by the rules of the world, as every other character, or on its own.
    public sealed class LevelGain
    {
        public int Level;
        public UnlcokableItemType Gain;

        public LevelGain(int Level, UnlcokableItemType Gain)
        {
            this.Level = Level;
            this.Gain = Gain;
        }

        public LevelGain(BinaryReader BR)
        {
            Level = BR.ReadInt32();
            string GainTypeName = BR.ReadString();
            Gain = LifeSimCharacterParams.DicUnlockableItemTypeByName[GainTypeName].LoadCopy(BR);
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(Level);
            Gain.Write(BW);
        }

        public static void ReadList(BinaryReader BR, List<LevelGain> ListLevelGain)
        {
            int LevelGainCount = BR.ReadInt32();
            for (int G = 0; G < LevelGainCount; G++)
            {
                ListLevelGain.Add(new LevelGain(BR));
            }
        }

        public static void WriteList(BinaryWriter BW, List<LevelGain> ListLevelGain)
        {
            BW.Write(ListLevelGain.Count);
            foreach (LevelGain WrittenGain in ListLevelGain)
            {
                WrittenGain.Write(BW);
            }
        }
    }
}
