using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class ForestLod
    {
        private readonly struct FoliageSurfaceCell : IEquatable<FoliageSurfaceCell>
        {
            public readonly int X;
            public readonly int Y;
            public readonly int Z;
            public readonly int NormalX;
            public readonly int NormalY;
            public readonly int NormalZ;

            public FoliageSurfaceCell(int X, int Y, int Z, int NormalX, int NormalY, int NormalZ)
            {
                this.X = X;
                this.Y = Y;
                this.Z = Z;
                this.NormalX = NormalX;
                this.NormalY = NormalY;
                this.NormalZ = NormalZ;
            }

            public bool Equals(FoliageSurfaceCell OtherCell)
            {
                return X == OtherCell.X && Y == OtherCell.Y && Z == OtherCell.Z && NormalX == OtherCell.NormalX && NormalY == OtherCell.NormalY && NormalZ == OtherCell.NormalZ;
            }

            public override int GetHashCode()
            {
                return HashCode.Combine(X, Y, Z, NormalX, NormalY, NormalZ);
            }
        }

        sealed class FoliageCard
        {
            public readonly List<int> ListIndices;
            public Vector3 Minimum;
            public Vector3 Maximum;
            public Vector3 Normal;
            public float Area;

            public FoliageCard()
            {
                ListIndices = new List<int>();
                Minimum = new Vector3(float.MaxValue);
                Maximum = new Vector3(float.MinValue);
            }

        }

        // Leaf textures encode the silhouette. Never weld vertices from separate
        // cards: that changes their UVs and can turn a full leaf into a sliver.
        public static void SplitFoliage(Vector3[] ArrayPositions, int[] ArrayIndices, out int[] ArrayDetail, out int[] ArrayFar)
        {
            List<FoliageCard> ListCards = GetFoliageCards(ArrayPositions, ArrayIndices);
            ArrayDetail = GetFoliageIndices(ListCards, 32);
            ArrayFar = GetFoliageIndices(ListCards, 16);
            if (ArrayDetail.Length >= ArrayIndices.Length)
            {
                ArrayDetail = null;
            }
            if (ArrayFar.Length >= ArrayIndices.Length)
            {
                ArrayFar = ArrayDetail;
            }
            else if (ArrayDetail != null && ArrayFar.Length > ArrayDetail.Length)
            {
                ArrayFar = ArrayDetail;
            }
        }

        static List<FoliageCard> GetFoliageCards(Vector3[] ArrayPositions, int[] ArrayIndices)
        {
            int[] ArrayParents = new int[ArrayPositions.Length];
            for (int P = 0; P < ArrayParents.Length; P++)
            {
                ArrayParents[P] = P;
            }
            for (int I = 0; I < ArrayIndices.Length; I += 3)
            {
                int Root = GetRoot(ArrayParents, ArrayIndices[I]);
                ArrayParents[GetRoot(ArrayParents, ArrayIndices[I + 1])] = Root;
                ArrayParents[GetRoot(ArrayParents, ArrayIndices[I + 2])] = Root;
            }
            Dictionary<int, FoliageCard> DicCards = new Dictionary<int, FoliageCard>();
            List<FoliageCard> ListCards = new List<FoliageCard>();
            for (int I = 0; I < ArrayIndices.Length; I += 3)
            {
                int Root = GetRoot(ArrayParents, ArrayIndices[I]);
                FoliageCard Card;
                if (!DicCards.TryGetValue(Root, out Card))
                {
                    Card = new FoliageCard();
                    DicCards.Add(Root, Card);
                    ListCards.Add(Card);
                }
                for (int C = 0; C < 3; C++)
                {
                    int Vertex = ArrayIndices[I + C];
                    Card.ListIndices.Add(Vertex);
                    Card.Minimum = Vector3.Min(Card.Minimum, ArrayPositions[Vertex]);
                    Card.Maximum = Vector3.Max(Card.Maximum, ArrayPositions[Vertex]);
                }
                Vector3 Normal = Vector3.Cross(ArrayPositions[ArrayIndices[I + 1]] - ArrayPositions[ArrayIndices[I]], ArrayPositions[ArrayIndices[I + 2]] - ArrayPositions[ArrayIndices[I]]);
                Card.Normal += Normal;
                Card.Area += Normal.Length();
            }
            return ListCards;
        }

        static int GetRoot(int[] ArrayParents, int Vertex)
        {
            while (ArrayParents[Vertex] != Vertex)
            {
                ArrayParents[Vertex] = ArrayParents[ArrayParents[Vertex]];
                Vertex = ArrayParents[Vertex];
            }
            return Vertex;
        }

        static int[] GetFoliageIndices(List<FoliageCard> ListCards, int Cells)
        {
            Vector3 Minimum = new Vector3(float.MaxValue);
            Vector3 Maximum = new Vector3(float.MinValue);
            foreach (FoliageCard Card in ListCards)
            {
                Minimum = Vector3.Min(Minimum, Card.Minimum);
                Maximum = Vector3.Max(Maximum, Card.Maximum);
            }
            Vector3 Span = Maximum - Minimum;
            float Step = Math.Max(0.000001f, Math.Max(Span.X, Math.Max(Span.Y, Span.Z)) / Cells);
            Dictionary<FoliageSurfaceCell, FoliageCard> DicRepresentatives = new Dictionary<FoliageSurfaceCell, FoliageCard>();
            HashSet<FoliageCard> SelectedCards = new HashSet<FoliageCard>();
            foreach (FoliageCard Card in ListCards)
            {
                // Preserve connected branch meshes, ambiguous two-sided topology,
                // and the crown's extrema. Reduction only removes redundant cards.
                if (Card.ListIndices.Count > 36 || Card.Normal.LengthSquared() < 0.000000001f || Card.Minimum.X == Minimum.X || Card.Minimum.Y == Minimum.Y || Card.Minimum.Z == Minimum.Z
                    || Card.Maximum.X == Maximum.X || Card.Maximum.Y == Maximum.Y || Card.Maximum.Z == Maximum.Z)
                {
                    SelectedCards.Add(Card);
                    continue;
                }
                Vector3 Center = ((Card.Minimum + Card.Maximum) * 0.5f - Minimum) / Step;
                Vector3 Normal = Vector3.Normalize(Card.Normal);
                FoliageSurfaceCell Cell = new FoliageSurfaceCell(Convert.ToInt32(Math.Floor(Center.X)), Convert.ToInt32(Math.Floor(Center.Y)), Convert.ToInt32(Math.Floor(Center.Z)), Convert.ToInt32(Normal.X * 4f), Convert.ToInt32(Normal.Y * 4f), Convert.ToInt32(Normal.Z * 4f));
                FoliageCard Previous;
                if (!DicRepresentatives.TryGetValue(Cell, out Previous) || Card.Area > Previous.Area)
                {
                    DicRepresentatives[Cell] = Card;
                }
            }
            foreach (FoliageCard Card in DicRepresentatives.Values)
            {
                SelectedCards.Add(Card);
            }
            List<int> ListResult = new List<int>();
            // Keep authored order and every index/UV on each retained card.
            foreach (FoliageCard Card in ListCards)
            {
                if (SelectedCards.Contains(Card))
                {
                    ListResult.AddRange(Card.ListIndices);
                }
            }
            return ListResult.ToArray();
        }

        // Spatial vertex clustering covers the entire model. The old LOD kept
        // selected triangle bins, which removed whole regions of a tree.
        public static void Split(Vector3[] ArrayPositions, int[] ArrayIndices, out int[] ArrayDetail, out int[] ArrayFar)
        {
            ArrayDetail = null;
            ArrayFar = null;
            if (ArrayPositions == null || ArrayIndices == null || ArrayIndices.Length < 192)
            {
                return;
            }

            int[] ArrayMedium = MeshSimplification.Simplify(ArrayPositions, ArrayIndices, 32);
            int[] ArrayDistant = MeshSimplification.Simplify(ArrayPositions, ArrayIndices, 16);
            if (ArrayMedium.Length > 0 && ArrayMedium.Length < ArrayIndices.Length)
            {
                ArrayDetail = ArrayMedium;
            }

            int[] ArrayDetailIndices = ArrayDetail;
            if (ArrayDetailIndices == null)
            {
                ArrayDetailIndices = ArrayIndices;
            }
            if (ArrayDistant.Length > 0 && ArrayDistant.Length < ArrayDetailIndices.Length)
            {
                ArrayFar = ArrayDistant;
            }
            else
            {
                ArrayFar = ArrayDetail;
            }
        }

    }
}
