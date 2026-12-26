using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Content;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class Bot
    {
        public string Name;
        public string Profile;
        public PlayerCharacter Character;
        public Dictionary<string, CardBook> DicOwnedBook;
        public CardBook ActiveBook;

        public Bot(string Name, PlayerCharacter Character, Dictionary<string, CardBook> DicOwnedBook)
        {
            this.Name = Name;
            Profile = string.Empty;
            this.Character = Character;
            this.DicOwnedBook = DicOwnedBook;

            foreach (CardBook OwnedBook in DicOwnedBook.Values)
            {
                ActiveBook = OwnedBook;
                break;
            }
        }

        public Bot(BinaryReader BR, ContentManager Content, Dictionary<string, BaseSkillRequirement> DicRequirement, Dictionary<string, BaseEffect> DicEffect, Dictionary<string,
            AutomaticSkillTargetType> DicAutomaticSkillTarget, Dictionary<string, ManualSkillTarget> DicManualSkillTarget)
        {
            Name = BR.ReadString();
            Profile = BR.ReadString();
            Character = new PlayerCharacter(BR.ReadString(), Content, DicRequirement, DicEffect, DicAutomaticSkillTarget, DicManualSkillTarget);
            Character.PlayerCharacterAIParameter = new PlayerCharacterAIParameters(BR);
            string ActiveBookName = BR.ReadString();

            int DicOwnedBookCount = BR.ReadInt32();
            DicOwnedBook = new Dictionary<string, CardBook>(DicOwnedBookCount);
            for (int B = 0; B < DicOwnedBookCount; ++B)
            {
                string BookName = BR.ReadString();
                string BookModel = BR.ReadString();
                string BookProfile = BR.ReadString();
                DateTime LastModification = new DateTime(BR.ReadInt64());
                CardBook LoadedBook = new CardBook(BR, MemoryOptions.GetProfileCardContent(Content), DicRequirement, DicEffect, DicAutomaticSkillTarget, DicManualSkillTarget);

                LoadedBook.BookName = BookName;
                LoadedBook.BookModel = BookModel;
                LoadedBook.Profile = BookProfile;
                LoadedBook.LastModification = LastModification;

                DicOwnedBook.Add(BookName, LoadedBook);
            }

            ActiveBook = DicOwnedBook[ActiveBookName];
        }

        public Bot(Bot Clone, string Name, Dictionary<string, BaseSkillRequirement> DicRequirement, Dictionary<string, BaseEffect> DicEffect, Dictionary<string,
            AutomaticSkillTargetType> DicAutomaticSkillTarget, Dictionary<string, ManualSkillTarget> DicManualSkillTarget)
        {
            this.Name = Name;
            Profile = Clone.Profile;
            Character = new PlayerCharacter(Clone.Character);

            DicOwnedBook = new Dictionary<string, CardBook>(Clone.DicOwnedBook.Count);
            foreach (CardBook SourceBook in Clone.DicOwnedBook.Values)
            {
                CardBook BookCopy = new CardBook(SourceBook, SourceBook.BookName, DicRequirement, DicEffect, DicAutomaticSkillTarget, DicManualSkillTarget);
                BookCopy.LastModification = SourceBook.LastModification;
                BookCopy.Wins = SourceBook.Wins;
                BookCopy.GamesPlayed = SourceBook.GamesPlayed;
                DicOwnedBook.Add(BookCopy.BookName, BookCopy);

                if (SourceBook == Clone.ActiveBook)
                {
                    ActiveBook = BookCopy;
                }
            }
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(Name);
            BW.Write(Profile);
            BW.Write(Character.CharacterPath);
            Character.PlayerCharacterAIParameter.Save(BW);
            BW.Write(ActiveBook.BookName);

            BW.Write(DicOwnedBook.Count);
            foreach (CardBook OwnedBook in DicOwnedBook.Values)
            {
                BW.Write(OwnedBook.BookName);
                BW.Write(OwnedBook.BookModel);
                BW.Write(OwnedBook.Profile);
                BW.Write(OwnedBook.LastModification.Ticks);
                OwnedBook.SaveGlobalBook(BW);
            }
        }

        public void ApplyEdits(Bot EditedCopy)
        {
            Character = EditedCopy.Character;
            DicOwnedBook = EditedCopy.DicOwnedBook;
            ActiveBook = EditedCopy.ActiveBook;
        }

        public void ChangeCharacter(PlayerCharacter NewCharacter)
        {
            PlayerCharacterAIParameters CurrentParameters = Character.PlayerCharacterAIParameter;
            Character = new PlayerCharacter(NewCharacter);
            Character.PlayerCharacterAIParameter = CurrentParameters;
        }

        public void AddBook(CardBook BookToAdd)
        {
            DicOwnedBook.Add(BookToAdd.BookName, BookToAdd);
        }

        public void RemoveBook(CardBook RemovedBook)
        {
            DicOwnedBook.Remove(RemovedBook.BookName);
            if (ActiveBook != RemovedBook)
            {
                return;
            }

            foreach (CardBook OwnedBook in DicOwnedBook.Values)
            {
                ActiveBook = OwnedBook;
                break;
            }
        }

        public void RenameBook(CardBook RenamedBook, string NewBookName)
        {
            DicOwnedBook.Remove(RenamedBook.BookName);
            RenamedBook.BookName = NewBookName;
            RenamedBook.LastModification = DateTime.Now;
            DicOwnedBook.Add(NewBookName, RenamedBook);
        }

        public List<string> GetUsedBookNames(CardBook IgnoredBook)
        {
            List<string> ListUsedBookName = new List<string>(DicOwnedBook.Count);
            foreach (CardBook OwnedBook in DicOwnedBook.Values)
            {
                if (OwnedBook != IgnoredBook)
                {
                    ListUsedBookName.Add(OwnedBook.BookName);
                }
            }

            return ListUsedBookName;
        }

        public string GetUnusedBookName(string BaseName, int FirstNumber)
        {
            int BookNumber = FirstNumber;
            while (DicOwnedBook.ContainsKey(BaseName + " " + BookNumber))
            {
                ++BookNumber;
            }

            return BaseName + " " + BookNumber;
        }
    }
}
