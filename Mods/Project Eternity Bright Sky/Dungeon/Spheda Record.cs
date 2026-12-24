using System.IO;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// SPHIDA_PLAYER_DATA: one player's nine holes. A place without a name is empty.
    /// </summary>
    public class SphedaRecord
    {
        public readonly string Name;
        public readonly int TotalScore;
        public readonly int[] ArrayScore;

        public SphedaRecord()
            : this(string.Empty, 0, new int[SphedaTour.HoleCount])
        {
        }

        public SphedaRecord(string Name, int TotalScore, int[] ArraySourceScore)
        {
            this.Name = Name;
            this.TotalScore = TotalScore;
            ArrayScore = new int[SphedaTour.HoleCount];
            ArraySourceScore.CopyTo(ArrayScore, 0);
        }

        public SphedaRecord(BinaryReader BR)
        {
            Name = BR.ReadString();
            TotalScore = BR.ReadInt32();
            ArrayScore = new int[SphedaTour.HoleCount];
            for (int H = 0; H < SphedaTour.HoleCount; ++H)
            {
                ArrayScore[H] = BR.ReadInt32();
            }
        }

        public bool IsEmpty
        {
            get
            {
                return Name == string.Empty;
            }
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(Name);
            BW.Write(TotalScore);
            foreach (int HoleScore in ArrayScore)
            {
                BW.Write(HoleScore);
            }
        }
    }
}
