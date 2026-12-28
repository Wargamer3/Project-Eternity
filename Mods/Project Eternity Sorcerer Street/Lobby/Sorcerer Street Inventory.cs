using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Content;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;
using ProjectEternity.Core.Online;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class BookInventoryContainer
    {
        public Dictionary<string, BookInventoryContainer> DicFolder;
        public List<BookInventoryContainer> ListFolder;//Share the same folders as the dictionnary
        public List<CardBook> ListBook;
        public CardBook IconUnit;

        public string Name;

        public BookInventoryContainer(string Name)
        {
            this.Name = Name;

            DicFolder = new Dictionary<string, BookInventoryContainer>();
            ListFolder = new List<BookInventoryContainer>();
            ListBook = new List<CardBook>();
            IconUnit = null;
        }

        public void AddBook(CardBook UnitToAdd)
        {
            if (ListBook.Count == 0)
            {
                IconUnit = UnitToAdd;
            }

            if (!ListBook.Contains(UnitToAdd))
            {
                ListBook.Add(UnitToAdd);
            }
        }

        public void RemoveBook(CardBook RemovedBook)
        {
            ListBook.Remove(RemovedBook);
            if (IconUnit == RemovedBook)
            {
                IconUnit = null;
                if (ListBook.Count > 0)
                {
                    IconUnit = ListBook[0];
                }
            }

            foreach (BookInventoryContainer ActiveFolder in ListFolder)
            {
                ActiveFolder.RemoveBook(RemovedBook);
            }
        }

        public void ReplaceBook(CardBook ReplacedBook, CardBook NewBook)
        {
            int BookIndex = ListBook.IndexOf(ReplacedBook);
            if (BookIndex >= 0)
            {
                ListBook[BookIndex] = NewBook;
            }

            if (IconUnit == ReplacedBook)
            {
                IconUnit = NewBook;
            }

            foreach (BookInventoryContainer ActiveFolder in ListFolder)
            {
                ActiveFolder.ReplaceBook(ReplacedBook, NewBook);
            }
        }
    }

    public class CharacterInventoryContainer
    {
        public Dictionary<string, CharacterInventoryContainer> DicFolder;
        public List<CharacterInventoryContainer> ListFolder;//Share the same folders as the dictionnary
        public List<PlayerCharacterInfo> ListCharacter;
        public PlayerCharacter IconUnit;

        public string Name;

        public CharacterInventoryContainer(string Name)
        {
            this.Name = Name;

            DicFolder = new Dictionary<string, CharacterInventoryContainer>();
            ListFolder = new List<CharacterInventoryContainer>();
            ListCharacter = new List<PlayerCharacterInfo>();
            IconUnit = null;
        }

        public void AddCharacter(PlayerCharacterInfo CharacterToAdd)
        {
            if (ListCharacter.Count == 0)
            {
                IconUnit = CharacterToAdd.Character;
            }

            if (!ListCharacter.Contains(CharacterToAdd))
            {
                ListCharacter.Add(CharacterToAdd);
            }
        }
    }

    public class SorcererStreetInventory
    {
        public CardBook GlobalBook;//Just using a regular Book to store player owned cards;
        public const int MaximumRaisingPartQuantity = 99;

        public List<RaisedCreature> ListRaisedCreature;//Their cards are in GlobalBook.
        public Dictionary<string, int> DicRaisingPartQuantityByPath;
        public Dictionary<string, CardSkinInfo> DicOwnedCardSkin;//Skins for Character the player doesn't have yet. UnitTypeAndPath + SkinTypeAndPath
        public Dictionary<string, CardAltInfo> DicOwnedCardAlt;//Alts for Character the player doesn't have yet. UnitTypeAndPath + SkinTypeAndPath

        public BookInventoryContainer RootBookContainer;
        public CharacterInventoryContainer RootCharacterContainer;

        public Dictionary<string, CardBookInfo> DicOwnedBook;
        public Dictionary<string, CardBookSkinInfo> DicOwnedBookSkin;//Skins for Character the player doesn't have yet. UnitTypeAndPath + SkinTypeAndPath
        public Dictionary<string, CardBookSkinInfo> DicOwnedBookAlt;//Alts for Character the player doesn't have yet. UnitTypeAndPath + SkinTypeAndPath
        public Dictionary<string, PlayerCharacterInfo> DicOwnedCharacter;
        public Dictionary<string, PlayerCharacterSkin> DicOwnedCharacterSkin;//Skins for Character the player doesn't have yet. UnitTypeAndPath + SkinTypeAndPath
        public Dictionary<string, PlayerCharacterSkin> DicOwnedCharacterAlt;//Alts for Character the player doesn't have yet. UnitTypeAndPath + SkinTypeAndPath
        public Dictionary<string, MissionInfo> DicOwnedMission;
        public Dictionary<string, Bot> DicOwnedBot;
        public List<string> ListStoryAnswer;

        public PlayerCharacterInfo Character;
        public byte ActiveSkinIndex;
        public CardBook ActiveBook;
        public byte MatchesWithoutNewCard;

        public SorcererStreetInventory()
        {
            RootBookContainer = new BookInventoryContainer("ALL");
            RootCharacterContainer = new CharacterInventoryContainer("ALL");

            GlobalBook = ActiveBook = new CardBook("Global");
            ListRaisedCreature = new List<RaisedCreature>();
            DicRaisingPartQuantityByPath = new Dictionary<string, int>();

            DicOwnedBook = new Dictionary<string, CardBookInfo>();
            DicOwnedCharacter = new Dictionary<string, PlayerCharacterInfo>();
            DicOwnedMission = new Dictionary<string, MissionInfo>();
            DicOwnedBot = new Dictionary<string, Bot>();
            ListStoryAnswer = new List<string>();
        }

        public void Load(BinaryReader BR, ContentManager Content, Dictionary<string, BaseSkillRequirement> DicRequirement, Dictionary<string, BaseEffect> DicEffect, Dictionary<string,
            AutomaticSkillTargetType> DicAutomaticSkillTarget, Dictionary<string, ManualSkillTarget> DicManualSkillTarget)
        {
            RootBookContainer = new BookInventoryContainer("ALL");
            RootCharacterContainer = new CharacterInventoryContainer("ALL");

            // The books need the cards of these creatures.
            LoadRaisedCreatures(BR, DicRequirement, DicEffect, DicAutomaticSkillTarget, DicManualSkillTarget);

            GlobalBook = new CardBook(BR, MemoryOptions.GetProfileCardContent(Content), DicRequirement, DicEffect, DicAutomaticSkillTarget, DicManualSkillTarget);

            string ActiveBookName = BR.ReadString();

            string CharacterPath = BR.ReadString();
            ActiveSkinIndex = BR.ReadByte();

            int ListBookCount = BR.ReadInt32();
            DicOwnedBook = new Dictionary<string, CardBookInfo>(ListBookCount);
            for (int B = 0; B < ListBookCount; ++B)
            {
                CardBook LoadedBook = new CardBook(BR, GlobalBook, DicRequirement, DicEffect, DicAutomaticSkillTarget, DicManualSkillTarget);

                AddBook(LoadedBook);

                if (LoadedBook.BookName == ActiveBookName)
                {
                    ActiveBook = LoadedBook;
                }
            }

            int DicOwnedCharacterCount = BR.ReadInt32();
            DicOwnedCharacter = new Dictionary<string, PlayerCharacterInfo>(DicOwnedCharacterCount);
            for (int C = 0; C < DicOwnedCharacterCount; ++C)
            {
                string CharacterFullName = BR.ReadString();

                bool IsEquipped = CharacterPath == CharacterFullName;
                PlayerCharacterInfo LoadedCharacter = new PlayerCharacterInfo(new PlayerCharacter(CharacterFullName, Content, DicRequirement, DicEffect, DicAutomaticSkillTarget, DicManualSkillTarget, IsEquipped));

                DicOwnedCharacter.Add(CharacterFullName, LoadedCharacter);
                AddCharacter(LoadedCharacter);

                if (IsEquipped)
                {
                    Character = LoadedCharacter;
                }
            }

            int ListOwnedMissionCount = BR.ReadInt32();
            DicOwnedMission = new Dictionary<string, MissionInfo>(ListOwnedMissionCount);
            for (int C = 0; C < ListOwnedMissionCount; ++C)
            {
                string MissionPath = BR.ReadString();
                byte QuantityOwned = BR.ReadByte();

                MissionInfo LoadedMission = new MissionInfo(MissionPath, QuantityOwned);

                DicOwnedMission.Add(MissionPath, LoadedMission);
            }

            int ListOwnedBotCount = BR.ReadInt32();
            DicOwnedBot = new Dictionary<string, Bot>(ListOwnedBotCount);
            for (int C = 0; C < ListOwnedBotCount; ++C)
            {
                Bot LoadedBot = new Bot(BR, Content, DicRequirement, DicEffect, DicAutomaticSkillTarget, DicManualSkillTarget);
                DicOwnedBot.Add(LoadedBot.Name, LoadedBot);
            }

            MatchesWithoutNewCard = BR.ReadByte();

            int ListStoryAnswerCount = BR.ReadInt32();
            ListStoryAnswer = new List<string>(ListStoryAnswerCount);
            for (int A = 0; A < ListStoryAnswerCount; ++A)
            {
                ListStoryAnswer.Add(BR.ReadString());
            }
        }

        private void LoadRaisedCreatures(BinaryReader BR, Dictionary<string, BaseSkillRequirement> DicRequirement, Dictionary<string, BaseEffect> DicEffect, Dictionary<string,
            AutomaticSkillTargetType> DicAutomaticSkillTarget, Dictionary<string, ManualSkillTarget> DicManualSkillTarget)
        {
            int RaisedCreatureCount = BR.ReadInt32();
            ListRaisedCreature = new List<RaisedCreature>(RaisedCreatureCount);
            for (int R = 0; R < RaisedCreatureCount; ++R)
            {
                RaisedCreature LoadedCreature = new RaisedCreature(BR, DicRequirement, DicEffect, DicAutomaticSkillTarget, DicManualSkillTarget);
                ListRaisedCreature.Add(LoadedCreature);
                Card.SetRaisedCreatureCard(LoadedCreature.CreateCard(null, DicRequirement, DicEffect, DicAutomaticSkillTarget, DicManualSkillTarget));
            }

            int PartCount = BR.ReadInt32();
            DicRaisingPartQuantityByPath = new Dictionary<string, int>(PartCount);
            for (int P = 0; P < PartCount; ++P)
            {
                string PartPath = BR.ReadString();
                DicRaisingPartQuantityByPath.Add(PartPath, BR.ReadInt32());
            }
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(ListRaisedCreature.Count);
            foreach (RaisedCreature SavedCreature in ListRaisedCreature)
            {
                SavedCreature.Save(BW);
            }

            BW.Write(DicRaisingPartQuantityByPath.Count);
            foreach (KeyValuePair<string, int> OwnedPart in DicRaisingPartQuantityByPath)
            {
                BW.Write(OwnedPart.Key);
                BW.Write(OwnedPart.Value);
            }

            GlobalBook.SaveGlobalBook(BW);
            BW.Write(ActiveBook.BookName);

            BW.Write(Character.Character.CharacterPath);
            BW.Write(ActiveSkinIndex);

            BW.Write(DicOwnedBook.Count);
            foreach (CardBookInfo ActiveBook in DicOwnedBook.Values)
            {
                ActiveBook.Book.Save(BW);
            }

            BW.Write(DicOwnedCharacter.Count);
            foreach (PlayerCharacterInfo ActiveCharacter in DicOwnedCharacter.Values)
            {
                BW.Write(ActiveCharacter.Character.CharacterPath);
            }

            BW.Write(DicOwnedMission.Count);
            foreach (MissionInfo ActiveMission in DicOwnedMission.Values)
            {
                BW.Write(ActiveMission.MapPath);
                BW.Write(ActiveMission.QuantityOwned);
            }

            BW.Write(DicOwnedBot.Count);
            foreach (Bot OwnedBot in DicOwnedBot.Values)
            {
                OwnedBot.Save(BW);
            }

            BW.Write(MatchesWithoutNewCard);

            BW.Write(ListStoryAnswer.Count);
            foreach (string StoryAnswer in ListStoryAnswer)
            {
                BW.Write(StoryAnswer);
            }
        }

        public void AddRaisedCreature(RaisedCreature NewCreature, Dictionary<string, BaseSkillRequirement> DicRequirement, Dictionary<string, BaseEffect> DicEffect, Dictionary<string,
            AutomaticSkillTargetType> DicAutomaticSkillTarget, Dictionary<string, ManualSkillTarget> DicManualSkillTarget)
        {
            CreatureCard NewCard = NewCreature.CreateCard(null, DicRequirement, DicEffect, DicAutomaticSkillTarget, DicManualSkillTarget);
            Card.SetRaisedCreatureCard(NewCard);
            ListRaisedCreature.Add(NewCreature);
            GlobalBook.AddCopies(NewCard, 1);
        }

        /// <summary>
        /// The card of a raised creature is the same one in all the books, it follows the changes of the creature.
        /// </summary>
        public void UpdateRaisedCreatureCard(RaisedCreature ChangedCreature, Dictionary<string, BaseSkillRequirement> DicRequirement, Dictionary<string, BaseEffect> DicEffect, Dictionary<string,
            AutomaticSkillTargetType> DicAutomaticSkillTarget, Dictionary<string, ManualSkillTarget> DicManualSkillTarget)
        {
            CreatureCard NewCard = ChangedCreature.CreateCard(null, DicRequirement, DicEffect, DicAutomaticSkillTarget, DicManualSkillTarget);
            Card.SetRaisedCreatureCard(NewCard);
            GlobalBook.UpdateRaisedCreatureCard(NewCard);
            foreach (CardBookInfo OwnedBook in DicOwnedBook.Values)
            {
                OwnedBook.Book.UpdateRaisedCreatureCard(NewCard);
            }

            foreach (Bot OwnedBot in DicOwnedBot.Values)
            {
                foreach (CardBook BotBook in OwnedBot.DicOwnedBook.Values)
                {
                    BotBook.UpdateRaisedCreatureCard(NewCard);
                }
            }
        }

        public int GetRaisedCreatureCount(string SpeciesPath)
        {
            int CreatureCount = 0;
            foreach (RaisedCreature OwnedCreature in ListRaisedCreature)
            {
                if (OwnedCreature.Species.Path == SpeciesPath)
                {
                    ++CreatureCount;
                }
            }

            return CreatureCount;
        }

        public int GetRaisingPartQuantity(RaisingPart OwnedPart)
        {
            DicRaisingPartQuantityByPath.TryGetValue(OwnedPart.Path, out int Quantity);
            return Quantity;
        }

        public void AddRaisingPart(RaisingPart NewPart, int Quantity)
        {
            DicRaisingPartQuantityByPath[NewPart.Path] = Math.Min(MaximumRaisingPartQuantity, GetRaisingPartQuantity(NewPart) + Quantity);
        }

        public void UseRaisingPart(RaisingPart UsedPart)
        {
            int RemainingQuantity = GetRaisingPartQuantity(UsedPart) - 1;
            if (RemainingQuantity == 0)
            {
                DicRaisingPartQuantityByPath.Remove(UsedPart.Path);
            }
            else
            {
                DicRaisingPartQuantityByPath[UsedPart.Path] = RemainingQuantity;
            }
        }

        public void UseBook(CardBook NewCardBook)
        {
            if (!DicOwnedBook.ContainsKey(NewCardBook.BookName))
            {
                DicOwnedBook.Add(NewCardBook.BookName, new CardBookInfo(NewCardBook));
            }

            ActiveBook = NewCardBook;
        }

        public void AddBook(CardBook BookToAdd)
        {
            DicOwnedBook.Add(BookToAdd.BookName, new CardBookInfo(BookToAdd));
            BookInventoryContainer CurrentCharacterContainer = RootBookContainer;

            CurrentCharacterContainer.AddBook(BookToAdd);

            string[] ArrayTag = BookToAdd.Tags.Split(new[] { ", " }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string ActiveTag in ArrayTag)
            {
                CurrentCharacterContainer = RootBookContainer;

                CurrentCharacterContainer.AddBook(BookToAdd);

                string[] ArraySubfolder = ActiveTag.Split(new[] { "/" }, StringSplitOptions.RemoveEmptyEntries);
                foreach (string ActiveFolder in ArraySubfolder)
                {
                    BookInventoryContainer NewContainer;
                    if (!CurrentCharacterContainer.DicFolder.TryGetValue(ActiveFolder, out NewContainer))
                    {
                        NewContainer = new BookInventoryContainer(ActiveFolder);
                        CurrentCharacterContainer.DicFolder.Add(ActiveFolder, NewContainer);
                        CurrentCharacterContainer.ListFolder.Add(NewContainer);
                    }

                    CurrentCharacterContainer = NewContainer;

                    CurrentCharacterContainer.AddBook(BookToAdd);
                }
            }
        }

        public List<string> GetUsedBookNames(CardBook IgnoredBook)
        {
            List<string> ListUsedBookName = new List<string>(DicOwnedBook.Count);
            foreach (CardBookInfo OwnedBookInfo in DicOwnedBook.Values)
            {
                if (OwnedBookInfo.Book != IgnoredBook)
                {
                    ListUsedBookName.Add(OwnedBookInfo.Book.BookName);
                }
            }

            return ListUsedBookName;
        }

        public List<string> GetUsedBotNames(Bot IgnoredBot)
        {
            List<string> ListUsedBotName = new List<string>(DicOwnedBot.Count);
            foreach (Bot OwnedBot in DicOwnedBot.Values)
            {
                if (OwnedBot != IgnoredBot)
                {
                    ListUsedBotName.Add(OwnedBot.Name);
                }
            }

            return ListUsedBotName;
        }

        public string GetUnusedBotName(string BaseName, int FirstNumber)
        {
            int BotNumber = FirstNumber;
            while (DicOwnedBot.ContainsKey(BaseName + " " + BotNumber))
            {
                ++BotNumber;
            }

            return BaseName + " " + BotNumber;
        }

        public void AddBot(Bot BotToAdd)
        {
            DicOwnedBot.Add(BotToAdd.Name, BotToAdd);
        }

        public void RemoveBot(Bot RemovedBot)
        {
            DicOwnedBot.Remove(RemovedBot.Name);
        }

        public void RenameBot(Bot RenamedBot, string NewBotName)
        {
            DicOwnedBot.Remove(RenamedBot.Name);
            RenamedBot.Name = NewBotName;
            DicOwnedBot.Add(NewBotName, RenamedBot);
        }

        public void ReplaceBot(Bot ReplacedBot, Bot NewBot)
        {
            DicOwnedBot[ReplacedBot.Name] = NewBot;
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

        public void RenameBook(CardBook RenamedBook, string NewBookName)
        {
            CardBookInfo RenamedBookInfo = DicOwnedBook[RenamedBook.BookName];
            DicOwnedBook.Remove(RenamedBook.BookName);
            RenamedBook.BookName = NewBookName;
            RenamedBook.LastModification = DateTime.Now;
            DicOwnedBook.Add(NewBookName, RenamedBookInfo);
        }

        public void RemoveBook(CardBook RemovedBook)
        {
            DicOwnedBook.Remove(RemovedBook.BookName);
            RootBookContainer.RemoveBook(RemovedBook);
        }

        public void ReplaceBook(CardBook ReplacedBook, CardBook NewBook)
        {
            DicOwnedBook[ReplacedBook.BookName].Book = NewBook;
            RootBookContainer.ReplaceBook(ReplacedBook, NewBook);
            if (ActiveBook == ReplacedBook)
            {
                ActiveBook = NewBook;
            }
        }

        public void AddCharacter(PlayerCharacterInfo CharacterToAdd)
        {
            CharacterInventoryContainer CurrentCharacterContainer = RootCharacterContainer;

            CurrentCharacterContainer.AddCharacter(CharacterToAdd);

            string[] ArrayTag = CharacterToAdd.Character.Tags.Split(new[] { ", " }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string ActiveTag in ArrayTag)
            {
                CurrentCharacterContainer = RootCharacterContainer;

                CurrentCharacterContainer.AddCharacter(CharacterToAdd);

                string[] ArraySubfolder = ActiveTag.Split(new[] { "/" }, StringSplitOptions.RemoveEmptyEntries);
                foreach (string ActiveFolder in ArraySubfolder)
                {
                    CharacterInventoryContainer NewContainer;
                    if (!CurrentCharacterContainer.DicFolder.TryGetValue(ActiveFolder, out NewContainer))
                    {
                        NewContainer = new CharacterInventoryContainer(ActiveFolder);
                        CurrentCharacterContainer.DicFolder.Add(ActiveFolder, NewContainer);
                        CurrentCharacterContainer.ListFolder.Add(NewContainer);
                    }

                    CurrentCharacterContainer = NewContainer;

                    CurrentCharacterContainer.AddCharacter(CharacterToAdd);
                }
            }
        }
    }
}
