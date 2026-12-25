using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the rules of a world give every character from a level on, such as a bonus to its saving throws.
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
    }
}
