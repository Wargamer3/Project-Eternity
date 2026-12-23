using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class CardFolder
    {
        public readonly string Name;
        public readonly Dictionary<string, CardFolder> DicFolderByName;
        public readonly List<CardFolder> ListFolder;//Share the same folders as the dictionary, sorted by name
        public readonly List<CardInfo> ListCard;//Also contains the cards of every subfolder

        public CardFolder(string Name)
        {
            this.Name = Name;

            DicFolderByName = new Dictionary<string, CardFolder>();
            ListFolder = new List<CardFolder>();
            ListCard = new List<CardInfo>();
        }

        public void AddCardToSeriesFolder(CardInfo AddedCard)
        {
            AddCard(AddedCard);

            CardFolder SeriesFolder = this;
            if (AddedCard.Card.Category.Length > 0)
            {
                SeriesFolder = GetOrAddFolder(AddedCard.Card.Category);
                SeriesFolder.AddCard(AddedCard);
            }

            SeriesFolder.AddCardToTagFolders(AddedCard);
        }

        private void AddCardToTagFolders(CardInfo AddedCard)
        {
            string[] ArrayTag = AddedCard.Card.Tags.Split(new[] { ", " }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string ActiveTag in ArrayTag)
            {
                CardFolder TagFolder = this;
                string[] ArraySubfolderName = ActiveTag.Split(new[] { "/" }, StringSplitOptions.RemoveEmptyEntries);
                foreach (string SubfolderName in ArraySubfolderName)
                {
                    TagFolder = TagFolder.GetOrAddFolder(SubfolderName);
                    TagFolder.AddCard(AddedCard);
                }
            }
        }

        private void AddCard(CardInfo AddedCard)
        {
            if (!ListCard.Contains(AddedCard))
            {
                ListCard.Add(AddedCard);
            }
        }

        private CardFolder GetOrAddFolder(string FolderName)
        {
            CardFolder Folder;
            if (!DicFolderByName.TryGetValue(FolderName, out Folder))
            {
                Folder = new CardFolder(FolderName);
                DicFolderByName.Add(FolderName, Folder);

                int FolderIndex = 0;
                while (FolderIndex < ListFolder.Count && string.CompareOrdinal(ListFolder[FolderIndex].Name, FolderName) < 0)
                {
                    ++FolderIndex;
                }

                ListFolder.Insert(FolderIndex, Folder);
            }

            return Folder;
        }
    }
}
