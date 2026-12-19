using System.Collections.Generic;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// Orders the fronds or branches ranked for the levels of detail by decreasing key with the game's std::sort (fronds 8288B2F8, branches 828737D8):
    /// an introsort whose partition groups equal keys around the pivot, heap sort when the partitions go too deep, and insertion sort for 32 items or fewer.
    /// Items with equal keys keep the order this sort gives them, which is not their original order.
    /// ListItem holds indices into ListKey.
    /// </summary>
    public static class SpeedTreeLodSort
    {
        private const int InsertionSortMaximum = 32;
        private const int NinetherMinimum = 40;

        public static void Sort(List<int> ListItem, List<float> ListKey)
        {
            SortRange(ListItem, ListKey, 0, ListItem.Count, ListItem.Count);
        }

        /// <summary>
        /// Sorts [First, Last) (8288A3E8): partitions while the range is long and the ideal depth lasts, recursing on the shorter side.
        /// </summary>
        private static void SortRange(List<int> ListItem, List<float> ListKey, int First, int Last, int Ideal)
        {
            int Count = Last - First;
            while (Count > InsertionSortMaximum && Ideal > 0)
            {
                int PivotFirst;
                int PivotLast;
                Partition(ListItem, ListKey, First, Last, out PivotFirst, out PivotLast);
                Ideal = Ideal / 2;
                Ideal = Ideal + Ideal / 2;
                if (PivotFirst - First < Last - PivotLast)
                {
                    SortRange(ListItem, ListKey, First, PivotFirst, Ideal);
                    First = PivotLast;
                }
                else
                {
                    SortRange(ListItem, ListKey, PivotLast, Last, Ideal);
                    Last = PivotFirst;
                }

                Count = Last - First;
            }

            if (Count > InsertionSortMaximum)
            {
                if (Count > 1)
                {
                    MakeHeap(ListItem, ListKey, First, Last);
                }

                SortHeap(ListItem, ListKey, First, Last);
            }
            else if (Count > 1)
            {
                InsertionSort(ListItem, ListKey, First, Last);
            }
        }

        /// <summary>
        /// Splits [First, Last) around a median pivot (828896D0): items ranked before the pivot, the items equal to it in [PivotFirst, PivotLast), then the rest.
        /// </summary>
        private static void Partition(List<int> ListItem, List<float> ListKey, int First, int Last, out int PivotFirst, out int PivotLast)
        {
            int Middle = First + (Last - First) / 2;
            SetMedian(ListItem, ListKey, First, Middle, Last - 1);
            PivotFirst = Middle;
            PivotLast = PivotFirst + 1;
            while (First < PivotFirst && !IsRankedBefore(ListKey, ListItem[PivotFirst - 1], ListItem[PivotFirst]) && !IsRankedBefore(ListKey, ListItem[PivotFirst], ListItem[PivotFirst - 1]))
            {
                --PivotFirst;
            }

            while (PivotLast < Last && !IsRankedBefore(ListKey, ListItem[PivotLast], ListItem[PivotFirst]) && !IsRankedBefore(ListKey, ListItem[PivotFirst], ListItem[PivotLast]))
            {
                ++PivotLast;
            }

            int AfterFirst = PivotLast;
            int BeforeLast = PivotFirst;
            while (true)
            {
                while (AfterFirst < Last)
                {
                    if (!IsRankedBefore(ListKey, ListItem[PivotFirst], ListItem[AfterFirst]))
                    {
                        if (IsRankedBefore(ListKey, ListItem[AfterFirst], ListItem[PivotFirst]))
                        {
                            break;
                        }

                        Swap(ListItem, PivotLast, AfterFirst);
                        ++PivotLast;
                    }

                    ++AfterFirst;
                }

                while (First < BeforeLast)
                {
                    if (!IsRankedBefore(ListKey, ListItem[BeforeLast - 1], ListItem[PivotFirst]))
                    {
                        if (IsRankedBefore(ListKey, ListItem[PivotFirst], ListItem[BeforeLast - 1]))
                        {
                            break;
                        }

                        --PivotFirst;
                        Swap(ListItem, PivotFirst, BeforeLast - 1);
                    }

                    --BeforeLast;
                }

                if (BeforeLast == First && AfterFirst == Last)
                {
                    return;
                }

                if (BeforeLast == First)
                {
                    if (PivotLast != AfterFirst)
                    {
                        Swap(ListItem, PivotFirst, PivotLast);
                    }

                    ++PivotLast;
                    Swap(ListItem, PivotFirst, AfterFirst);
                    ++PivotFirst;
                    ++AfterFirst;
                }
                else if (AfterFirst == Last)
                {
                    --BeforeLast;
                    --PivotFirst;
                    if (BeforeLast != PivotFirst)
                    {
                        Swap(ListItem, BeforeLast, PivotFirst);
                    }

                    --PivotLast;
                    Swap(ListItem, PivotFirst, PivotLast);
                }
                else
                {
                    --BeforeLast;
                    Swap(ListItem, AfterFirst, BeforeLast);
                    ++AfterFirst;
                }
            }
        }

        /// <summary>
        /// Puts the median of First, Middle and Last at Middle (828893F8), from nine samples when the range spans more than 40 items.
        /// </summary>
        private static void SetMedian(List<int> ListItem, List<float> ListKey, int First, int Middle, int Last)
        {
            if (Last - First > NinetherMinimum)
            {
                int Step = (Last - First + 1) / 8;
                SetMedianOfThree(ListItem, ListKey, First, First + Step, First + 2 * Step);
                SetMedianOfThree(ListItem, ListKey, Middle - Step, Middle, Middle + Step);
                SetMedianOfThree(ListItem, ListKey, Last - 2 * Step, Last - Step, Last);
                SetMedianOfThree(ListItem, ListKey, First + Step, Middle, Last - Step);
            }
            else
            {
                SetMedianOfThree(ListItem, ListKey, First, Middle, Last);
            }
        }

        private static void SetMedianOfThree(List<int> ListItem, List<float> ListKey, int First, int Middle, int Last)
        {
            if (IsRankedBefore(ListKey, ListItem[Middle], ListItem[First]))
            {
                Swap(ListItem, Middle, First);
            }

            if (IsRankedBefore(ListKey, ListItem[Last], ListItem[Middle]))
            {
                Swap(ListItem, Last, Middle);
            }

            if (IsRankedBefore(ListKey, ListItem[Middle], ListItem[First]))
            {
                Swap(ListItem, Middle, First);
            }
        }

        /// <summary>
        /// Inserts each item after the ones ranked before or with it (82889948).
        /// </summary>
        private static void InsertionSort(List<int> ListItem, List<float> ListKey, int First, int Last)
        {
            for (int F = First + 1; F < Last; ++F)
            {
                int InsertedItem = ListItem[F];
                int Hole = F;
                if (IsRankedBefore(ListKey, InsertedItem, ListItem[First]))
                {
                    Hole = First;
                }
                else
                {
                    while (IsRankedBefore(ListKey, InsertedItem, ListItem[Hole - 1]))
                    {
                        --Hole;
                    }
                }

                ListItem.RemoveAt(F);
                ListItem.Insert(Hole, InsertedItem);
            }
        }

        /// <summary>
        /// Arranges [First, Last) as a heap whose top is ranked last (82889498).
        /// </summary>
        private static void MakeHeap(List<int> ListItem, List<float> ListKey, int First, int Last)
        {
            int Bottom = Last - First;
            int Hole = Bottom / 2;
            while (Hole > 0)
            {
                --Hole;
                AdjustHeap(ListItem, ListKey, First, Hole, Bottom, ListItem[First + Hole]);
            }
        }

        /// <summary>
        /// Moves the heap's top to the end of the range until one item is left (82889AF8).
        /// </summary>
        private static void SortHeap(List<int> ListItem, List<float> ListKey, int First, int Last)
        {
            while (Last - First > 1)
            {
                int LastItem = ListItem[Last - 1];
                ListItem[Last - 1] = ListItem[First];
                AdjustHeap(ListItem, ListKey, First, 0, Last - 1 - First, LastItem);
                --Last;
            }
        }

        private static void AdjustHeap(List<int> ListItem, List<float> ListKey, int First, int Hole, int Bottom, int PlacedItem)
        {
            int Top = Hole;
            int Child = 2 * Hole + 2;
            while (Child < Bottom)
            {
                if (IsRankedBefore(ListKey, ListItem[First + Child], ListItem[First + Child - 1]))
                {
                    --Child;
                }

                ListItem[First + Hole] = ListItem[First + Child];
                Hole = Child;
                Child = 2 * Child + 2;
            }

            if (Child == Bottom)
            {
                ListItem[First + Hole] = ListItem[First + Bottom - 1];
                Hole = Bottom - 1;
            }

            int Parent = (Hole - 1) / 2;
            while (Top < Hole && IsRankedBefore(ListKey, ListItem[First + Parent], PlacedItem))
            {
                ListItem[First + Hole] = ListItem[First + Parent];
                Hole = Parent;
                Parent = (Hole - 1) / 2;
            }

            ListItem[First + Hole] = PlacedItem;
        }

        private static bool IsRankedBefore(List<float> ListKey, int LeftItem, int RightItem)
        {
            return ListKey[LeftItem] > ListKey[RightItem];
        }

        private static void Swap(List<int> ListItem, int Left, int Right)
        {
            int LeftItem = ListItem[Left];
            ListItem[Left] = ListItem[Right];
            ListItem[Right] = LeftItem;
        }
    }
}
