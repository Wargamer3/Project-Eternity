using System;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// One match of a tournament: against whom, and on which board.
    /// </summary>
    public sealed class TournamentRound
    {
        private const string BookFieldStart = "Book ";

        public readonly string OpponentName;
        // Relative to Content/Sorcerer Street/Shop Sprites/Characters.
        public readonly string PicturePath;
        // Relative to the folder of the boards, without its extension.
        public readonly string BoardPath;
        // What they say before the match.
        public readonly string Words;
        // Characters of Content/Sorcerer Street/Story AI, each with a book and a strategy.
        private readonly List<string> ListBookPath;

        public TournamentRound(IniFile IniTournament, string Header)
        {
            OpponentName = IniTournament.ReadField(Header, "Opponent");
            PicturePath = IniTournament.ReadField(Header, "Picture");
            BoardPath = IniTournament.ReadField(Header, "Board");
            Words = IniTournament.ReadField(Header, "Words");
            ListBookPath = new List<string>();
            foreach (KeyValuePair<string, string> RoundField in IniTournament.ReadHeader(Header))
            {
                if (RoundField.Key.StartsWith(BookFieldStart, StringComparison.Ordinal))
                {
                    ListBookPath.Add(RoundField.Value);
                }
            }
        }

        // They bring their next book against someone who already won the tournament, and keep the last one.
        public string GetBookPath(int TitleCount)
        {
            if (TitleCount < ListBookPath.Count)
            {
                return ListBookPath[TitleCount];
            }

            return ListBookPath[ListBookPath.Count - 1];
        }
    }
}
