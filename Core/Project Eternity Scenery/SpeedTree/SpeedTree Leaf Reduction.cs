using System;
using System.Collections.Generic;
using System.Numerics;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// The leaves of each level of detail (8287DF30): the first level keeps every leaf, and each next level pairs the leaves of the level before
    /// with the closest free leaf after them, then merges each pair into one leaf unless a draw drops it. Leaves left without a pair are dropped.
    /// The game builds them only when the SPT does not store its own leaf levels.
    /// </summary>
    public sealed class SpeedTreeLeafReduction
    {
        private const float NoReach = -1f;
        private const float PairDistanceScale = 10f;
        private const float MergeBlend = 0.5f;
        private const float OriginCenter = 0.5f;
        private const int NoPair = -1;

        public readonly List<List<SpeedTreeLeaf>> ListLodLeaf;
        private readonly List<SpeedTreeLeafPair> ListPair;

        public SpeedTreeLeafReduction()
        {
            ListLodLeaf = new List<List<SpeedTreeLeaf>>();
            ListPair = new List<SpeedTreeLeafPair>();
        }

        /// <summary>
        /// Builds the leaf levels from the tree's leaves. Leaves are paired within ten times the largest collision reach of the leaf textures,
        /// or within 100 when the tree has no leaf texture. The merged leaves of level L sit where their card would if it grew by L times the size increase.
        /// </summary>
        public void Compute(SpeedTreeDefinition Definition, List<SpeedTreeLeaf> ListLeaf, SpeedTreeRandom Random)
        {
            ListLodLeaf.Clear();
            for (int L = 0; L < Definition.LeafLodCount; ++L)
            {
                ListLodLeaf.Add(new List<SpeedTreeLeaf>());
            }

            float LargestReach = GetLargestReach(Definition);
            if (LargestReach == NoReach)
            {
                LargestReach = PairDistanceScale;
            }

            if (ListLodLeaf.Count == 0)
            {
                return;
            }

            float PairDistance = LargestReach * PairDistanceScale;
            ListLodLeaf[0].AddRange(ListLeaf);
            for (int L = 1; L < ListLodLeaf.Count; ++L)
            {
                float SizeScale = Convert.ToSingle(Convert.ToDouble(L) * Convert.ToDouble(Definition.LeafLodSizeIncrease)) + 1f;
                PairLeaves(ListLodLeaf[L - 1], PairDistance);
                MergePairs(Definition, SizeScale, ListLodLeaf[L], Random);
            }
        }

        /// <summary>
        /// The largest collision reach of the leaf textures (their larger side times the collision scale), or NoReach without texture.
        /// </summary>
        private static float GetLargestReach(SpeedTreeDefinition Definition)
        {
            float LargestReach = NoReach;
            foreach (SpeedTreeLeafTexture ActiveTexture in Definition.Leaf.ListTexture)
            {
                Vector2 PlacementSize = ActiveTexture.GetPlacementSize(Definition.Size);
                float LargestSide = PlacementSize.X;
                if (LargestSide <= PlacementSize.Y)
                {
                    LargestSide = PlacementSize.Y;
                }

                float Reach = Definition.Leaf.CollisionScale * LargestSide;
                if (LargestReach < Reach)
                {
                    LargestReach = Reach;
                }
            }

            return LargestReach;
        }

        /// <summary>
        /// Pairs each leaf with the closest leaf after it within PairDistance (828993B0). The search stops at the first leaf already taken by an earlier pair,
        /// and a leaf taken as the second of a pair can still start its own pair.
        /// </summary>
        private void PairLeaves(List<SpeedTreeLeaf> ListSourceLeaf, float PairDistance)
        {
            ListPair.Clear();
            List<bool> ListTaken = new List<bool>();
            for (int L = 0; L < ListSourceLeaf.Count; ++L)
            {
                ListTaken.Add(false);
            }

            for (int L = 0; L < ListSourceLeaf.Count; ++L)
            {
                SpeedTreeLeaf FirstLeaf = ListSourceLeaf[L];
                float ClosestDistance = float.MaxValue;
                int ClosestIndex = NoPair;
                for (int N = L + 1; N < ListSourceLeaf.Count; ++N)
                {
                    if (ListTaken[N])
                    {
                        break;
                    }

                    float Distance = SpeedTreeVector.GetApproximateDistance(FirstLeaf.Position, ListSourceLeaf[N].Position);
                    if (!(Distance >= PairDistance) && !(Distance >= ClosestDistance))
                    {
                        ClosestDistance = Distance;
                        ClosestIndex = N;
                    }
                }

                if (ClosestIndex != NoPair)
                {
                    ListTaken[ClosestIndex] = true;
                    ListPair.Add(new SpeedTreeLeafPair(FirstLeaf, ListSourceLeaf[ClosestIndex]));
                }
            }
        }

        /// <summary>
        /// Merges each pair into a copy of its first leaf unless a draw in [0, 1] does not exceed the drop chance (82898EF8):
        /// the copy sits halfway between the two, raised by half its card's grown height times how far the card's origin is above its middle,
        /// and each corner takes the mean color of the two, dimmed again by the first leaf's dimming.
        /// </summary>
        private void MergePairs(SpeedTreeDefinition Definition, float SizeScale, List<SpeedTreeLeaf> ListTargetLeaf, SpeedTreeRandom Random)
        {
            foreach (SpeedTreeLeafPair ActivePair in ListPair)
            {
                float DropDraw = Random.GetUniform(0f, 1f);
                if (DropDraw <= Definition.LeafLodPairDropChance)
                {
                    continue;
                }

                SpeedTreeLeaf FirstLeaf = ActivePair.FirstLeaf;
                SpeedTreeLeaf SecondLeaf = ActivePair.SecondLeaf;
                SpeedTreeLeaf MergedLeaf = FirstLeaf.Copy();
                Vector3 MergedPosition = (SecondLeaf.Position + FirstLeaf.Position) * MergeBlend;
                SpeedTreeLeafTexture LeafTexture = Definition.Leaf.ListTexture[(FirstLeaf.TextureIndex & 0xff) >> 1];
                Vector2 PlacementSize = LeafTexture.GetPlacementSize(Definition.Size);
                float Lift = PlacementSize.Y * SizeScale;
                Lift = Lift * MergeBlend;
                Lift = Lift * (LeafTexture.Origin.Y - OriginCenter);
                MergedPosition.Z = MergedPosition.Z + Lift;
                MergedLeaf.Position = MergedPosition;
                for (int C = 0; C < SpeedTreeLeaf.CornerCount; ++C)
                {
                    Vector3 MergedColor = (SecondLeaf.GetCornerColor(C) + FirstLeaf.GetCornerColor(C)) * MergeBlend;
                    MergedLeaf.ArrayCornerColor[C] = SpeedTreeLeaf.GetPackedColor(MergedColor, MergedLeaf.Dimming);
                }

                ListTargetLeaf.Add(MergedLeaf);
            }
        }
    }
}
