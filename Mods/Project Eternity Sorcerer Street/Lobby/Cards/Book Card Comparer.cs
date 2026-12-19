using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class BookCardComparer : IComparer<CardInfo>
    {
        public enum SortOrders { TypeAndName, ST, MHP, Cost, Rarity }

        private readonly SortOrders SortOrder;
        private readonly bool IsReversed;

        public BookCardComparer(SortOrders SortOrder, bool IsReversed)
        {
            this.SortOrder = SortOrder;
            this.IsReversed = IsReversed;
        }

        public int Compare(CardInfo FirstCard, CardInfo SecondCard)
        {
            bool FirstHasValue = HasSortValue(FirstCard.Card);
            bool SecondHasValue = HasSortValue(SecondCard.Card);
            if (FirstHasValue != SecondHasValue)
            {
                if (FirstHasValue)
                {
                    return -1;
                }

                return 1;
            }

            int Comparison = GetSortValue(FirstCard.Card).CompareTo(GetSortValue(SecondCard.Card));
            if (IsReversed)
            {
                Comparison = -Comparison;
            }

            if (Comparison != 0)
            {
                return Comparison;
            }

            Comparison = GetTypeRank(FirstCard.Card).CompareTo(GetTypeRank(SecondCard.Card));
            if (Comparison == 0)
            {
                Comparison = string.Compare(FirstCard.Card.Name, SecondCard.Card.Name, StringComparison.CurrentCulture);
            }

            if (IsReversed && SortOrder == SortOrders.TypeAndName)
            {
                Comparison = -Comparison;
            }

            return Comparison;
        }

        private bool HasSortValue(Card SortedCard)
        {
            if (SortOrder == SortOrders.ST || SortOrder == SortOrders.MHP)
            {
                return SortedCard.CardType == CreatureCard.CreatureCardType;
            }

            return true;
        }

        private int GetSortValue(Card SortedCard)
        {
            CreatureCard SortedCreature = SortedCard as CreatureCard;
            switch (SortOrder)
            {
                case SortOrders.ST:
                    if (SortedCreature == null)
                    {
                        return 0;
                    }

                    return SortedCreature.OriginalST;

                case SortOrders.MHP:
                    if (SortedCreature == null)
                    {
                        return 0;
                    }

                    return SortedCreature.OriginalMaxHP;

                case SortOrders.Cost:
                    return SortedCard.MagicCost;

                case SortOrders.Rarity:
                    return Convert.ToInt32(SortedCard.Rarity);

                default:
                    return 0;
            }
        }

        private static int GetTypeRank(Card RankedCard)
        {
            CreatureCard RankedCreature = RankedCard as CreatureCard;
            ItemCard RankedItem = RankedCard as ItemCard;
            SpellCard RankedSpell = RankedCard as SpellCard;
            if (RankedCreature != null)
            {
                CreatureCard.ElementalAffinity[] ArrayElement = RankedCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None).ArrayElementAffinity;
                if (ArrayElement.Length > 1)
                {
                    return 5;
                }

                switch (ArrayElement[0])
                {
                    case CreatureCard.ElementalAffinity.Neutral:
                        return 0;

                    case CreatureCard.ElementalAffinity.Fire:
                        return 1;

                    case CreatureCard.ElementalAffinity.Water:
                        return 2;

                    case CreatureCard.ElementalAffinity.Earth:
                        return 3;

                    default:
                        return 4;
                }
            }

            if (RankedItem != null)
            {
                return 6 + Convert.ToInt32(RankedItem.ItemType);
            }

            return 12 + Convert.ToInt32(RankedSpell.SpellType);
        }
    }
}
