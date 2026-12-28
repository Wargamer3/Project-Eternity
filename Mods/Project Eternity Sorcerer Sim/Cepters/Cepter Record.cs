using System.IO;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// What happened between a sorcerer and one Cepter of the world.
    /// </summary>
    public sealed class CepterRecord
    {
        // How many times the sorcerer beat them.
        public int DefeatCount;
        // The hours of the world before they are back. They are there at 0.
        public double AwayHours;

        public CepterRecord()
        {
        }

        public CepterRecord(BinaryReader BR)
        {
            DefeatCount = BR.ReadInt32();
            AwayHours = BR.ReadDouble();
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(DefeatCount);
            BW.Write(AwayHours);
        }
    }
}
