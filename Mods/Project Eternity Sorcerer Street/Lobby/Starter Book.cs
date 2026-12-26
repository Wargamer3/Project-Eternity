using System;
using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class StarterBook
    {
        private const string FolderPath = "Content/Sorcerer Street/Starter Books";

        public readonly string Name;
        public readonly List<CardInfo> ListCard;

        public StarterBook(string Name)
        {
            this.Name = Name;
            ListCard = new List<CardInfo>();

            IniFile IniStarterBook = IniFile.ReadFromFile(FolderPath + "/" + Name + ".ini");
            foreach (string CardKey in IniStarterBook.ReadAllKeys())
            {
                string CardPath = IniStarterBook.ReadField(CardKey, "Path");
                byte CardQuantity = byte.Parse(IniStarterBook.ReadField(CardKey, "Quantity"));
                Card StarterCard = Card.LoadCard(CardPath, MemoryOptions.GetProfileCardContent(GameScreen.ContentFallback), PlayerManager.DicRequirement, PlayerManager.DicEffect, PlayerManager.DicAutomaticSkillTarget, PlayerManager.DicManualSkillTarget);

                ListCard.Add(new CardInfo(StarterCard, CardQuantity));
            }
        }

        public static List<string> GetNames()
        {
            List<string> ListName = new List<string>();
            foreach (string StarterBookFile in Directory.GetFiles(ContentPaths.GetReadPath(FolderPath), "*.ini", SearchOption.TopDirectoryOnly))
            {
                ListName.Add(Path.GetFileNameWithoutExtension(StarterBookFile));
            }

            ListName.Sort(StringComparer.OrdinalIgnoreCase);
            return ListName;
        }

        public CardBook CreateBook(string BookName)
        {
            CardBook NewBook = new CardBook(BookName);
            NewBook.LastModification = DateTime.Now;
            NewBook.Category = ListCard[0].Card.Category;
            foreach (CardInfo StarterCard in ListCard)
            {
                Card BookCard = StarterCard.Card.Copy(PlayerManager.DicRequirement, PlayerManager.DicEffect, PlayerManager.DicAutomaticSkillTarget, PlayerManager.DicManualSkillTarget);
                NewBook.AddCard(new CardInfo(BookCard, StarterCard.QuantityOwned));
            }

            return NewBook;
        }
    }
}
