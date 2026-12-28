using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Content;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class CardBookInfo
    {
        public CardBook Book;
        public List<CardBookSkinInfo> ListOwnedBookSkin;
        public List<CardBookSkinInfo> ListOwnedBookAlt;

        public CardBookInfo(CardBook Book)
        {
            this.Book = Book;
        }
    }

    public class CardBookSkinInfo
    {
        public string UnitTypeAndRelativePath;
        public string SkinTypeAndRelativePath;
        public CardBook BookSkin;

        public CardBookSkinInfo(string UnitTypeAndRelativePath, string SkinTypeAndRelativePath, CardBook BookSkin)
        {
            this.UnitTypeAndRelativePath = UnitTypeAndRelativePath;
            this.SkinTypeAndRelativePath = SkinTypeAndRelativePath;
            this.BookSkin = BookSkin;
        }
    }


    public class CardBook
    {
        public const int PlayableCardCount = 50;
        public const byte MaximumCopyCount = 99;
        public const int MaximumRaisedCreatureCount = 2;

        public string BookName;
        public string BookModel;
        public string Profile;
        public DateTime LastModification;
        public string Tags;
        public string Category;//null for any category, otherwise limit card selection to only the card from that category

        public int Wins;
        public int GamesPlayed;

        public List<CardInfo> ListCard;
        public Dictionary<string, Dictionary<string, CardInfo>> DicCardsByType;

        public int UniqueCreaturesNeutral;
        public int UniqueCreaturesFire;
        public int UniqueCreaturesWater;

        public int UniqueCreaturesEarth;
        public int UniqueCreaturesAir;
        public int UniqueCreaturesMulti;

        public int UniqueItemsWeapon;
        public int UniqueItemsArmor;
        public int UniqueItemsTool;
        public int UniqueItemsScroll;

        public int UniqueSpellsSingle;
        public int UniqueSpellsMultiple;

        public int UniqueEnchantSingle;
        public int UniqueEnchantMultiple;

        public int TotalCreaturesNeutral;
        public int TotalCreaturesFire;
        public int TotalCreaturesWater;
        public int TotalCreaturesEarth;
        public int TotalCreaturesAir;
        public int TotalCreaturesMulti;

        public int TotalItemsWeapon;
        public int TotalItemsArmor;
        public int TotalItemsTool;
        public int TotalItemsScroll;

        public int TotalSpellsSingle;
        public int TotalSpellsMultiple;

        public int TotalEnchantSingle;
        public int TotalEnchantMultiple;

        public int TotalRaisedCreatures;

        public int TotalCards;

        public CardBook()
            : this("New Book")
        {
        }

        public CardBook(string BookName)
        {
            this.BookName = BookName;
            BookModel = string.Empty;
            Profile = string.Empty;
            Tags = string.Empty;
            ListCard = new List<CardInfo>();
            DicCardsByType = new Dictionary<string, Dictionary<string, CardInfo>>();
        }

        public CardBook(BinaryReader BR, ContentManager Content, Dictionary<string, BaseSkillRequirement> DicRequirement, Dictionary<string, BaseEffect> DicEffect, Dictionary<string,
            AutomaticSkillTargetType> DicAutomaticSkillTarget, Dictionary<string, ManualSkillTarget> DicManualSkillTarget)
        {
            BookModel = string.Empty;
            Profile = string.Empty;
            Tags = string.Empty;
            DicCardsByType = new Dictionary<string, Dictionary<string, CardInfo>>();

            Wins = BR.ReadInt32();
            GamesPlayed = BR.ReadInt32();

            int ListCardCount = BR.ReadInt32();
            ListCard = new List<CardInfo>(ListCardCount);
            for (int C = 0; C < ListCardCount; ++C)
            {
                string CardType = BR.ReadString();
                string CardPath = BR.ReadString();
                Card LoadedCard = Card.FromType(CardType, CardPath, Content, DicRequirement, DicEffect, DicAutomaticSkillTarget, DicManualSkillTarget);
                AddCard(new CardInfo(BR, LoadedCard));
            }
        }

        public CardBook(BinaryReader BR, CardBook GlobalBook, Dictionary<string, BaseSkillRequirement> DicRequirement, Dictionary<string, BaseEffect> DicEffect, Dictionary<string,
            AutomaticSkillTargetType> DicAutomaticSkillTarget, Dictionary<string, ManualSkillTarget> DicManualSkillTarget)
        {
            Tags = string.Empty;
            DicCardsByType = new Dictionary<string, Dictionary<string, CardInfo>>();
            BookName = BR.ReadString();
            BookModel = BR.ReadString();
            Profile = BR.ReadString();
            LastModification = new DateTime(BR.ReadInt64());
            Wins = BR.ReadInt32();
            GamesPlayed = BR.ReadInt32();
            int ListCardCount = BR.ReadInt32();
            ListCard = new List<CardInfo>(ListCardCount);
            for (int C = 0; C < ListCardCount; ++C)
            {
                string CardType = BR.ReadString();
                string CardPath = BR.ReadString();
                byte QuantityInBook = BR.ReadByte();
                CardInfo GlobalCard = GlobalBook.DicCardsByType[CardType][CardPath];
                Card CopyCard = GlobalCard.Card.Copy(DicRequirement, DicEffect, DicAutomaticSkillTarget, DicManualSkillTarget);
                AddCard(new CardInfo(CopyCard, QuantityInBook));
            }
        }

        public CardBook(CardBook SourceBook, string BookName, Dictionary<string, BaseSkillRequirement> DicRequirement, Dictionary<string, BaseEffect> DicEffect, Dictionary<string,
            AutomaticSkillTargetType> DicAutomaticSkillTarget, Dictionary<string, ManualSkillTarget> DicManualSkillTarget)
            : this(BookName)
        {
            BookModel = SourceBook.BookModel;
            Profile = SourceBook.Profile;
            Tags = SourceBook.Tags;
            Category = SourceBook.Category;
            LastModification = DateTime.Now;
            foreach (CardInfo SourceCard in SourceBook.ListCard)
            {
                AddCard(new CardInfo(SourceCard.Card.Copy(DicRequirement, DicEffect, DicAutomaticSkillTarget, DicManualSkillTarget), SourceCard.QuantityOwned));
            }
        }

        public static CardBook GetCardBook(string BookPath, CardBook GlobalBook, Dictionary<string, BaseSkillRequirement> DicRequirement, Dictionary<string, BaseEffect> DicEffect, Dictionary<string,
            AutomaticSkillTargetType> DicAutomaticSkillTarget, Dictionary<string, ManualSkillTarget> DicManualSkillTarget)
        {
            FileStream FS = new FileStream(ProjectEternity.Core.ContentPaths.GetReadPath("Content/Sorcerer Street/Books/" + BookPath + ".peb"), FileMode.Open, FileAccess.Read);
            BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);

            CardBook NewBook = new CardBook(BR, GlobalBook, DicRequirement, DicEffect, DicAutomaticSkillTarget, DicManualSkillTarget);

            BR.Close();
            FS.Close();

            return NewBook;
        }

        public static CardBook LoadAllCardsBook()
        {
            return LoadCardsBook(string.Empty);
        }

        /// <summary>
        /// Loads every card of a folder found in Creature Cards, Item Cards and Spell Cards, such as a card series. An empty folder loads all the cards.
        /// </summary>
        public static CardBook LoadCardsBook(string SeriesFolder)
        {
            CardBook AllCardsBook = new CardBook("Global Book");
            SorcererStreetBattleParams Params = SorcererStreetBattleParams.DicParams[string.Empty];
            foreach (string CardPath in GetCardPaths(SeriesFolder))
            {
                Card LoadedCard = Card.LoadCard(CardPath, null, Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);
                AllCardsBook.AddCard(new CardInfo(LoadedCard, 1));
            }

            return AllCardsBook;
        }

        /// <summary>
        /// The paths of the cards of a series, or of all the cards for an empty folder.
        /// </summary>
        public static List<string> GetCardPaths(string SeriesFolder)
        {
            List<string> ListCardPath = new List<string>();
            string CardRoot = ProjectEternity.Core.ContentPaths.GetReadPath("Content/Sorcerer Street/");
            foreach (string CardFolder in Directory.EnumerateDirectories(CardRoot, "* Cards"))
            {
                string LoadedFolder = Path.Combine(CardFolder, SeriesFolder);
                if (!Directory.Exists(LoadedFolder))
                {
                    continue;
                }

                foreach (string CardFile in Directory.EnumerateFiles(LoadedFolder, "*.pec", SearchOption.AllDirectories))
                {
                    ListCardPath.Add(CardFile.Substring(CardRoot.Length, CardFile.Length - CardRoot.Length - 4).Replace('\\', '/'));
                }
            }

            return ListCardPath;
        }

        public void SaveGlobalBook(BinaryWriter BW)
        {
            BW.Write(Wins);
            BW.Write(GamesPlayed);

            BW.Write(ListCard.Count);
            for (int C = 0; C < ListCard.Count; ++C)
            {
                ListCard[C].Save(BW);
            }
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(BookName);
            BW.Write(BookModel);
            BW.Write(Profile);
            BW.Write(LastModification.Ticks);
            BW.Write(Wins);
            BW.Write(GamesPlayed);

            BW.Write(ListCard.Count);
            for (int C = 0; C < ListCard.Count; ++C)
            {
                BW.Write(ListCard[C].Card.CardType);
                BW.Write(ListCard[C].Card.Path);
                BW.Write(ListCard[C].QuantityOwned);
            }
        }

        public void AddCopies(Card CardToAdd, byte Quantity)
        {
            Dictionary<string, CardInfo> DicOwnedCardByPath;
            CardInfo OwnedCard;
            if (DicCardsByType.TryGetValue(CardToAdd.CardType, out DicOwnedCardByPath) && DicOwnedCardByPath.TryGetValue(CardToAdd.Path, out OwnedCard))
            {
                if (OwnedCard.QuantityOwned == 0)
                {
                    OwnedCard.IsNewlyAcquired = true;
                }

                SetCardQuantity(OwnedCard, Convert.ToByte(OwnedCard.QuantityOwned + Quantity));
                return;
            }

            CardInfo AcquiredCard = new CardInfo(CardToAdd, Quantity);
            AcquiredCard.IsNewlyAcquired = true;
            AddCard(AcquiredCard);
        }

        public void AddCard(CardInfo CardToAdd)
        {
            ListCard.Add(CardToAdd);
            if (!DicCardsByType.ContainsKey(CardToAdd.Card.CardType))
            {
                DicCardsByType.Add(CardToAdd.Card.CardType, new Dictionary<string, CardInfo>());
            }

            DicCardsByType[CardToAdd.Card.CardType].Add(CardToAdd.Card.Path, CardToAdd);
            CountCard(CardToAdd);
        }

        public void RemoveCard(CardInfo RemovedCard)
        {
            ListCard.Remove(RemovedCard);
            DicCardsByType[RemovedCard.Card.CardType].Remove(RemovedCard.Card.Path);
            RecountCards();
        }

        /// <summary>
        /// Puts the new card of a raised creature in place of its old one, if the book has it.
        /// </summary>
        public void UpdateRaisedCreatureCard(Card NewCard)
        {
            CardInfo BookCard = GetCard(NewCard);
            if (BookCard == null)
            {
                return;
            }

            BookCard.Card = NewCard;
            if (BookCard.SelectedSkinIndex < 0)
            {
                BookCard.CardSkin = NewCard;
            }

            RecountCards();
        }

        public void SetCardQuantity(CardInfo BookCard, byte Quantity)
        {
            BookCard.QuantityOwned = Quantity;
            RecountCards();
        }

        public void ReplaceCards(CardBook SourceBook)
        {
            ListCard.Clear();
            DicCardsByType.Clear();
            RecountCards();
            foreach (CardInfo SourceCard in SourceBook.ListCard)
            {
                AddCard(SourceCard);
            }
        }

        public int GetCreatureCardCount()
        {
            return TotalCreaturesNeutral + TotalCreaturesFire + TotalCreaturesWater + TotalCreaturesEarth + TotalCreaturesAir + TotalCreaturesMulti;
        }

        public int GetItemCardCount()
        {
            return TotalItemsWeapon + TotalItemsArmor + TotalItemsTool + TotalItemsScroll;
        }

        public int GetSpellCardCount()
        {
            return TotalSpellsSingle + TotalSpellsMultiple + TotalEnchantSingle + TotalEnchantMultiple;
        }

        public bool HasRoomForCard(Card NewCard)
        {
            return NewCard.RaisedCreature == null || TotalRaisedCreatures < MaximumRaisedCreatureCount;
        }

        public CardInfo GetCard(Card SearchedCard)
        {
            Dictionary<string, CardInfo> DicBookCardByPath;
            CardInfo BookCard;
            if (DicCardsByType.TryGetValue(SearchedCard.CardType, out DicBookCardByPath) && DicBookCardByPath.TryGetValue(SearchedCard.Path, out BookCard))
            {
                return BookCard;
            }

            return null;
        }

        private void RecountCards()
        {
            UniqueCreaturesNeutral = 0;
            UniqueCreaturesFire = 0;
            UniqueCreaturesWater = 0;
            UniqueCreaturesEarth = 0;
            UniqueCreaturesAir = 0;
            UniqueCreaturesMulti = 0;
            UniqueItemsWeapon = 0;
            UniqueItemsArmor = 0;
            UniqueItemsTool = 0;
            UniqueItemsScroll = 0;
            UniqueSpellsSingle = 0;
            UniqueSpellsMultiple = 0;
            UniqueEnchantSingle = 0;
            UniqueEnchantMultiple = 0;
            TotalCreaturesNeutral = 0;
            TotalCreaturesFire = 0;
            TotalCreaturesWater = 0;
            TotalCreaturesEarth = 0;
            TotalCreaturesAir = 0;
            TotalCreaturesMulti = 0;
            TotalItemsWeapon = 0;
            TotalItemsArmor = 0;
            TotalItemsTool = 0;
            TotalItemsScroll = 0;
            TotalSpellsSingle = 0;
            TotalSpellsMultiple = 0;
            TotalEnchantSingle = 0;
            TotalEnchantMultiple = 0;
            TotalRaisedCreatures = 0;
            TotalCards = 0;

            foreach (CardInfo CountedCard in ListCard)
            {
                CountCard(CountedCard);
            }
        }

        private void CountCard(CardInfo CardToAdd)
        {
            if (CardToAdd.QuantityOwned == 0)
            {
                return;
            }

            TotalCards += CardToAdd.QuantityOwned;
            if (CardToAdd.Card.RaisedCreature != null)
            {
                TotalRaisedCreatures += CardToAdd.QuantityOwned;
            }

            CreatureCard CreatureCardToAdd = CardToAdd.Card as CreatureCard;
            ItemCard ItemCardToAdd = CardToAdd.Card as ItemCard;
            SpellCard SpellCardToAdd = CardToAdd.Card as SpellCard;
            if (CreatureCardToAdd != null)
            {
                CardAbilities Abilities = CreatureCardToAdd.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None);
                if (Abilities.ArrayElementAffinity.Length > 1)
                {
                    ++UniqueCreaturesMulti;
                    TotalCreaturesMulti += CardToAdd.QuantityOwned;
                }
                else if (Abilities.ArrayElementAffinity[0] == CreatureCard.ElementalAffinity.Neutral)
                {
                    ++UniqueCreaturesNeutral;
                    TotalCreaturesNeutral += CardToAdd.QuantityOwned;
                }
                else if (Abilities.ArrayElementAffinity[0] == CreatureCard.ElementalAffinity.Fire)
                {
                    ++UniqueCreaturesFire;
                    TotalCreaturesFire += CardToAdd.QuantityOwned;
                }
                else if (Abilities.ArrayElementAffinity[0] == CreatureCard.ElementalAffinity.Water)
                {
                    ++UniqueCreaturesWater;
                    TotalCreaturesWater += CardToAdd.QuantityOwned;
                }
                else if (Abilities.ArrayElementAffinity[0] == CreatureCard.ElementalAffinity.Earth)
                {
                    ++UniqueCreaturesEarth;
                    TotalCreaturesEarth += CardToAdd.QuantityOwned;
                }
                else if (Abilities.ArrayElementAffinity[0] == CreatureCard.ElementalAffinity.Air)
                {
                    ++UniqueCreaturesAir;
                    TotalCreaturesAir += CardToAdd.QuantityOwned;
                }
                else
                {
                }
            }
            else if (ItemCardToAdd != null)
            {
                if (ItemCardToAdd.ItemType == ItemCard.ItemTypes.Weapon)
                {
                    ++UniqueItemsWeapon;
                    TotalItemsWeapon += CardToAdd.QuantityOwned;
                }
                else if (ItemCardToAdd.ItemType == ItemCard.ItemTypes.Armor)
                {
                    ++UniqueItemsArmor;
                    TotalItemsArmor += CardToAdd.QuantityOwned;
                }
                else if (ItemCardToAdd.ItemType == ItemCard.ItemTypes.Tools)
                {
                    ++UniqueItemsTool;
                    TotalItemsTool += CardToAdd.QuantityOwned;
                }
                else if (ItemCardToAdd.ItemType == ItemCard.ItemTypes.Scrolls)
                {
                    ++UniqueItemsScroll;
                    TotalItemsScroll += CardToAdd.QuantityOwned;
                }
                else
                {
                }
            }
            else
            {
                if (SpellCardToAdd.SpellType == SpellCard.SpellTypes.SingleFlash)
                {
                    ++UniqueSpellsSingle;
                    TotalSpellsSingle += CardToAdd.QuantityOwned;
                }
                else if (SpellCardToAdd.SpellType == SpellCard.SpellTypes.MultiFlash)
                {
                    ++UniqueSpellsMultiple;
                    TotalSpellsMultiple += CardToAdd.QuantityOwned;
                }
                else if (SpellCardToAdd.SpellType == SpellCard.SpellTypes.SingleEnchant)
                {
                    ++UniqueEnchantSingle;
                    TotalEnchantSingle += CardToAdd.QuantityOwned;
                }
                else if (SpellCardToAdd.SpellType == SpellCard.SpellTypes.MultiEnchant)
                {
                    ++UniqueEnchantMultiple;
                    TotalEnchantMultiple += CardToAdd.QuantityOwned;
                }
                else
                {
                }
            }
        }
    }
}
