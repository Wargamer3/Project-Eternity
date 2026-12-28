using System;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// Matches to win one after the other for a prize. Read from Content/Sorcerer Sim/Tournaments.
    /// </summary>
    public sealed class Tournament
    {
        private const string FolderPath = "Content/Sorcerer Sim/Tournaments/";
        private const string FileExtension = ".ini";
        private const string TournamentHeader = "Tournament";
        private const string RoundHeaderStart = "Round ";
        private const string PrizeCardsHeader = "Prize Cards";

        // The name of the file, for the save of the sorcerer.
        public readonly string FileName;
        public readonly string Name;
        public readonly CepterRank.Ranks NeededRank;
        public readonly uint Fee;
        public readonly uint PrizeMoney;
        // The hours of the world between two tournaments.
        public readonly double ReturnHours;
        public readonly List<TournamentRound> ListRound;
        // The winner takes one of them. Relative to Content/Sorcerer Street, without their extensions.
        public readonly List<string> ListPrizeCardPath;

        public Tournament(string FileName)
        {
            this.FileName = FileName;
            IniFile IniTournament = IniFile.ReadFromFile(FolderPath + FileName + FileExtension);
            Name = IniTournament.ReadField(TournamentHeader, "Name");
            NeededRank = Enum.Parse<CepterRank.Ranks>(IniTournament.ReadField(TournamentHeader, "Rank"));
            Fee = uint.Parse(IniTournament.ReadField(TournamentHeader, "Fee"));
            PrizeMoney = uint.Parse(IniTournament.ReadField(TournamentHeader, "Prize Money"));
            ReturnHours = int.Parse(IniTournament.ReadField(TournamentHeader, "Return Hours"));
            ListRound = new List<TournamentRound>();
            foreach (string Header in IniTournament.ReadAllKeys())
            {
                if (Header.StartsWith(RoundHeaderStart, StringComparison.Ordinal))
                {
                    ListRound.Add(new TournamentRound(IniTournament, Header));
                }
            }

            ListPrizeCardPath = new List<string>();
            foreach (KeyValuePair<string, string> PrizeCard in IniTournament.ReadHeader(PrizeCardsHeader))
            {
                ListPrizeCardPath.Add(PrizeCard.Value);
            }
        }
    }
}
