using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Low tree setting's leaf levels, built as SpeedTree builds its leaf levels (SpeedTreeLeafReduction): each level pairs the cards
    // of the level before, each with the closest free card after it, and merges each pair into one card that grows by the level's size
    // increase. Cards left without a pair are dropped. The pack trees carry no drop chance, so no pair is dropped at random. The levels
    // share one vertex list.
    public sealed class FacingLeafLevels
    {
        public const int LevelCount = 3;
        // The merges before the first drawn level. Facing cards always show their whole face, so they cover about twice the screen of
        // the authored cards. Two merges leave about four tenths of the cards, which keeps the near trees below the Full setting's cost.
        private const int FirstDrawnMerge = 2;
        // How much a merged card grows per merge, from its authored size. The leaves pass is bound by the pixels it covers, so the merged
        // cards keep their size and each level covers less than the one before.
        private const float SizeIncrease = 0f;
        // SpeedTree pairs leaves within ten times the largest leaf's reach.
        private const float PairDistanceScale = 10f;
        private const int NoPair = -1;

        public readonly List<FacingLeafVertex> ListVertex;
        // The triangles of the drawn levels, as indices into ListVertex.
        public readonly List<int[]> ListLevelIndices;

        public FacingLeafLevels(List<FacingLeafCard> ListAuthoredCard)
        {
            ListVertex = new List<FacingLeafVertex>();
            ListLevelIndices = new List<int[]>();
            float LargestSide = 0f;
            foreach (FacingLeafCard AuthoredCard in ListAuthoredCard)
            {
                if (AuthoredCard.Side > LargestSide)
                {
                    LargestSide = AuthoredCard.Side;
                }
            }

            float PairDistance = LargestSide * PairDistanceScale;
            List<FacingLeafCard> ListLevelCard = ListAuthoredCard;
            for (int M = 1; M < FirstDrawnMerge + LevelCount; M++)
            {
                List<FacingLeafCard> ListMergedCard = GetMergedCards(ListLevelCard, PairDistance);
                // A part too small to pair keeps its cards.
                if (ListMergedCard.Count > 0)
                {
                    ListLevelCard = ListMergedCard;
                }

                if (M >= FirstDrawnMerge)
                {
                    ListLevelIndices.Add(AddLevel(ListLevelCard, 1f + M * SizeIncrease));
                }
            }
        }

        // Pairs each card with the closest card after it within PairDistance, and merges each pair. The search stops at the first card
        // already taken by an earlier pair, and a card taken as the second of a pair can still start its own pair.
        static List<FacingLeafCard> GetMergedCards(List<FacingLeafCard> ListSourceCard, float PairDistance)
        {
            List<FacingLeafCard> ListMergedCard = new List<FacingLeafCard>();
            bool[] ArrayTaken = new bool[ListSourceCard.Count];
            for (int C = 0; C < ListSourceCard.Count; C++)
            {
                FacingLeafCard FirstCard = ListSourceCard[C];
                float ClosestDistance = float.MaxValue;
                int ClosestIndex = NoPair;
                for (int N = C + 1; N < ListSourceCard.Count; N++)
                {
                    if (ArrayTaken[N])
                    {
                        break;
                    }

                    float Distance = Vector3.Distance(FirstCard.Center, ListSourceCard[N].Center);
                    if (Distance < PairDistance && Distance < ClosestDistance)
                    {
                        ClosestDistance = Distance;
                        ClosestIndex = N;
                    }
                }

                if (ClosestIndex != NoPair)
                {
                    ArrayTaken[ClosestIndex] = true;
                    ListMergedCard.Add(FirstCard.GetMerged(ListSourceCard[ClosestIndex]));
                }
            }

            return ListMergedCard;
        }

        // Adds the level's cards to ListVertex with their corners grown by SizeScale, and returns the level's indices.
        int[] AddLevel(List<FacingLeafCard> ListLevelCard, float SizeScale)
        {
            List<int> ListIndex = new List<int>();
            foreach (FacingLeafCard LevelCard in ListLevelCard)
            {
                int FirstVertex = ListVertex.Count;
                foreach (FacingLeafVertex CardVertex in LevelCard.ListVertex)
                {
                    FacingLeafVertex PlacedVertex = CardVertex;
                    PlacedVertex.Center = LevelCard.Center;
                    PlacedVertex.Corner = CardVertex.Corner * SizeScale;
                    ListVertex.Add(PlacedVertex);
                }

                foreach (int CardIndex in LevelCard.ListTriangleIndex)
                {
                    ListIndex.Add(FirstVertex + CardIndex);
                }
            }

            return ListIndex.ToArray();
        }
    }
}
