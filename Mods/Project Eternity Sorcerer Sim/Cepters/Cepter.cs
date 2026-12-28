using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// Another sorcerer who walks through a world and plays for a stake: their body, their books from the weakest to the strongest, and what they say. Read from Content/Sorcerer Sim/Cepters.
    /// </summary>
    public sealed class Cepter
    {
        private const string FolderPath = "Content/Sorcerer Sim/Cepters/";
        private const string FileExtension = ".ini";
        private const string CepterHeader = "Cepter";
        private const string BooksHeader = "Books";
        private const string WordsHeader = "Words";

        // The name of the file, for the save of the sorcerer.
        public readonly string FileName;
        public readonly string Name;
        // Relative to Content/Life Sim/Characters.
        public readonly string BodyTemplate;
        // Relative to the folder of the boards, without its extension.
        public readonly string BoardPath;
        public readonly uint Stake;
        // The hours of the world before they are back from a defeat.
        public readonly double ReturnHours;
        // They come to the sorcerers they see, instead of waiting for them.
        public readonly bool ComesFirst;
        public readonly string Greeting;
        public readonly string Offer;
        public readonly string BeatenWords;
        public readonly string WinnerWords;
        public readonly string ForfeitWords;
        // Characters of Content/Sorcerer Street/Story AI, each with a book and a strategy.
        private readonly List<string> ListBookPath;

        public Cepter(string FileName)
        {
            this.FileName = FileName;
            IniFile IniCepter = IniFile.ReadFromFile(FolderPath + FileName + FileExtension);
            Name = IniCepter.ReadField(CepterHeader, "Name");
            BodyTemplate = StartingSorcerer.BodiesPathFromCharacters + IniCepter.ReadField(CepterHeader, "Body");
            BoardPath = IniCepter.ReadField(CepterHeader, "Board");
            Stake = uint.Parse(IniCepter.ReadField(CepterHeader, "Stake"));
            ReturnHours = int.Parse(IniCepter.ReadField(CepterHeader, "Return Hours"));
            ComesFirst = bool.Parse(IniCepter.ReadField(CepterHeader, "Comes First"));
            Greeting = IniCepter.ReadField(WordsHeader, "Greeting");
            Offer = IniCepter.ReadField(WordsHeader, "Offer");
            BeatenWords = IniCepter.ReadField(WordsHeader, "Beaten");
            WinnerWords = IniCepter.ReadField(WordsHeader, "Winner");
            ForfeitWords = IniCepter.ReadField(WordsHeader, "Forfeit");
            ListBookPath = new List<string>();
            foreach (KeyValuePair<string, string> BookPathByRank in IniCepter.ReadHeader(BooksHeader))
            {
                ListBookPath.Add(BookPathByRank.Value);
            }
        }

        // They come back from each defeat with their next book, and keep the last one.
        public string GetBookPath(int DefeatCount)
        {
            if (DefeatCount < ListBookPath.Count)
            {
                return ListBookPath[DefeatCount];
            }

            return ListBookPath[ListBookPath.Count - 1];
        }
    }
}
