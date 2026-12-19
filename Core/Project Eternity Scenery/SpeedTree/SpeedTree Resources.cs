using System;
using System.Collections.Generic;
using System.Numerics;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// A grown tree as the game turns it into its SpeedTree resources (825EF998): one vertex list for the branches and fronds, one for the leaf cards,
    /// one for the leaf meshes, a single index list, and the range each level of detail draws. The game fills them leaves first, then the billboard indices,
    /// branches and fronds. The light map of a SpeedTree component holds one sample per vertex of these lists, in this order: branches and fronds,
    /// leaf cards, the twelve billboard vertices, leaf meshes.
    /// </summary>
    public sealed class SpeedTreeResources
    {
        /// <summary>
        /// The leaf angles the game asks its wind for (82863190 from 825EF998); a leaf's angle index is its place in its level modulo this count.
        /// </summary>
        public const int LeafAngleCount = 3;

        public const int BillboardVertexCount = 12;

        private const float CardPivotCenter = 0.5f;
        private const float RadiansPerDegree = 0.01745329238474369f;

        /// <summary>
        /// The billboard indices the game adds before the branches (825F1B80): two triangles for each of its three billboards.
        /// </summary>
        private static readonly int[] ArrayBillboardIndex;

        public readonly List<SpeedTreeVertex> ListBranchVertex;
        public readonly List<SpeedTreeLeafCardVertex> ListLeafCardVertex;
        public readonly List<SpeedTreeMeshLeafVertex> ListMeshLeafVertex;
        public readonly List<int> ListIndex;
        public readonly List<SpeedTreeDrawRange> ListBranchRange;
        public readonly List<SpeedTreeDrawRange> ListFrondRange;
        public readonly List<SpeedTreeDrawRange> ListLeafCardRange;
        public readonly List<SpeedTreeDrawRange> ListMeshLeafRange;
        public readonly SpeedTreeDrawRange BillboardRange;

        static SpeedTreeResources()
        {
            ArrayBillboardIndex = new int[] { 0, 1, 2, 0, 2, 3, 4, 5, 6, 4, 6, 7, 8, 9, 10, 8, 10, 11 };
        }

        public SpeedTreeResources()
        {
            ListBranchVertex = new List<SpeedTreeVertex>();
            ListLeafCardVertex = new List<SpeedTreeLeafCardVertex>();
            ListMeshLeafVertex = new List<SpeedTreeMeshLeafVertex>();
            ListIndex = new List<int>();
            ListBranchRange = new List<SpeedTreeDrawRange>();
            ListFrondRange = new List<SpeedTreeDrawRange>();
            ListLeafCardRange = new List<SpeedTreeDrawRange>();
            ListMeshLeafRange = new List<SpeedTreeDrawRange>();
            BillboardRange = new SpeedTreeDrawRange();
        }

        /// <summary>
        /// Fills the lists from a grown tree. Sink is the SpeedTree's Sink property, taken off every Z. The leaves are built when the first level has some,
        /// the branches and fronds when their first level draws a triangle (82865168, 82865218, 828652B0).
        /// </summary>
        public void Build(SpeedTreeGrowth Growth, float Sink)
        {
            List<SpeedTreeLeafLod> ListLeafLod = Growth.LeafGeometry.ListLod;
            if (ListLeafLod.Count > 0 && ListLeafLod[0].ListLeaf.Count > 0)
            {
                foreach (SpeedTreeLeafLod ActiveLod in ListLeafLod)
                {
                    ListLeafCardRange.Add(AddLeafCards(ActiveLod, Sink));
                    ListMeshLeafRange.Add(AddMeshLeaves(ActiveLod, Sink));
                }
            }

            BillboardRange.FirstIndex = ListIndex.Count;
            BillboardRange.TriangleCount = ArrayBillboardIndex.Length / 3;
            BillboardRange.MinVertex = 0;
            BillboardRange.MaxVertex = BillboardVertexCount - 1;
            ListIndex.AddRange(ArrayBillboardIndex);
            AddIndexedGeometry(Growth.BranchGeometry, Sink, ListBranchRange);
            AddIndexedGeometry(Growth.FrondGeometry.Geometry, Sink, ListFrondRange);
        }

        /// <summary>
        /// Adds four vertices and two triangles for each leaf of a level drawn as a card (825F0A28).
        /// </summary>
        private SpeedTreeDrawRange AddLeafCards(SpeedTreeLeafLod ActiveLod, float Sink)
        {
            SpeedTreeDrawRange NewRange = new SpeedTreeDrawRange();
            NewRange.FirstIndex = ListIndex.Count;
            NewRange.MinVertex = Convert.ToUInt32(ListLeafCardVertex.Count);
            for (int L = 0; L < ActiveLod.ListLeaf.Count; ++L)
            {
                SpeedTreeLeaf ActiveLeaf = ActiveLod.ListLeaf[L];
                SpeedTreeLeafCard ActiveCard = ActiveLod.GetCard(ActiveLeaf);
                if (ActiveCard.HasMesh)
                {
                    continue;
                }

                int FirstVertex = ListLeafCardVertex.Count;
                for (int C = 0; C < SpeedTreeLeafCard.CornerCount; ++C)
                {
                    SpeedTreeLeafCardVertex NewVertex = new SpeedTreeLeafCardVertex();
                    SetLeafVertex(NewVertex, ActiveLod, ActiveLeaf, Sink);
                    NewVertex.TangentX = SpeedTreeVertex.GetPackedNormal(ActiveLeaf.ArrayCornerTangent[C]);
                    NewVertex.TangentY = SpeedTreeVertex.GetPackedNormal(ActiveLeaf.ArrayCornerBinormal[C]);
                    NewVertex.TangentZ = SpeedTreeVertex.GetPackedNormal(ActiveLeaf.ArrayCornerNormal[C]);
                    NewVertex.Texcoord = ActiveCard.ArrayCornerTexcoord[C];
                    NewVertex.CardSize = new Vector2(ActiveCard.Width, ActiveCard.Height);
                    NewVertex.CardPivot = new Vector2(ActiveCard.PivotX - CardPivotCenter, ActiveCard.PivotY - CardPivotCenter);
                    NewVertex.CardAngles = new Vector2(ActiveCard.FirstAngleOffset * RadiansPerDegree, ActiveCard.SecondAngleOffset * RadiansPerDegree);
                    NewVertex.LeafAngleIndex = Convert.ToSingle(L % LeafAngleCount);
                    NewVertex.Corner = Convert.ToSingle(C);
                    ListLeafCardVertex.Add(NewVertex);
                }

                ListIndex.Add(FirstVertex);
                ListIndex.Add(FirstVertex + 1);
                ListIndex.Add(FirstVertex + 2);
                ListIndex.Add(FirstVertex);
                ListIndex.Add(FirstVertex + 2);
                ListIndex.Add(FirstVertex + 3);
            }

            NewRange.TriangleCount = (ListIndex.Count - NewRange.FirstIndex) / 3;
            NewRange.MaxVertex = uint.MaxValue;
            if (ListLeafCardVertex.Count > 0)
            {
                NewRange.MaxVertex = Convert.ToUInt32(ListLeafCardVertex.Count - 1);
            }

            return NewRange;
        }

        /// <summary>
        /// Adds the mesh of each leaf of a level drawn with a leaf mesh (825F0A28): a vertex for each mesh vertex at the leaf's center,
        /// its tangent basis turned into the leaf's frame, and the mesh's triangles.
        /// </summary>
        private SpeedTreeDrawRange AddMeshLeaves(SpeedTreeLeafLod ActiveLod, float Sink)
        {
            SpeedTreeDrawRange NewRange = new SpeedTreeDrawRange();
            NewRange.FirstIndex = ListIndex.Count;
            NewRange.MinVertex = Convert.ToUInt32(ListMeshLeafVertex.Count);
            for (int L = 0; L < ActiveLod.ListLeaf.Count; ++L)
            {
                SpeedTreeLeaf ActiveLeaf = ActiveLod.ListLeaf[L];
                SpeedTreeLeafCard ActiveCard = ActiveLod.GetCard(ActiveLeaf);
                if (!ActiveCard.HasMesh)
                {
                    continue;
                }

                SpeedTreeLeafCardMesh CardMesh = ActiveCard.Mesh;
                Vector3 LeafNormal = ActiveLeaf.ArrayCornerNormal[0];
                Vector3 LeafBinormal = ActiveLeaf.ArrayCornerBinormal[0];
                Vector3 LeafTangent = ActiveLeaf.ArrayCornerTangent[0];
                int FirstVertex = ListMeshLeafVertex.Count;
                for (int V = 0; V < CardMesh.ListPosition.Count; ++V)
                {
                    SpeedTreeMeshLeafVertex NewVertex = new SpeedTreeMeshLeafVertex();
                    SetLeafVertex(NewVertex, ActiveLod, ActiveLeaf, Sink);
                    NewVertex.TangentZ = SpeedTreeVertex.GetPackedNormal(GetLeafFrameVector(CardMesh.ListNormal[V], LeafNormal, LeafBinormal, LeafTangent));
                    NewVertex.TangentY = SpeedTreeVertex.GetPackedNormal(GetLeafFrameVector(CardMesh.ListBinormal[V], LeafNormal, LeafBinormal, LeafTangent));
                    NewVertex.TangentX = SpeedTreeVertex.GetPackedNormal(GetLeafFrameVector(CardMesh.ListTangent[V], LeafNormal, LeafBinormal, LeafTangent));
                    NewVertex.Texcoord = CardMesh.ListTexcoord[V];
                    NewVertex.MeshOffset = CardMesh.ListPosition[V];
                    NewVertex.LeafAngleIndex = Convert.ToSingle(L % LeafAngleCount);
                    NewVertex.FrameX = new Vector3(LeafTangent.X, LeafBinormal.X, LeafNormal.X);
                    NewVertex.FrameZ = new Vector3(LeafTangent.Z, LeafBinormal.Z, LeafNormal.Z);
                    ListMeshLeafVertex.Add(NewVertex);
                }

                foreach (int MeshIndex in CardMesh.ListIndex)
                {
                    ListIndex.Add(MeshIndex + FirstVertex);
                }
            }

            NewRange.TriangleCount = (ListIndex.Count - NewRange.FirstIndex) / 3;
            NewRange.MaxVertex = uint.MaxValue;
            if (ListMeshLeafVertex.Count > 0)
            {
                NewRange.MaxVertex = Convert.ToUInt32(ListMeshLeafVertex.Count - 1);
            }

            return NewRange;
        }

        /// <summary>
        /// The leaf's center as position, without the sink, and its wind.
        /// </summary>
        private static void SetLeafVertex(SpeedTreeVertex NewVertex, SpeedTreeLeafLod ActiveLod, SpeedTreeLeaf ActiveLeaf, float Sink)
        {
            NewVertex.Position = new Vector3(ActiveLeaf.Position.X, ActiveLeaf.Position.Y, ActiveLeaf.Position.Z - Sink);
            NewVertex.PrimaryWindMatrix = Convert.ToSingle(ActiveLod.GetPrimaryWindMatrix(ActiveLeaf));
            NewVertex.PrimaryWindWeight = ActiveLod.GetPrimaryWindWeight(ActiveLeaf);
            NewVertex.SecondaryWindMatrix = Convert.ToSingle(ActiveLod.GetSecondaryWindMatrix(ActiveLeaf));
            NewVertex.SecondaryWindWeight = ActiveLod.GetSecondaryWindWeight(ActiveLeaf);
        }

        /// <summary>
        /// A mesh vector in the leaf's frame: its X along the leaf's tangent, Y along the binormal and Z along the normal, summed with the game's fused
        /// multiply-adds in the game's order (825F0A28).
        /// </summary>
        private static Vector3 GetLeafFrameVector(Vector3 Value, Vector3 LeafNormal, Vector3 LeafBinormal, Vector3 LeafTangent)
        {
            float X = MathF.FusedMultiplyAdd(Value.Y, LeafBinormal.X, MathF.FusedMultiplyAdd(Value.X, LeafTangent.X, Value.Z * LeafNormal.X));
            float Y = MathF.FusedMultiplyAdd(LeafTangent.Y, Value.X, MathF.FusedMultiplyAdd(Value.Z, LeafNormal.Y, Value.Y * LeafBinormal.Y));
            float Z = MathF.FusedMultiplyAdd(LeafTangent.Z, Value.X, MathF.FusedMultiplyAdd(Value.Z, LeafNormal.Z, Value.Y * LeafBinormal.Z));
            return new Vector3(X, Y, Z);
        }

        /// <summary>
        /// Adds the vertices of the branch or frond geometry and, for each level of detail, the triangles of its strips (825F0438),
        /// when its first level draws a triangle.
        /// </summary>
        private void AddIndexedGeometry(SpeedTreeIndexedGeometry Geometry, float Sink, List<SpeedTreeDrawRange> ListRange)
        {
            if (Geometry.ListLod.Count == 0 || Geometry.ListLod[0].GetTriangleCount() == 0)
            {
                return;
            }

            int FirstVertex = ListBranchVertex.Count;
            List<Vector2> ListBaseTexcoord = Geometry.ListTexcoordLayer[0];
            for (int V = 0; V < Geometry.ListPosition.Count; ++V)
            {
                SpeedTreeVertex NewVertex = new SpeedTreeVertex();
                Vector3 Position = Geometry.ListPosition[V];
                NewVertex.Position = new Vector3(Position.X, Position.Y, Position.Z - Sink);
                NewVertex.TangentZ = SpeedTreeVertex.GetPackedNormal(Geometry.ListNormal[V]);
                NewVertex.TangentY = SpeedTreeVertex.GetPackedNormal(Geometry.ListTangent[V]);
                NewVertex.TangentX = SpeedTreeVertex.GetPackedNormal(Geometry.ListBinormal[V]);
                NewVertex.Texcoord = ListBaseTexcoord[V];
                NewVertex.PrimaryWindMatrix = Convert.ToSingle(Geometry.ListPrimaryWindMatrix[V]);
                NewVertex.PrimaryWindWeight = Geometry.ListPrimaryWindWeight[V];
                NewVertex.SecondaryWindMatrix = Convert.ToSingle(Geometry.ListSecondaryWindMatrix[V]);
                NewVertex.SecondaryWindWeight = Geometry.ListSecondaryWindWeight[V];
                ListBranchVertex.Add(NewVertex);
            }

            foreach (SpeedTreeGeometryLod ActiveLod in Geometry.ListLod)
            {
                SpeedTreeDrawRange NewRange = new SpeedTreeDrawRange();
                NewRange.FirstIndex = ListIndex.Count;
                NewRange.MinVertex = uint.MaxValue;
                NewRange.MaxVertex = 0;
                for (int S = 0; S < ActiveLod.ListStripLength.Count; ++S)
                {
                    AddStripTriangles(ActiveLod, S, FirstVertex, NewRange);
                }

                ListRange.Add(NewRange);
            }
        }

        /// <summary>
        /// Adds the triangles of one strip (825F3790): each new index makes a triangle with the two before it, every other one wound the other way,
        /// the first one reversed, and triangles that repeat an index are skipped.
        /// </summary>
        private void AddStripTriangles(SpeedTreeGeometryLod ActiveLod, int Strip, int FirstVertex, SpeedTreeDrawRange ActiveRange)
        {
            int StripStart = ActiveLod.ListStripStart[Strip];
            int StripLength = ActiveLod.ListStripLength[Strip];
            if (StripLength < 3)
            {
                return;
            }

            List<int> ListStripIndex = ActiveLod.ListStripIndex;
            int FirstCorner = 0;
            int SecondCorner = ListStripIndex[StripStart];
            int ThirdCorner = ListStripIndex[StripStart + 1];
            bool IsReversed = false;
            for (int I = StripStart + 2; I < StripStart + StripLength; ++I)
            {
                FirstCorner = SecondCorner;
                SecondCorner = ThirdCorner;
                ThirdCorner = ListStripIndex[I];
                IsReversed = !IsReversed;
                if (FirstCorner == SecondCorner || SecondCorner == ThirdCorner || FirstCorner == ThirdCorner)
                {
                    continue;
                }

                if (IsReversed)
                {
                    AddTriangleIndex(SecondCorner + FirstVertex, ActiveRange);
                    AddTriangleIndex(FirstCorner + FirstVertex, ActiveRange);
                }
                else
                {
                    AddTriangleIndex(FirstCorner + FirstVertex, ActiveRange);
                    AddTriangleIndex(SecondCorner + FirstVertex, ActiveRange);
                }

                AddTriangleIndex(ThirdCorner + FirstVertex, ActiveRange);
                ++ActiveRange.TriangleCount;
            }
        }

        private void AddTriangleIndex(int Index, SpeedTreeDrawRange ActiveRange)
        {
            ListIndex.Add(Index);
            uint UnsignedIndex = Convert.ToUInt32(Index & 0xFFFFFFFFL);
            if (UnsignedIndex < ActiveRange.MinVertex)
            {
                ActiveRange.MinVertex = UnsignedIndex;
            }

            if (UnsignedIndex > ActiveRange.MaxVertex)
            {
                ActiveRange.MaxVertex = UnsignedIndex;
            }
        }
    }
}
