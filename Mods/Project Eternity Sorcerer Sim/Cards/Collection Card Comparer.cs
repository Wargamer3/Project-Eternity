using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// Puts the favorite creatures first, then the other creatures, element by element, then items and spells. Cards of the same kind follow their names.
    /// </summary>
    public sealed class CollectionCardComparer : IComparer<CollectionCard>
    {
        public int Compare(CollectionCard FirstCard, CollectionCard SecondCard)
        {
            if (FirstCard.Favorite != null && SecondCard.Favorite == null)
            {
                return -1;
            }

            if (FirstCard.Favorite == null && SecondCard.Favorite != null)
            {
                return 1;
            }

            int CategoryOrder = FirstCard.Category.CompareTo(SecondCard.Category);
            if (CategoryOrder != 0)
            {
                return CategoryOrder;
            }

            int NameOrder = string.Compare(FirstCard.Card.Name, SecondCard.Card.Name, StringComparison.OrdinalIgnoreCase);
            if (NameOrder != 0)
            {
                return NameOrder;
            }

            // The same card exists in several series.
            return string.Compare(FirstCard.Card.Path, SecondCard.Card.Path, StringComparison.OrdinalIgnoreCase);
        }
    }
}
