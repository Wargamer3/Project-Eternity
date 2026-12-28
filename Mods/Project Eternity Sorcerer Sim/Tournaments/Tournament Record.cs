using System.IO;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// How far a sorcerer went in one tournament.
    /// </summary>
    public sealed class TournamentRecord
    {
        // They paid, and neither lost nor won since.
        public bool IsEntered;
        public int WonRoundCount;
        // How many times they won the whole tournament.
        public int TitleCount;
        // The next tournament starts once the sorcerer lived this many hours of the world.
        public double NextPlayedHours;

        public TournamentRecord()
        {
        }

        public TournamentRecord(BinaryReader BR)
        {
            IsEntered = BR.ReadBoolean();
            WonRoundCount = BR.ReadInt32();
            TitleCount = BR.ReadInt32();
            NextPlayedHours = BR.ReadDouble();
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(IsEntered);
            BW.Write(WonRoundCount);
            BW.Write(TitleCount);
            BW.Write(NextPlayedHours);
        }

        // The way they were in this one is over, whether they won it or lost.
        public void EndTournament(double FirstPlayedHours)
        {
            IsEntered = false;
            WonRoundCount = 0;
            NextPlayedHours = FirstPlayedHours;
        }
    }
}
