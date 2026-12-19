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
            List<FoliageCard> ListFoliageCard = GetFoliageCards(ArrayPositions, ArrayIndices);
            ArrayDetail = GetFoliageIndices(ListFoliageCard, 32);
            ArrayFar = GetFoliageIndices(ListFoliageCard, 16);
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

        // The authored cards of a leaf part for the Low tree setting: each corner keeps its place on its card around the card's center,
        // so the vertex shader can turn the whole card to face the eye.
        public static List<FacingLeafCard> GetFacingLeafCards(Vector3[] ArrayPositions, Vector3[] ArrayNormals, Vector2[] ArrayUv, float[] ArrayOcclusion, Vector4[] ArrayWind, int[] ArrayIndices)
        {
            List<FacingLeafCard> ListFacingCard = new List<FacingLeafCard>();
            foreach (FoliageCard LeafCard in GetFoliageCards(ArrayPositions, ArrayIndices))
            {
                FacingLeafCard FacingCard = new FacingLeafCard((LeafCard.Minimum + LeafCard.Maximum) * 0.5f);
                Vector3 AxisU;
                Vector3 AxisV;
                GetCardAxes(LeafCard, ArrayPositions, ArrayUv, out AxisU, out AxisV);
                Dictionary<int, int> DicCardIndexByVertex = new Dictionary<int, int>();
                Vector2 CornerMinimum = new Vector2(float.MaxValue);
                Vector2 CornerMaximum = new Vector2(float.MinValue);
                float OcclusionSum = 0f;
                foreach (int AuthoredVertex in LeafCard.ListIndices)
                {
                    int CardIndex;
                    if (!DicCardIndexByVertex.TryGetValue(AuthoredVertex, out CardIndex))
                    {
                        CardIndex = FacingCard.ListVertex.Count;
                        DicCardIndexByVertex.Add(AuthoredVertex, CardIndex);
                        Vector3 Offset = ArrayPositions[AuthoredVertex] - FacingCard.Center;
                        FacingLeafVertex CardVertex = new FacingLeafVertex();
                        CardVertex.Center = FacingCard.Center;
                        CardVertex.Normal = ArrayNormals[AuthoredVertex];
                        CardVertex.TextureCoordinate = ArrayUv[AuthoredVertex];
                        CardVertex.Corner = new Vector2(Vector3.Dot(Offset, AxisU), Vector3.Dot(Offset, AxisV));
                        CardVertex.Occlusion = ArrayOcclusion[AuthoredVertex];
                        CardVertex.Wind = ArrayWind[AuthoredVertex];
                        CornerMinimum = Vector2.Min(CornerMinimum, CardVertex.Corner);
                        CornerMaximum = Vector2.Max(CornerMaximum, CardVertex.Corner);
                        OcclusionSum += CardVertex.Occlusion;
                        FacingCard.ListVertex.Add(CardVertex);
                    }

                    FacingCard.ListTriangleIndex.Add(CardIndex);
                }

                Vector2 CornerSpan = CornerMaximum - CornerMinimum;
                FacingCard.Side = Math.Max(CornerSpan.X, CornerSpan.Y);
                FacingCard.MeanOcclusion = OcclusionSum / FacingCard.ListVertex.Count;
                ListFacingCard.Add(FacingCard);
            }

            return ListFacingCard;
        }

        // The card's directions of growing u and growing v, square to each other, read from its largest triangle. A triangle whose
        // texture has no span keeps its first edge as u.
        static void GetCardAxes(FoliageCard LeafCard, Vector3[] ArrayPositions, Vector2[] ArrayUv, out Vector3 AxisU, out Vector3 AxisV)
        {
            int LargestStart = 0;
            float LargestArea = -1f;
            for (int I = 0; I < LeafCard.ListIndices.Count; I += 3)
            {
                Vector3 Origin = ArrayPositions[LeafCard.ListIndices[I]];
                float Area = Vector3.Cross(ArrayPositions[LeafCard.ListIndices[I + 1]] - Origin, ArrayPositions[LeafCard.ListIndices[I + 2]] - Origin).LengthSquared();
                if (Area > LargestArea)
                {
                    LargestArea = Area;
                    LargestStart = I;
                }
            }

            int First = LeafCard.ListIndices[LargestStart];
            int Second = LeafCard.ListIndices[LargestStart + 1];
            int Third = LeafCard.ListIndices[LargestStart + 2];
            Vector3 EdgeB = ArrayPositions[Second] - ArrayPositions[First];
            Vector3 EdgeC = ArrayPositions[Third] - ArrayPositions[First];
            Vector2 UvB = ArrayUv[Second] - ArrayUv[First];
            Vector2 UvC = ArrayUv[Third] - ArrayUv[First];
            float Determinant = UvB.X * UvC.Y - UvC.X * UvB.Y;
            if (Math.Abs(Determinant) < 0.000000000001f)
            {
                AxisU = Vector3.Normalize(EdgeB);
                AxisV = Vector3.Normalize(Vector3.Cross(Vector3.Cross(EdgeB, EdgeC), AxisU));
                return;
            }

            Vector3 AlongU = (EdgeB * UvC.Y - EdgeC * UvB.Y) / Determinant;
            Vector3 AlongV = (EdgeC * UvB.X - EdgeB * UvC.X) / Determinant;
            AxisU = Vector3.Normalize(AlongU);
            AxisV = Vector3.Normalize(AlongV - AxisU * Vector3.Dot(AlongV, AxisU));
        }

        // Gives each leaf card's vertices their distance from the card's center, in the part's mesh units, and the card a phase
        // drawn from its center, for the leaves' flutter.
        public static void SetCardWind(Vector3[] ArrayPositions, int[] ArrayIndices, Vector4[] ArrayWind, float MeshScale)
        {
            foreach (FoliageCard LeafCard in GetFoliageCards(ArrayPositions, ArrayIndices))
            {
                Vector3 Center = (LeafCard.Minimum + LeafCard.Maximum) * 0.5f;
                float Phase = MathF.Sin(Vector3.Dot(Center, new Vector3(12.9898f, 78.233f, 37.719f))) * 43758.5453f;
                Phase -= MathF.Floor(Phase);
                foreach (int CardVertex in LeafCard.ListIndices)
                {
                    ArrayWind[CardVertex].Z = Vector3.Distance(ArrayPositions[CardVertex], Center) / MeshScale;
                    ArrayWind[CardVertex].W = Phase;
                }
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
            List<FoliageCard> ListFoliageCard = new List<FoliageCard>();
            for (int I = 0; I < ArrayIndices.Length; I += 3)
            {
                int Root = GetRoot(ArrayParents, ArrayIndices[I]);
                FoliageCard Card;
                if (!DicCards.TryGetValue(Root, out Card))
                {
                    Card = new FoliageCard();
                    DicCards.Add(Root, Card);
                    ListFoliageCard.Add(Card);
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
            return ListFoliageCard;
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

        static int[] GetFoliageIndices(List<FoliageCard> ListFoliageCard, int Cells)
        {
            Vector3 Minimum = new Vector3(float.MaxValue);
            Vector3 Maximum = new Vector3(float.MinValue);
            foreach (FoliageCard FoliageToMeasure in ListFoliageCard)
            {
                Minimum = Vector3.Min(Minimum, FoliageToMeasure.Minimum);
                Maximum = Vector3.Max(Maximum, FoliageToMeasure.Maximum);
            }
            Vector3 Span = Maximum - Minimum;
            float Step = Math.Max(0.000001f, Math.Max(Span.X, Math.Max(Span.Y, Span.Z)) / Cells);
            Dictionary<FoliageSurfaceCell, FoliageCard> DicRepresentatives = new Dictionary<FoliageSurfaceCell, FoliageCard>();
            HashSet<FoliageCard> SetRetainedFoliageCard = new HashSet<FoliageCard>();
            foreach (FoliageCard FoliageToEvaluate in ListFoliageCard)
            {
                // Preserve connected branch meshes, ambiguous two-sided topology,
                // and the crown's extrema. Reduction only removes redundant cards.
                if (FoliageToEvaluate.ListIndices.Count > 36 || FoliageToEvaluate.Normal.LengthSquared() < 0.000000001f || FoliageToEvaluate.Minimum.X == Minimum.X
                    || FoliageToEvaluate.Minimum.Y == Minimum.Y || FoliageToEvaluate.Minimum.Z == Minimum.Z
                    || FoliageToEvaluate.Maximum.X == Maximum.X || FoliageToEvaluate.Maximum.Y == Maximum.Y || FoliageToEvaluate.Maximum.Z == Maximum.Z)
                {
                    SetRetainedFoliageCard.Add(FoliageToEvaluate);
                    continue;
                }
                Vector3 Center = ((FoliageToEvaluate.Minimum + FoliageToEvaluate.Maximum) * 0.5f - Minimum) / Step;
                Vector3 Normal = Vector3.Normalize(FoliageToEvaluate.Normal);
                FoliageSurfaceCell Cell = new FoliageSurfaceCell(Convert.ToInt32(Math.Floor(Center.X)), Convert.ToInt32(Math.Floor(Center.Y)), Convert.ToInt32(Math.Floor(Center.Z)), Convert.ToInt32(Normal.X * 4f), Convert.ToInt32(Normal.Y * 4f), Convert.ToInt32(Normal.Z * 4f));
                FoliageCard Previous;
                if (!DicRepresentatives.TryGetValue(Cell, out Previous) || FoliageToEvaluate.Area > Previous.Area)
                {
                    DicRepresentatives[Cell] = FoliageToEvaluate;
                }
            }
            foreach (FoliageCard RepresentativeCard in DicRepresentatives.Values)
            {
                SetRetainedFoliageCard.Add(RepresentativeCard);
            }
            List<int> ListResult = new List<int>();
            // Keep authored order and every index/UV on each retained card.
            foreach (FoliageCard SourceFoliageCard in ListFoliageCard)
            {
                if (SetRetainedFoliageCard.Contains(SourceFoliageCard))
                {
                    ListResult.AddRange(SourceFoliageCard.ListIndices);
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
