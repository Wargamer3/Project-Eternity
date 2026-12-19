using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// A SpeedTree grown from its SPT as the original grows it when it loads it: its branch, leaf card and leaf mesh vertices in the tree's own Z-up space
    /// and its index list, which indexes each part's vertices from their start, the range each level of detail draws in them, and the wind it moves once
    /// per frame time. Every placement of the tree shares them. Its billboard images are built again for each camera, as the original rewrites the twelve
    /// billboard vertices before each placement draws them. A random seed of 1 or 0 keeps the seed the SPT sets.
    /// </summary>
    public sealed class ScenerySpeedTreeModel
    {
        public const int WindMatrixCount = SpeedTreeResourceWind.WindMatrixCount;
        public const int BillboardVertexCount = SpeedTreeResources.BillboardVertexCount;

        /// <summary>
        /// The alpha test value of a hidden billboard image: the original draws the second image only below it.
        /// </summary>
        public const float HiddenAlphaTest = SpeedTreeLod.HiddenAlphaTest;

        /// <summary>
        /// The seeds the original's growth treats apart: 1 keeps the SPT's seed, 0 asks for a random one, for which the SPT's seed is kept as well,
        /// so that a tree grows the same at every load.
        /// </summary>
        private const int KeepSptSeed = 1;
        private const int AskedRandomSeed = 0;

        /// <summary>
        /// The billboards the index list holds: two triangles over four vertices for each.
        /// </summary>
        private const int BillboardCount = 3;
        private const int BillboardIndexCount = 6;
        private const int BillboardTriangleCount = 2;
        private const int BillboardCornerCount = 4;
        private const float RadiansPerDegree = 0.01745329238474369f;

        /// <summary>
        /// The alpha test difference over the 255 steps of a byte.
        /// </summary>
        private const float AlphaAdjustmentScale = 0.003921569f;

        public readonly string Name;
        public readonly VertexBuffer BranchVertices;
        public readonly VertexBuffer LeafCardVertices;
        public readonly VertexBuffer MeshLeafVertices;
        public readonly IndexBuffer Indices;
        public readonly int BranchVertexCount;
        public readonly int LeafCardVertexCount;
        public readonly int MeshLeafVertexCount;
        public readonly List<SpeedTreeDrawRange> ListBranchRange;
        public readonly List<SpeedTreeDrawRange> ListFrondRange;
        public readonly List<SpeedTreeDrawRange> ListLeafCardRange;
        public readonly List<SpeedTreeDrawRange> ListMeshLeafRange;

        /// <summary>
        /// The range of the index list each billboard draws: the first image over billboard vertices 0 to 3, the second over 4 to 7,
        /// the horizontal one over 8 to 11.
        /// </summary>
        public readonly List<SpeedTreeDrawRange> ListBillboardRange;

        /// <summary>
        /// The leaf shaders rock the leaves about Z by the wind's leaf angles times LeafRockScalar and rustle them about X by the same angles
        /// times LeafRustleScalar.
        /// </summary>
        public readonly float LeafRockScalar;
        public readonly float LeafRustleScalar;

        /// <summary>
        /// The wind matrices in the rows the original stores, which its shaders use as M.v, and the leaf angles in radians, as of the last wind update.
        /// </summary>
        public readonly Matrix[] ArrayWindMatrix;
        public Vector3 LeafAngles;

        private readonly SpeedTreeDefinition Definition;
        public readonly SpeedTreeBoundingBox BoundingBox;
        private readonly float Sink;
        private readonly SpeedTreeLod Lod;
        private readonly SpeedTreeResourceWind Wind;
        private readonly SpeedTreeBillboard Billboard;

        public ScenerySpeedTreeModel(GraphicsDevice GraphicsDevice, string Name, byte[] ArraySpt, int RandomSeed, float Sink, SpeedTreeWindProperties WindProperties)
        {
            this.Name = Name;
            this.Sink = Sink;
            Definition = new SpeedTreeDefinition();
            Definition.Read(new SpeedTreeTokenReader(ArraySpt));
            int GrowthSeed = RandomSeed;
            if (GrowthSeed == KeepSptSeed || GrowthSeed == AskedRandomSeed)
            {
                GrowthSeed = Definition.Seed;
            }

            SpeedTreeGrowth Growth = new SpeedTreeGrowth(Definition);
            Growth.Compute(GrowthSeed);
            BoundingBox = Growth.BoundingBox;
            SpeedTreeResources Resources = new SpeedTreeResources();
            Resources.Build(Growth, Sink);
            Lod = new SpeedTreeLod(Growth);
            Wind = new SpeedTreeResourceWind(WindProperties);
            Billboard = new SpeedTreeBillboard();
            LeafRockScalar = Definition.LeafRockScalar;
            LeafRustleScalar = Definition.LeafRustleScalar;
            ArrayWindMatrix = new Matrix[WindMatrixCount];
            ListBranchRange = Resources.ListBranchRange;
            ListFrondRange = Resources.ListFrondRange;
            ListLeafCardRange = Resources.ListLeafCardRange;
            ListMeshLeafRange = Resources.ListMeshLeafRange;
            BranchVertexCount = Resources.ListBranchVertex.Count;
            LeafCardVertexCount = Resources.ListLeafCardVertex.Count;
            MeshLeafVertexCount = Resources.ListMeshLeafVertex.Count;
            BranchVertices = CreateBranchVertices(GraphicsDevice, Resources.ListBranchVertex);
            LeafCardVertices = CreateLeafCardVertices(GraphicsDevice, Resources.ListLeafCardVertex);
            MeshLeafVertices = CreateMeshLeafVertices(GraphicsDevice, Resources.ListMeshLeafVertex);
            Indices = new IndexBuffer(GraphicsDevice, IndexElementSize.ThirtyTwoBits, Resources.ListIndex.Count, BufferUsage.WriteOnly);
            Indices.SetData(Resources.ListIndex.ToArray());
            ListBillboardRange = new List<SpeedTreeDrawRange>();
            for (int B = 0; B < BillboardCount; B++)
            {
                SpeedTreeDrawRange NewRange = new SpeedTreeDrawRange();
                NewRange.FirstIndex = Resources.BillboardRange.FirstIndex + B * BillboardIndexCount;
                NewRange.TriangleCount = BillboardTriangleCount;
                NewRange.MinVertex = System.Convert.ToUInt32(B * BillboardCornerCount);
                NewRange.MaxVertex = System.Convert.ToUInt32(B * BillboardCornerCount + BillboardCornerCount - 1);
                ListBillboardRange.Add(NewRange);
            }
        }

        private static VertexBuffer CreateBranchVertices(GraphicsDevice GraphicsDevice, List<SpeedTreeVertex> ListSourceVertex)
        {
            if (ListSourceVertex.Count == 0)
            {
                return null;
            }

            ScenerySpeedTreeVertex[] ArrayVertex = new ScenerySpeedTreeVertex[ListSourceVertex.Count];
            for (int V = 0; V < ArrayVertex.Length; V++)
            {
                ArrayVertex[V] = ScenerySpeedTreeVertex.Create(ListSourceVertex[V]);
            }

            return CreateVertices(GraphicsDevice, ArrayVertex);
        }

        private static VertexBuffer CreateLeafCardVertices(GraphicsDevice GraphicsDevice, List<SpeedTreeLeafCardVertex> ListSourceVertex)
        {
            if (ListSourceVertex.Count == 0)
            {
                return null;
            }

            ScenerySpeedTreeVertex[] ArrayVertex = new ScenerySpeedTreeVertex[ListSourceVertex.Count];
            for (int V = 0; V < ArrayVertex.Length; V++)
            {
                ArrayVertex[V] = ScenerySpeedTreeVertex.Create(ListSourceVertex[V]);
            }

            return CreateVertices(GraphicsDevice, ArrayVertex);
        }

        private static VertexBuffer CreateMeshLeafVertices(GraphicsDevice GraphicsDevice, List<SpeedTreeMeshLeafVertex> ListSourceVertex)
        {
            if (ListSourceVertex.Count == 0)
            {
                return null;
            }

            ScenerySpeedTreeVertex[] ArrayVertex = new ScenerySpeedTreeVertex[ListSourceVertex.Count];
            for (int V = 0; V < ArrayVertex.Length; V++)
            {
                ArrayVertex[V] = ScenerySpeedTreeVertex.Create(ListSourceVertex[V]);
            }

            return CreateVertices(GraphicsDevice, ArrayVertex);
        }

        private static VertexBuffer CreateVertices(GraphicsDevice GraphicsDevice, ScenerySpeedTreeVertex[] ArrayVertex)
        {
            VertexBuffer TreeVertices = new VertexBuffer(GraphicsDevice, ScenerySpeedTreeVertex.Declaration, ArrayVertex.Length, BufferUsage.WriteOnly);
            TreeVertices.SetData(ArrayVertex);
            return TreeVertices;
        }

        /// <summary>
        /// Moves the wind to a frame's time in seconds and keeps its matrices and leaf angles; a second call with the same time leaves it where it is.
        /// The original hands the same angles of its leaf rocking to its shaders for the rocking and the rustling.
        /// </summary>
        public void UpdateWind(float FrameTime)
        {
            Wind.Update(FrameTime);
            for (int W = 0; W < ArrayWindMatrix.Length; W++)
            {
                System.Numerics.Matrix4x4 Source = Wind.Wind.ListWindMatrix[W];
                ArrayWindMatrix[W] = new Matrix(Source.M11, Source.M12, Source.M13, Source.M14, Source.M21, Source.M22, Source.M23, Source.M24,
                    Source.M31, Source.M32, Source.M33, Source.M34, Source.M41, Source.M42, Source.M43, Source.M44);
            }

            List<float> ListAngle = Wind.Wind.LeafRocking.ListAngle;
            LeafAngles = new Vector3(ListAngle[0] * RadiansPerDegree, ListAngle[1] * RadiansPerDegree, ListAngle[2] * RadiansPerDegree);
        }

        public SpeedTreeLodValues GetLodValues(float Level)
        {
            return Lod.GetValues(Level);
        }

        /// <summary>
        /// The billboard images seen along a direction in the tree's own space: none, one, or two that fade into each other, the first for billboard
        /// vertices 0 to 3 and the second for 4 to 7. Every placement of the tree shares the list, which the next call replaces.
        /// </summary>
        public List<SpeedTreeBillboardImage> GetBillboardImages(System.Numerics.Vector3 LocalDirection)
        {
            Billboard.Update(Definition, BoundingBox, Sink, new SpeedTreeBillboardCamera(LocalDirection));
            return Billboard.ListImage;
        }

        /// <summary>
        /// What the vertex shaders hand the material as the vertex colour's alpha for a part drawn at an alpha test value: zero fully drawn,
        /// down to -171/255 hidden. The leaf materials add it to the opacity mask they clip.
        /// </summary>
        public static float GetAlphaAdjustment(float AlphaTest)
        {
            return (SpeedTreeLod.DrawnAlphaTest - AlphaTest) * AlphaAdjustmentScale;
        }

        public void Dispose()
        {
            if (BranchVertices != null)
            {
                BranchVertices.Dispose();
            }

            if (LeafCardVertices != null)
            {
                LeafCardVertices.Dispose();
            }

            if (MeshLeafVertices != null)
            {
                MeshLeafVertices.Dispose();
            }

            Indices.Dispose();
        }
    }
}
