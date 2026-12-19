using System;
using System.Collections.Generic;
using System.Numerics;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// The vertices and strips of the branches or the fronds as SpeedTreeRT's CIndexedGeometry gathers them before Finish (82885B40):
    /// each vertex's position, normal, tangent and binormal, its two wind weights with the wind matrix each one follows, its seven texture layers
    /// and the lowest detail it is drawn at, then the strips of each level of detail.
    /// The first texture layer is written at the vertex cursor, which lets the fronds rewrite it once their vertices are placed;
    /// frond geometry also keeps each vertex's frond texture and its first layer as given, before the flip, which the composite map moves into the texture's region.
    /// The game turns on SpeedTreeRT's texture flip when it starts (825EEF74), so every V is stored negated as 82886AD0 does with that setting.
    /// </summary>
    public sealed class SpeedTreeIndexedGeometry
    {
        public const int TextureLayerCount = 7;

        /// <summary>
        /// The wind matrices a vertex can follow, as the wind settings' constructor (82877F40) sets them; the game keeps them.
        /// </summary>
        private const int WindMatrixCount = 4;
        private const int FirstWindMatrix = 0;

        public readonly List<Vector3> ListPosition;
        public readonly List<Vector3> ListNormal;
        public readonly List<Vector3> ListTangent;
        public readonly List<Vector3> ListBinormal;
        public readonly List<float> ListPrimaryWindWeight;
        public readonly List<byte> ListPrimaryWindMatrix;
        public readonly List<float> ListSecondaryWindWeight;
        public readonly List<byte> ListSecondaryWindMatrix;
        public readonly List<List<Vector2>> ListTexcoordLayer;
        public readonly List<byte> ListTextureIndex;
        public readonly List<Vector2> ListRawBaseTexcoord;
        public readonly List<float> ListLodLimit;
        public readonly List<SpeedTreeGeometryLod> ListLod;
        public readonly bool IsTextureIndexKept;
        public int VertexCursor;

        public SpeedTreeIndexedGeometry(bool IsTextureIndexKept)
        {
            this.IsTextureIndexKept = IsTextureIndexKept;
            ListPosition = new List<Vector3>();
            ListNormal = new List<Vector3>();
            ListTangent = new List<Vector3>();
            ListBinormal = new List<Vector3>();
            ListPrimaryWindWeight = new List<float>();
            ListPrimaryWindMatrix = new List<byte>();
            ListSecondaryWindWeight = new List<float>();
            ListSecondaryWindMatrix = new List<byte>();
            ListTexcoordLayer = new List<List<Vector2>>();
            for (int L = 0; L < TextureLayerCount; ++L)
            {
                ListTexcoordLayer.Add(new List<Vector2>());
            }

            ListTextureIndex = new List<byte>();
            ListRawBaseTexcoord = new List<Vector2>();
            ListLodLimit = new List<float>();
            ListLod = new List<SpeedTreeGeometryLod>();
        }

        public void Clear()
        {
            ListPosition.Clear();
            ListNormal.Clear();
            ListTangent.Clear();
            ListBinormal.Clear();
            ListPrimaryWindWeight.Clear();
            ListPrimaryWindMatrix.Clear();
            ListSecondaryWindWeight.Clear();
            ListSecondaryWindMatrix.Clear();
            foreach (List<Vector2> ActiveLayer in ListTexcoordLayer)
            {
                ActiveLayer.Clear();
            }

            ListTextureIndex.Clear();
            ListRawBaseTexcoord.Clear();
            ListLodLimit.Clear();
            ListLod.Clear();
            VertexCursor = 0;
        }

        /// <summary>
        /// Replaces the levels of detail with LodCount empty ones (82888658).
        /// </summary>
        public void SetLodCount(int LodCount)
        {
            ListLod.Clear();
            for (int L = 0; L < LodCount; ++L)
            {
                ListLod.Add(new SpeedTreeGeometryLod());
            }
        }

        /// <summary>
        /// Adds a vertex position (82886758), drawn down to the lowest detail until a level of detail limits it.
        /// </summary>
        public void AddPosition(Vector3 Position)
        {
            ListPosition.Add(Position);
            ListLodLimit.Add(1f);
        }

        /// <summary>
        /// Adds a vertex normal (82886828).
        /// </summary>
        public void AddNormal(Vector3 Normal)
        {
            ListNormal.Add(Normal);
        }

        /// <summary>
        /// Adds a vertex tangent (82886A68).
        /// </summary>
        public void AddTangent(Vector3 Tangent)
        {
            ListTangent.Add(Tangent);
        }

        /// <summary>
        /// Adds a vertex binormal (82886A00).
        /// </summary>
        public void AddBinormal(Vector3 Binormal)
        {
            ListBinormal.Add(Binormal);
        }

        /// <summary>
        /// Adds the vertex's primary wind weight and matrix (828868C0) from the section's weight and the wind index of its branch.
        /// </summary>
        public void AddPrimaryWind(float SectionWindWeight, int WindIndex)
        {
            ListPrimaryWindWeight.Add(GetVertexWindWeight(SectionWindWeight));
            ListPrimaryWindMatrix.Add(GetWindMatrix(WindIndex));
        }

        /// <summary>
        /// Adds the vertex's secondary wind weight and matrix (82886960).
        /// </summary>
        public void AddSecondaryWind(float SectionWindWeight, int WindIndex)
        {
            ListSecondaryWindWeight.Add(GetVertexWindWeight(SectionWindWeight));
            ListSecondaryWindMatrix.Add(GetWindMatrix(WindIndex));
        }

        /// <summary>
        /// Adds a vertex's texture coordinates on one of the layers after the first (82886AD0).
        /// </summary>
        public void AddTexcoord(int Layer, Vector2 Texcoord)
        {
            ListTexcoordLayer[Layer].Add(GetFlippedTexcoord(Texcoord));
        }

        /// <summary>
        /// Sets the first layer's texture coordinates of the vertex at the cursor (82886AD0 with layer 0), adding the vertex's entry when the cursor reaches the end,
        /// and with it the frond texture when the geometry keeps them.
        /// </summary>
        public void SetBaseTexcoord(Vector2 Texcoord, byte TextureIndex)
        {
            List<Vector2> ListBaseTexcoord = ListTexcoordLayer[0];
            if (VertexCursor == ListBaseTexcoord.Count)
            {
                ListBaseTexcoord.Add(Vector2.Zero);
                if (IsTextureIndexKept)
                {
                    ListTextureIndex.Add(0);
                    ListRawBaseTexcoord.Add(Vector2.Zero);
                }
            }

            if (IsTextureIndexKept)
            {
                ListTextureIndex[VertexCursor] = TextureIndex;
                ListRawBaseTexcoord[VertexCursor] = Texcoord;
            }

            ListBaseTexcoord[VertexCursor] = GetFlippedTexcoord(Texcoord);
        }

        /// <summary>
        /// Moves the first layer of every vertex drawn with TextureIndex into a region of the composite map (82889120, 82887828), from the coordinates as given:
        /// U between the first and second corner, V between the first and third. The game negates the region's V, computes, negates the result and stores it
        /// negated once more, which leaves the value as computed.
        /// </summary>
        public void MapBaseTexcoordsToRegion(byte TextureIndex, Vector2[] ArrayRegionCorner)
        {
            float FirstU = ArrayRegionCorner[0].X;
            float SecondU = ArrayRegionCorner[1].X;
            float FirstV = -ArrayRegionCorner[0].Y;
            float ThirdV = -ArrayRegionCorner[2].Y;
            List<Vector2> ListBaseTexcoord = ListTexcoordLayer[0];
            for (int V = 0; V < ListPosition.Count; ++V)
            {
                if (ListTextureIndex[V] != TextureIndex)
                {
                    continue;
                }

                Vector2 RawTexcoord = ListRawBaseTexcoord[V];
                float MappedU = RawTexcoord.X * (FirstU - SecondU) + SecondU;
                float MappedV = (FirstV - ThirdV) * RawTexcoord.Y + ThirdV;
                ListBaseTexcoord[V] = new Vector2(MappedU, MappedV);
            }

            VertexCursor = ListPosition.Count;
        }

        /// <summary>
        /// Removes the strips of a level of detail (828876E0).
        /// </summary>
        public void ClearLodStrips(int Lod)
        {
            SpeedTreeGeometryLod ActiveLod = ListLod[Lod];
            ActiveLod.ListStripStart.Clear();
            ActiveLod.ListStripLength.Clear();
            ActiveLod.ListStripIndex.Clear();
        }

        /// <summary>
        /// Gives a level of detail a single empty strip and no indices, as AddStrip (82887378) does when it is given no indices.
        /// </summary>
        public void SetEmptyStrip(int Lod)
        {
            ClearLodStrips(Lod);
            SpeedTreeGeometryLod ActiveLod = ListLod[Lod];
            ActiveLod.ListStripStart.Add(0);
            ActiveLod.ListStripLength.Add(0);
        }

        /// <summary>
        /// Adds a strip to a level of detail (82887378): its start and length, then its indices at the end of that level's index list.
        /// </summary>
        public void AddStrip(int Lod, List<int> ListNewStripIndex)
        {
            SpeedTreeGeometryLod ActiveLod = ListLod[Lod];
            ActiveLod.ListStripStart.Add(ActiveLod.ListStripIndex.Count);
            ActiveLod.ListStripLength.Add(ListNewStripIndex.Count);
            ActiveLod.ListStripIndex.AddRange(ListNewStripIndex);
        }

        /// <summary>
        /// A section's wind weight turned into how much the vertex follows its wind matrix: one minus the weight, kept in [0, 1].
        /// </summary>
        private static float GetVertexWindWeight(float SectionWindWeight)
        {
            float VertexWindWeight = 1f - SectionWindWeight;
            if (VertexWindWeight >= 1f)
            {
                VertexWindWeight = 1f;
            }

            if (VertexWindWeight > 0f)
            {
                return VertexWindWeight;
            }

            return 0f;
        }

        private static Vector2 GetFlippedTexcoord(Vector2 Texcoord)
        {
            return new Vector2(Texcoord.X, -Texcoord.Y);
        }

        /// <summary>
        /// The wind matrix a branch's wind index selects.
        /// </summary>
        public static byte GetWindMatrix(int WindIndex)
        {
            int WindIndexByte = WindIndex & 0xff;
            return Convert.ToByte(WindIndexByte % WindMatrixCount + FirstWindMatrix);
        }
    }
}
