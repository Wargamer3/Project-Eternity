using System;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The births of the aquarium (CombineFish, aquafish_mixTable and aquafish_info in menu/menuaqua.cpp): the kind two kinds make, the colours, and what a
    /// child has from its parents.
    /// </summary>
    public static class DarkCloud2AquariumBreeding
    {
        private const int StatShare = 7;
        private const int ChildFeeds = 20;
        private const int FeedsLimit = 250;
        private const int ChildBreedFeeds = 5;
        private const float WeightRate = 4f;
        private const float WeightRange = 2f;

        /// <summary>
        /// The child's kind as a letter, A being the first kind of the table of the fish: the row of the lower parent, the column of the other from
        /// that row's own kind on.
        /// </summary>
        private static readonly string[] ArrayChild =
            {
                "ADFBNQAQLKICNMHODA",
                "BFIJCBPKBFFDHQNCK",
                "CBOEIDFNMIAEADOL",
                "DFCHKEMMABAHKPI",
                "EANQAPINBMHDCO",
                "FLIDPBOAEIKHB",
                "GMBRALKPQOLJ",
                "HDOPQKLCFON",
                "ILCGCAFHPM",
                "JBIDKLFEE",
                "KPADNCHD",
                "LKEBQMH",
                "MOIEFQ",
                "NFOBC",
                "OENP",
                "PLL",
                "QF",
                "R"
            };

        /// <summary>
        /// The colours of a kind's males and females, in the table's order. The game only ever uses the male's.
        /// </summary>
        private static readonly int[] ArrayMaleColor = { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18 };

        /// <summary>
        /// GetChildFishNo.
        /// </summary>
        public static DarkCloud2FishKind GetChildKind(int FirstItem, int SecondItem)
        {
            int First = DarkCloud2FishTable.GetKindNumberOfItem(FirstItem) - 1;
            int Second = DarkCloud2FishTable.GetKindNumberOfItem(SecondItem) - 1;
            int Row = Math.Min(First, Second);
            int Column = Math.Max(First, Second) - Row;
            return DarkCloud2FishTable.GetKind(ArrayChild[Row][Column] - 'A' + 1);
        }

        /// <summary>
        /// GetFishImageColor: the colour a kind has of itself.
        /// </summary>
        private static int GetOwnColor(int ItemNumber)
        {
            return ArrayMaleColor[DarkCloud2FishTable.GetKindNumberOfItem(ItemNumber) - 1];
        }

        /// <summary>
        /// The colour a parent passes on: the one it got, or its kind's.
        /// </summary>
        private static int GetParentColor(PartyBagSlot Parent)
        {
            if (Parent.Fish.Color != 0)
            {
                return Parent.Fish.Color;
            }

            return GetOwnColor(Parent.ItemNumber);
        }

        /// <summary>
        /// CombineParam: the better parent's, and a seventh of the other's.
        /// </summary>
        private static int CombineStat(int First, int Second)
        {
            return Math.Min(DarkCloud2Fish.StatLimit, Math.Max(First, Second) + Math.Min(First, Second) / StatShare);
        }

        /// <summary>
        /// CombineFish: the child takes the first parent's place, and the second leaves the tank.
        /// </summary>
        public static void Combine(PartyBagSlot First, PartyBagSlot Second, Random FishRandom)
        {
            DarkCloud2Fish FirstFish = First.Fish;
            DarkCloud2Fish SecondFish = Second.Fish;
            DarkCloud2FishKind ChildKind = GetChildKind(First.ItemNumber, Second.ItemNumber);
            DarkCloud2Fish Child = new DarkCloud2Fish();
            Child.Create(ChildKind, FishRandom);
            Child.Sex = DarkCloud2Fish.Sexes.Male;
            if (FishRandom.Next(2) != 0)
            {
                Child.Sex = DarkCloud2Fish.Sexes.Female;
            }

            Child.Health = DarkCloud2Fish.FullHealth;
            Child.Fatigue = 0;
            Child.Size = FirstFish.Size / 2 + SecondFish.Size / 2;
            Child.Weight = (int)(Child.Size * (WeightRate + (float)FishRandom.NextDouble() * WeightRange));
            for (int S = 0; S < DarkCloud2Fish.StatCount; ++S)
            {
                Child.ArrayStat[S] = CombineStat(FirstFish.ArrayStat[S], SecondFish.ArrayStat[S]);
            }

            Child.FeedsLeft = Math.Min(FeedsLimit, Math.Max(FirstFish.FeedsLeft, SecondFish.FeedsLeft) + ChildFeeds);
            Child.BreedFeedsLeft = ChildBreedFeeds;
            Child.Flags = DarkCloud2Fish.FlagRaised;
            Child.Variety = FirstFish.Variety;

            int FirstTotal = FirstFish.GetStatTotal();
            int SecondTotal = SecondFish.GetStatTotal();
            int ChildColor = GetParentColor(First);
            if (FirstTotal < SecondTotal || (FirstTotal == SecondTotal && FishRandom.Next(2) != 0))
            {
                ChildColor = GetParentColor(Second);
            }

            if (ChildColor == GetOwnColor(ChildKind.ItemNumber))
            {
                ChildColor = 0;
            }

            Child.Color = ChildColor;
            Child.LimitStats(FishRandom);
            First.Clear();
            First.ItemNumber = ChildKind.ItemNumber;
            First.Count = 1;
            First.Fish.Copy(Child);
            Second.Clear();
        }
    }
}
