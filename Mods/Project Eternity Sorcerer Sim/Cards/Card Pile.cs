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

        // The pile as the matches read it, with the pictures of its cards: the results show the cards they give from the collection.
        public CardBook CreateMatchBook(string BookName, ContentManager Content)
        {
            CardBook MatchBook = new CardBook(BookName);
            foreach (CardStack PlayedStack in ListStack)
            {
                Card PlayedCard = Card.FromType(PlayedStack.CardType, PlayedStack.CardPath, Content, PlayerManager.DicRequirement, PlayerManager.DicEffect, PlayerManager.DicAutomaticSkillTarget, PlayerManager.DicManualSkillTarget);
                MatchBook.AddCard(new CardInfo(PlayedCard, Convert.ToByte(PlayedStack.CopyCount)));
            }

            return MatchBook;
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
