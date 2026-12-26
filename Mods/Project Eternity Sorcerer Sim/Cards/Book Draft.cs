using System.Collections.Generic;
using ProjectEternity.GameScreens.BattleMapScreen;
using ProjectEternity.GameScreens.SorcererStreetScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// The book of a sorcerer while they change it. The one they play with stays as it is until they keep this one.
    /// </summary>
    public sealed class BookDraft
    {
        // Every card they own, in the order it is shown.
        public readonly List<CollectionCard> ListCard;
        private readonly Sorcerer BookOwner;

        public BookDraft(Sorcerer BookOwner)
        {
            this.BookOwner = BookOwner;
            ListCard = new List<CollectionCard>(BookOwner.ListFavorite.Count + BookOwner.Collection.ListStack.Count);
            foreach (FavoriteCreature OwnedFavorite in BookOwner.ListFavorite)
            {
                ListCard.Add(new CollectionCard(new FavoriteCreatureCard(OwnedFavorite, null, PlayerManager.DicRequirement, PlayerManager.DicEffect, PlayerManager.DicAutomaticSkillTarget,
                    PlayerManager.DicManualSkillTarget)));
            }

            foreach (CardStack OwnedStack in BookOwner.Collection.ListStack)
            {
                ListCard.Add(new CollectionCard(OwnedStack.LoadCard(null), OwnedStack.CopyCount, BookOwner.Book.GetCopyCount(OwnedStack.CardType, OwnedStack.CardPath)));
            }

            ListCard.Sort(new CollectionCardComparer());
        }

        public int GetCardCount()
        {
            int CardCount = 0;
            foreach (CollectionCard CountedCard in ListCard)
            {
                CardCount += CountedCard.BookCount;
            }

            return CardCount;
        }

        public int GetFavoriteCount()
        {
            int FavoriteCount = 0;
            foreach (CollectionCard CountedCard in ListCard)
            {
                if (CountedCard.Favorite != null)
                {
                    FavoriteCount += CountedCard.BookCount;
                }
            }

            return FavoriteCount;
        }

        public bool CanAddCopy(CollectionCard AddedCard)
        {
            if (AddedCard.BookCount == AddedCard.OwnedCount)
            {
                return false;
            }

            return AddedCard.Favorite == null || GetFavoriteCount() < FavoriteCreature.MaximumBookCount;
        }

        // A match is played with an exact number of cards.
        public bool IsPlayable()
        {
            return GetCardCount() == CardBook.PlayableCardCount;
        }

        public bool HasChanges()
        {
            foreach (CollectionCard ChosenCard in ListCard)
            {
                if (ChosenCard.Favorite != null)
                {
                    if (ChosenCard.Favorite.IsInBook != (ChosenCard.BookCount > 0))
                    {
                        return true;
                    }
                }
                else if (ChosenCard.BookCount != BookOwner.Book.GetCopyCount(ChosenCard.Card.CardType, ChosenCard.Card.Path))
                {
                    return true;
                }
            }

            return false;
        }

        public void Keep()
        {
            CardPile KeptBook = new CardPile();
            foreach (CollectionCard ChosenCard in ListCard)
            {
                if (ChosenCard.Favorite != null)
                {
                    ChosenCard.Favorite.IsInBook = ChosenCard.BookCount > 0;
                }
                else if (ChosenCard.BookCount > 0)
                {
                    KeptBook.AddCopies(ChosenCard.Card.CardType, ChosenCard.Card.Path, ChosenCard.BookCount);
                }
            }

            BookOwner.ChangeBook(KeptBook);
        }
    }
}
