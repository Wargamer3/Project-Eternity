using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework.Content;
using ProjectEternity.GameScreens.BattleMapScreen;
using ProjectEternity.GameScreens.SorcererStreetScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// Cards and how many copies there are of each: everything a sorcerer owns, or the book they play with.
    /// </summary>
    public sealed class CardPile
    {
        public readonly List<CardStack> ListStack;

        public CardPile()
        {
            ListStack = new List<CardStack>();
        }

        public CardPile(BinaryReader BR)
        {
            int StackCount = BR.ReadInt32();
            ListStack = new List<CardStack>(StackCount);
            for (int S = 0; S < StackCount; S++)
            {
                string CardType = BR.ReadString();
                string CardPath = BR.ReadString();
                ListStack.Add(new CardStack(CardType, CardPath, BR.ReadInt32()));
            }
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(ListStack.Count);
            foreach (CardStack SavedStack in ListStack)
            {
                BW.Write(SavedStack.CardType);
                BW.Write(SavedStack.CardPath);
                BW.Write(SavedStack.CopyCount);
            }
        }

        public void AddCopies(string CardType, string CardPath, int AddedCount)
        {
            foreach (CardStack OwnedStack in ListStack)
            {
                if (OwnedStack.CardType == CardType && OwnedStack.CardPath == CardPath)
                {
                    OwnedStack.CopyCount += AddedCount;
                    return;
                }
            }

            ListStack.Add(new CardStack(CardType, CardPath, AddedCount));
        }

        // The pile has at least one.
        public void RemoveCopy(string CardType, string CardPath)
        {
            for (int S = ListStack.Count - 1; S >= 0; S--)
            {
                if (ListStack[S].CardType == CardType && ListStack[S].CardPath == CardPath)
                {
                    ListStack[S].CopyCount--;
                    if (ListStack[S].CopyCount == 0)
                    {
                        ListStack.RemoveAt(S);
                    }
                }
            }
        }

        // CardPath: the folder of its card type, then its path in that folder, without its extension.
        public void AddCard(string CardPath, int CopyCount)
        {
            Card AddedCard = Card.LoadCard(CardPath, null, PlayerManager.DicRequirement, PlayerManager.DicEffect, PlayerManager.DicAutomaticSkillTarget, PlayerManager.DicManualSkillTarget);
            AddCopies(AddedCard.CardType, AddedCard.Path, CopyCount);
        }

        public void AddPile(CardPile AddedPile)
        {
            foreach (CardStack AddedStack in AddedPile.ListStack)
            {
                AddCopies(AddedStack.CardType, AddedStack.CardPath, AddedStack.CopyCount);
            }
        }

        public int GetCardCount()
        {
            int CardCount = 0;
            foreach (CardStack CountedStack in ListStack)
            {
                CardCount += CountedStack.CopyCount;
            }

            return CardCount;
        }

        public int GetCopyCount(string CardType, string CardPath)
        {
            foreach (CardStack CountedStack in ListStack)
            {
                if (CountedStack.CardType == CardType && CountedStack.CardPath == CardPath)
                {
                    return CountedStack.CopyCount;
                }
            }

            return 0;
        }

        // The pile as the matches read it, with the pictures of its cards: the results show the cards they give from the collection.
        public CardBook CreateMatchBook(string BookName, ContentManager Content)
        {
            CardBook MatchBook = new CardBook(BookName);
            foreach (CardStack PlayedStack in ListStack)
            {
                MatchBook.AddCard(new CardInfo(PlayedStack.LoadCard(Content), Convert.ToByte(PlayedStack.CopyCount)));
            }

            return MatchBook;
        }

        public void ReplaceWith(CardPile NewPile)
        {
            ListStack.Clear();
            AddPile(NewPile);
        }

        // Takes the cards of a book a match changed, such as the collection it gave cards to.
        public void ReplaceWith(CardBook MatchBook)
        {
            ListStack.Clear();
            foreach (CardInfo MatchCard in MatchBook.ListCard)
            {
                ListStack.Add(new CardStack(MatchCard.Card.CardType, MatchCard.Card.Path, MatchCard.QuantityOwned));
            }
        }
    }
}
