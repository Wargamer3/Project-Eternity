using System;
using System.Collections.Generic;
using System.IO;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.GameScreens.BattleMapScreen;
using ProjectEternity.GameScreens.SorcererStreetScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// Someone a new game can start as: who walks the world, their piece on the boards, their first book and the world they start in.
    /// </summary>
    public sealed class StartingSorcerer
    {
        private const string FolderPath = "Content/Sorcerer Sim/Starting Sorcerers";
        private const string FileExtension = ".ini";
        // Life Sim looks for a character from the folder of its own characters. The bodies of this game stay in its own content.
        private const string BodiesPathFromCharacters = "../../Sorcerer Sim/Characters/";
        private const string SorcererHeader = "Sorcerer";
        private const string CardsHeader = "Cards";

        public readonly string Name;
        // A character of Content/Sorcerer Sim/Characters, relative to Content/Life Sim/Characters.
        public readonly string BodyTemplate;
        // A character of Content/Sorcerer Street/Characters.
        public readonly string PiecePath;
        // A folder of Content/Sorcerer Sim/Worlds.
        public readonly string WorldName;
        private readonly IniFile IniStart;

        public StartingSorcerer(string Name)
        {
            this.Name = Name;
            IniStart = IniFile.ReadFromFile(FolderPath + "/" + Name + FileExtension);
            BodyTemplate = BodiesPathFromCharacters + IniStart.ReadField(SorcererHeader, "Body");
            PiecePath = IniStart.ReadField(SorcererHeader, "Piece");
            WorldName = IniStart.ReadField(SorcererHeader, "World");
        }

        public static List<string> GetNames()
        {
            List<string> ListName = new List<string>();
            foreach (string StartPath in Directory.GetFiles(ContentPaths.GetReadPath(FolderPath), "*" + FileExtension))
            {
                ListName.Add(Path.GetFileNameWithoutExtension(StartPath));
            }

            ListName.Sort(StringComparer.OrdinalIgnoreCase);
            return ListName;
        }

        public CardPile CreateBook()
        {
            CardPile FirstBook = new CardPile();
            foreach (KeyValuePair<string, string> CopyCountByCardPath in IniStart.ReadHeader(CardsHeader))
            {
                Card StarterCard = Card.LoadCard(CopyCountByCardPath.Key, null, PlayerManager.DicRequirement, PlayerManager.DicEffect, PlayerManager.DicAutomaticSkillTarget, PlayerManager.DicManualSkillTarget);
                FirstBook.AddCopies(StarterCard.CardType, StarterCard.Path, int.Parse(CopyCountByCardPath.Value));
            }

            return FirstBook;
        }
    }
}
