using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SharpGLTF.Runtime;
using SharpGLTF.Schema2;
using SharpGLTF.Transforms;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class LifeSimForestModel : LifeSimModel
    {
        // The forest draws the file's LOD1 and LOD2 at its two lighter levels, 1 and 2.
        const int AuthoredForestLevels = 2;
        // In heights of the tree: how far around a card's corner the full level's leaves give it their exposure.
        const float CardExposureReach = 0.06f;
        // The bands of height the crown's profile measures its radius in.
        const int CrownBands = 16;
        // The order a part draws its levels in: the lighter levels last, as they can bind the authored parts in place of the part.
        static readonly int[] ArrayDrawLevels = new int[] { 0, 3, 1, 2 };
        // The facing leaf level the Low tree setting draws at each forest level. Both lighter levels draw the first merged level, as the
        // forest's single lighter level did, and the far level the coarsest.
        static readonly int[] ArrayFacingLevels = new int[] { 0, 1, 1, 2 };
        private DynamicVertexBuffer Instances;
        private InstanceVertex[] ArrayInstanceScratch;
        // How many rows of ArrayInstanceScratch Instances holds. The color passes draw the same trees twice, so an unchanged batch
        // keeps the rows already uploaded.
        private int UploadedInstances;
        private readonly Dictionary<MeshPart, ForestMeshData> DicForestMesh;
        // The part's vertices and the instance rows, refilled for each instanced draw.
        private readonly VertexBufferBinding[] ArrayMeshBindings;
        // The part's vertices and its wind, for the draws that read the trees from the forest cull.
        private readonly VertexBufferBinding[] ArrayWindBindings;
        // The part's vertices, its wind and the instance rows.
        private readonly VertexBufferBinding[] ArrayWindMeshBindings;
        // The tree's height in its own space, which the impostors' wind bends with.
        private float TreeHeight;
        private readonly List<ClusteredMesh> ListVisibleMesh;
        private readonly List<ForestLevelCounts> ListLevelCounts;
        // The file's LOD1 and LOD2 groups, which the forest's lighter levels draw in place of the full groups.
        private readonly List<DrawableGroup> ListDetailGroup;
        // The share of the screen's height a tree must cover to draw its full mesh, the file's LOD0 threshold. 0 when the file has no
        // authored LOD1, and the forest keeps its own thresholds.
        public readonly float DetailCoverage;
        // The share of the screen's height a tree must cover to draw LOD1 rather than LOD2, the file's LOD1 threshold. 0 when the file
        // has no authored LOD2.
        public readonly float MiddleCoverage;
        // The whole tree's views, which the far level draws in place of every part once they are captured.
        private FoliageImpostor TreeImpostor;
        private readonly Effect LeafEffect;
        internal readonly BoundingSphere RigidBounds;
        internal readonly float CrownRadius;
        // The crown's radius around CrownCenter in each of CrownBands bands of the model's height, from its feet up, measured from its
        // leaves, or from every surface when it has none. Null when the model is animated.
        internal readonly float[] ArrayCrownProfile;
        // The middle of the crown across the ground, which a leaning trunk carries away from the feet.
        internal readonly Vector2 CrownCenter;
        // The tree's triangles in its own space, kept for the ground map bake once the drawn copy drops its vertices.
        public readonly LightmapMesh BakeMesh;
        // The model's file name, which the editor's render costs show for its trees.
        public readonly string FileName;

        // The whole tree's views, or null when the model has none.
        public FoliageImpostor Impostor
        {
            get
            {
                return TreeImpostor;
            }
        }

        private sealed class ForestMeshData
        {
            public readonly ClusteredMesh DrawMesh;
            public readonly bool IsLeaf;
            public readonly int AuthoredPrimitives;
            public IndexBuffer DetailIndices;
            public IndexBuffer FarIndices;
            // The leaves the Low tree setting draws facing the eye: the merged cards of its levels, which draw in place of the
            // authored ones. Null for bark.
            public VertexBuffer FacingVertices;
            // Each vertex's ForestWind values, in step with the part's vertices. The facing leaves carry theirs.
            public VertexBuffer WindVertices;
            // The tree's height in the part's mesh units, which the wind measures its trunk bend with.
            public float MeshHeight;
            public readonly IndexBuffer[] ArrayFacingIndices;
            public readonly int[] ArrayFacingPrimitives;
            public int DetailPrimitives;
            public int FarPrimitives;
            public Vector3 Center;
            // The file's lighter levels the forest draws, from LOD1: for each, the part with this part's material, or null when the level
            // has none, and the level's node from this part's node. Empty when the file has no authored levels.
            public readonly List<MeshPart> ListAuthoredPart;
            public readonly List<Matrix> ListAuthoredPose;

            public ForestMeshData(MeshPart Part, bool IsLeaf)
            {
                ListAuthoredPart = new List<MeshPart>();
                ListAuthoredPose = new List<Matrix>();
                DrawMesh = new ClusteredMesh(Part, Matrix.Identity, false);
                this.IsLeaf = IsLeaf;
                AuthoredPrimitives = Part.PrimitiveCount;
                ArrayFacingIndices = new IndexBuffer[FacingLeafLevels.LevelCount];
                ArrayFacingPrimitives = new int[FacingLeafLevels.LevelCount];
            }
        }

        private sealed class ClusteredMesh
        {
            public readonly MeshPart Part;
            public Matrix Node;
            public bool InverseCull;

            public ClusteredMesh(MeshPart Part, Matrix Node, bool InverseCull)
            {
                this.Part = Part;
                this.Node = Node;
                this.InverseCull = InverseCull;
            }
        }

        public LifeSimForestModel(GraphicsDevice Device, Microsoft.Xna.Framework.Content.ContentManager Content, string FilePath, Effect LeafEffect)
            : this(Device, Content, FilePath, LeafEffect, null)
        {
        }

        internal LifeSimForestModel(GraphicsDevice Device, Microsoft.Xna.Framework.Content.ContentManager Content, string FilePath, Effect LeafEffect, GltfImageCache SharedImages)
            : base(Device, Content, FilePath, new GltfModelImportOptions { KeepMeshVertices = true, SkinnedEffectAsset = LifeSimModelLighting.ShaderAsset, SharedImages = SharedImages, AlphaCoverageReference = 0.4f, LoadNormalMaps = true, UseAuthoredLods = true })
        {
            FileName = System.IO.Path.GetFileName(FilePath);
            this.LeafEffect = LeafEffect;
            ArrayInstanceScratch = new InstanceVertex[64];
            ArrayMeshBindings = new VertexBufferBinding[2];
            ArrayWindBindings = new VertexBufferBinding[2];
            ArrayWindMeshBindings = new VertexBufferBinding[3];
            DicForestMesh = new Dictionary<MeshPart, ForestMeshData>();
            ListVisibleMesh = new List<ClusteredMesh>();
            ListLevelCounts = new List<ForestLevelCounts>();
            ListDetailGroup = new List<DrawableGroup>();
            try
            {
                BakeFoliageExposure(Device);
                BakeMesh = CopyLightmapMesh();
                Dictionary<DrawableGroup, Matrix> DicNodeByGroup = GetGroupNodes();
                ForestWind ShapeWind = GetShapeWind(DicNodeByGroup);
                foreach (DrawableGroup Group in Groups)
                {
                    Matrix Node;
                    if (!DicNodeByGroup.TryGetValue(Group, out Node))
                    {
                        Node = Matrix.Identity;
                    }
                    float MeshScale = Node.Right.Length();
                    foreach (MeshPart Part in Group.Parts)
                    {
                        bool IsLeaf = IsLeafPart(Group, Part);
                        ForestMeshData MeshData = new ForestMeshData(Part, IsLeaf);
                        MeshData.MeshHeight = ShapeWind.Height / MeshScale;
                        DicForestMesh.Add(Part, MeshData);
                        Vector4[] ArrayWind = GetPartWind(ShapeWind, Part, Node, IsLeaf, MeshScale);
                        // The instanced leaf shader lights both sides with SV_IsFrontFace.
                        // Build its LODs from the authored cards before mirroring for fallback draws.
                        PrepareMeshLevels(Device, Part, Part.ShadowIndices);
                        if (IsLeaf)
                        {
                            PrepareFacingLeaves(Device, Part, ArrayWind);
                            PrepareLeafGeometry(Device, Part);
                            ArrayWind = ForestWind.GetMirroredWind(ArrayWind);
                        }
                        MeshData.WindVertices = new VertexBuffer(Device, ForestWind.Declaration, ArrayWind.Length, BufferUsage.WriteOnly);
                        MeshData.WindVertices.SetData(ArrayWind);
                        Part.ArrayBindVertex = null;
                    }
                }

                foreach (DrawableGroup Group in Groups)
                {
                    if (Group.ListDetails == null || Group.ListDetails.Count == 0)
                    {
                        continue;
                    }

                    Matrix Node;
                    if (!DicNodeByGroup.TryGetValue(Group, out Node))
                    {
                        Node = Matrix.Identity;
                    }

                    for (int A = 0; A < Group.ListDetails.Count && A < AuthoredForestLevels; A++)
                    {
                        PrepareAuthoredDetail(Device, Group, Group.ListDetails[A], Node, ShapeWind);
                    }

                    DetailCoverage = Group.Detail.ScreenHeights[0];
                    if (Group.ListDetails.Count > 1)
                    {
                        MiddleCoverage = Group.Detail.ScreenHeights[1];
                    }
                }

                if (!HasMorphs && !HasSkinned() && AnimationNames.Count == 0 && Scene != null)
                {
                    RigidBounds = MeasureRigidBounds(out CrownRadius, out ArrayCrownProfile, out CrownCenter);
                }
                if (HasMorphs && AnimationNames.Count > 0)
                {
                    SetAnimationSeconds(AnimationSeconds);
                }
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        // The part the file's level FileLevel draws in place of Part: Part itself at LOD0, otherwise the level's part with Part's material,
        // or null when the level has none.
        static MeshPart GetLevelPart(ForestMeshData PartMesh, MeshPart Part, int FileLevel)
        {
            if (FileLevel == 0)
            {
                return Part;
            }

            if (FileLevel > PartMesh.ListAuthoredPart.Count)
            {
                return null;
            }

            return PartMesh.ListAuthoredPart[FileLevel - 1];
        }

        static bool IsLeafPart(DrawableGroup Group, MeshPart Part)
        {
            return !Group.Skinned && Part.Material.Alpha == AlphaMode.BLEND && Part.Material.DoubleSided;
        }

        // Readies one of the group's authored levels for the forest's next lighter level: its wind and two-sided leaves like the full
        // group's, and for each of the group's parts the level's part with its material. A level's leaf part whose material the full
        // group lacks, as a generated tree's cards that show a branch's leaves, goes to the group's first leaf part without one.
        private void PrepareAuthoredDetail(GraphicsDevice Device, DrawableGroup Group, DrawableGroup DetailGroup, Matrix Node, ForestWind ShapeWind)
        {
            ListDetailGroup.Add(DetailGroup);
            Matrix DetailNode = DetailGroup.RelativePose * Node;
            float MeshScale = DetailNode.Right.Length();
            foreach (MeshPart DetailPart in DetailGroup.Parts)
            {
                bool IsLeaf = IsLeafPart(DetailGroup, DetailPart);
                ForestMeshData DetailMesh = new ForestMeshData(DetailPart, IsLeaf);
                DetailMesh.MeshHeight = ShapeWind.Height / MeshScale;
                DicForestMesh.Add(DetailPart, DetailMesh);
                Vector4[] ArrayWind = GetPartWind(ShapeWind, DetailPart, DetailNode, IsLeaf, MeshScale);
                if (IsLeaf)
                {
                    PrepareLeafGeometry(Device, DetailPart);
                    ArrayWind = ForestWind.GetMirroredWind(ArrayWind);
                }

                DetailMesh.WindVertices = new VertexBuffer(Device, ForestWind.Declaration, ArrayWind.Length, BufferUsage.WriteOnly);
                DetailMesh.WindVertices.SetData(ArrayWind);
                DetailPart.ArrayBindVertex = null;
            }

            List<MeshPart> ListUnmatchedLeafPart = new List<MeshPart>();
            foreach (MeshPart DetailPart in DetailGroup.Parts)
            {
                if (DicForestMesh[DetailPart].IsLeaf && GetPartWithMaterial(Group, DetailPart, true) == null)
                {
                    ListUnmatchedLeafPart.Add(DetailPart);
                }
            }

            foreach (MeshPart Part in Group.Parts)
            {
                ForestMeshData PartMesh = DicForestMesh[Part];
                MeshPart LevelPart = GetPartWithMaterial(DetailGroup, Part, PartMesh.IsLeaf);
                if (LevelPart == null && PartMesh.IsLeaf && ListUnmatchedLeafPart.Count > 0)
                {
                    LevelPart = ListUnmatchedLeafPart[0];
                    ListUnmatchedLeafPart.RemoveAt(0);
                }

                PartMesh.ListAuthoredPart.Add(LevelPart);
                PartMesh.ListAuthoredPose.Add(DetailGroup.RelativePose);
            }
        }

        // The part of LevelGroup with SourcePart's material, leaf or bark as IsLeaf says, or null.
        MeshPart GetPartWithMaterial(DrawableGroup LevelGroup, MeshPart SourcePart, bool IsLeaf)
        {
            foreach (MeshPart LevelPart in LevelGroup.Parts)
            {
                if (LevelPart.Material == SourcePart.Material && DicForestMesh[LevelPart].IsLeaf == IsLeaf)
                {
                    return LevelPart;
                }
            }

            return null;
        }

        // The node that places each rigid group in the tree's space.
        private Dictionary<DrawableGroup, Matrix> GetGroupNodes()
        {
            Dictionary<DrawableGroup, Matrix> DicNodeByGroup = new Dictionary<DrawableGroup, Matrix>();
            if (Scene == null)
            {
                return DicNodeByGroup;
            }

            int GroupIndex = 0;
            foreach (DrawableInstance TreeInstance in Scene)
            {
                DrawableGroup TreeGroup = Groups[GroupIndex];
                GroupIndex++;
                if (TreeInstance.Transform is RigidTransform)
                {
                    DicNodeByGroup[TreeGroup] = CopyRigidWorldMatrix(TreeInstance) * ReflectZ;
                }
            }

            return DicNodeByGroup;
        }

        // Measures the trunk the wind of trees without TreeWind turns around, from every part in the tree's space.
        private ForestWind GetShapeWind(Dictionary<DrawableGroup, Matrix> DicNodeByGroup)
        {
            List<Vector3> ListBarkPositions = new List<Vector3>();
            List<Vector3> ListTreePositions = new List<Vector3>();
            foreach (DrawableGroup TreeGroup in Groups)
            {
                Matrix Node;
                if (!DicNodeByGroup.TryGetValue(TreeGroup, out Node))
                {
                    continue;
                }

                foreach (MeshPart TreePart in TreeGroup.Parts)
                {
                    if (TreePart.BindPositions == null)
                    {
                        continue;
                    }

                    bool IsLeaf = IsLeafPart(TreeGroup, TreePart);
                    foreach (Vector3 BindPosition in TreePart.BindPositions)
                    {
                        Vector3 TreePosition = Vector3.Transform(BindPosition, Node);
                        ListTreePositions.Add(TreePosition);
                        if (!IsLeaf)
                        {
                            ListBarkPositions.Add(TreePosition);
                        }
                    }
                }
            }

            ForestWind ShapeWind = new ForestWind(ListBarkPositions, ListTreePositions);
            TreeHeight = ShapeWind.Height;
            return ShapeWind;
        }

        // The part's wind from its file, or measured from its shape when the file has none.
        private static Vector4[] GetPartWind(ForestWind ShapeWind, MeshPart Part, Matrix Node, bool IsLeaf, float MeshScale)
        {
            if (Part.ArrayTreeWind != null)
            {
                return Part.ArrayTreeWind;
            }

            if (Part.ArrayBindVertex == null || Part.ShadowIndices == null)
            {
                return new Vector4[Part.Vertices.VertexCount];
            }

            Vector3[] ArrayTreePositions = new Vector3[Part.ArrayBindVertex.Length];
            for (int V = 0; V < ArrayTreePositions.Length; V++)
            {
                ArrayTreePositions[V] = Vector3.Transform(Part.ArrayBindVertex[V].Position, Node);
            }

            return ShapeWind.GetWind(ArrayTreePositions, Part.ShadowIndices, IsLeaf, MeshScale);
        }

        // Leaves without exposure authored in the file get it here, from the whole tree: trunk, branches, and every leaf mesh.
        private void BakeFoliageExposure(GraphicsDevice Device)
        {
            if (Scene == null)
            {
                return;
            }

            List<DrawableGroup> ListTreeGroup = new List<DrawableGroup>();
            List<Matrix> ListGroupNode = new List<Matrix>();
            int GroupIndex = 0;
            foreach (DrawableInstance TreeInstance in Scene)
            {
                DrawableGroup TreeGroup = Groups[GroupIndex];
                GroupIndex++;
                ListTreeGroup.Add(TreeGroup);
                ListGroupNode.Add(CopyRigidWorldMatrix(TreeInstance) * ReflectZ);
            }

            BakeTreeExposure(Device, ListTreeGroup, ListGroupNode);
            // Each authored level is a tree of its own: its leaves are shaded by its own trunk and branches.
            for (int A = 0; A < AuthoredForestLevels; A++)
            {
                List<DrawableGroup> ListDetailTreeGroup = new List<DrawableGroup>();
                List<Matrix> ListDetailNode = new List<Matrix>();
                for (int G = 0; G < ListTreeGroup.Count; G++)
                {
                    DrawableGroup TreeGroup = ListTreeGroup[G];
                    if (TreeGroup.ListDetails != null && TreeGroup.ListDetails.Count > A)
                    {
                        ListDetailTreeGroup.Add(TreeGroup.ListDetails[A]);
                        ListDetailNode.Add(TreeGroup.ListDetails[A].RelativePose * ListGroupNode[G]);
                    }
                }

                BakeTreeExposure(Device, ListDetailTreeGroup, ListDetailNode);
            }

            TransferCardExposure(ListTreeGroup, ListGroupNode);
        }

        // The cards of the authored levels that picture the full level's leaves, as a generated tree's, take the full level's leaf
        // exposure around them instead of their own, which sees each card as a lone leaf at the crown's surface.
        private void TransferCardExposure(List<DrawableGroup> ListTreeGroup, List<Matrix> ListGroupNode)
        {
            List<Vector3> ListLeafPositions = new List<Vector3>();
            List<float> ListLeafExposure = new List<float>();
            float Lowest = float.MaxValue;
            float Highest = float.MinValue;
            for (int G = 0; G < ListTreeGroup.Count; G++)
            {
                foreach (MeshPart TreePart in ListTreeGroup[G].Parts)
                {
                    if (!IsLeafPart(ListTreeGroup[G], TreePart) || TreePart.ArrayBindVertex == null)
                    {
                        continue;
                    }

                    foreach (RigidVertex LeafVertex in TreePart.ArrayBindVertex)
                    {
                        Vector3 Position = Vector3.Transform(LeafVertex.Position, ListGroupNode[G]);
                        ListLeafPositions.Add(Position);
                        ListLeafExposure.Add(LeafVertex.Occlusion);
                        Lowest = Math.Min(Lowest, Position.Y);
                        Highest = Math.Max(Highest, Position.Y);
                    }
                }
            }

            if (ListLeafPositions.Count == 0)
            {
                return;
            }

            FoliageExposureTransfer FullExposure = new FoliageExposureTransfer(ListLeafPositions, ListLeafExposure, (Highest - Lowest) * CardExposureReach);
            for (int A = 0; A < AuthoredForestLevels; A++)
            {
                for (int G = 0; G < ListTreeGroup.Count; G++)
                {
                    DrawableGroup TreeGroup = ListTreeGroup[G];
                    if (TreeGroup.ListDetails == null || TreeGroup.ListDetails.Count <= A)
                    {
                        continue;
                    }

                    DrawableGroup DetailGroup = TreeGroup.ListDetails[A];
                    Matrix DetailNode = DetailGroup.RelativePose * ListGroupNode[G];
                    foreach (MeshPart DetailPart in DetailGroup.Parts)
                    {
                        if (!IsLeafPart(DetailGroup, DetailPart) || DetailPart.ArrayBindVertex == null || HasLeafMaterial(TreeGroup, DetailPart))
                        {
                            continue;
                        }

                        RigidVertex[] ArrayVertex = DetailPart.ArrayBindVertex;
                        for (int V = 0; V < ArrayVertex.Length; V++)
                        {
                            ArrayVertex[V].Occlusion = FullExposure.GetExposure(Vector3.Transform(ArrayVertex[V].Position, DetailNode));
                        }
                    }
                }
            }
        }

        // Whether one of the group's leaf parts has LevelPart's material.
        static bool HasLeafMaterial(DrawableGroup Group, MeshPart LevelPart)
        {
            foreach (MeshPart GroupPart in Group.Parts)
            {
                if (GroupPart.Material == LevelPart.Material && IsLeafPart(Group, GroupPart))
                {
                    return true;
                }
            }

            return false;
        }

        private static void BakeTreeExposure(GraphicsDevice Device, List<DrawableGroup> ListTreeGroup, List<Matrix> ListGroupNode)
        {
            List<FoliageExposureSurface> ListSurface = new List<FoliageExposureSurface>();
            List<MeshPart> ListSurfacePart = new List<MeshPart>();
            bool NeedsExposure = false;
            for (int G = 0; G < ListTreeGroup.Count; G++)
            {
                DrawableGroup TreeGroup = ListTreeGroup[G];
                Matrix Node = ListGroupNode[G];
                foreach (MeshPart TreePart in TreeGroup.Parts)
                {
                    if (TreePart.ArrayBindVertex == null || TreePart.ShadowIndices == null)
                    {
                        continue;
                    }

                    bool IsLeaf = IsLeafPart(TreeGroup, TreePart) && TreePart.ColorMap != null;
                    bool PartNeedsExposure = IsLeaf && !TreePart.HasBakedOcclusion;
                    Vector3[] ArrayPosition = new Vector3[TreePart.ArrayBindVertex.Length];
                    Vector2[] ArrayUv = new Vector2[TreePart.ArrayBindVertex.Length];
                    for (int V = 0; V < ArrayPosition.Length; V++)
                    {
                        ArrayPosition[V] = Vector3.Transform(TreePart.ArrayBindVertex[V].Position, Node);
                        ArrayUv[V] = TreePart.ArrayBindVertex[V].TextureCoordinate;
                    }

                    Texture2D LeafMap = null;
                    if (IsLeaf)
                    {
                        LeafMap = TreePart.ColorMap;
                    }

                    ListSurface.Add(new FoliageExposureSurface(ArrayPosition, ArrayUv, TreePart.ShadowIndices, LeafMap, PartNeedsExposure));
                    ListSurfacePart.Add(TreePart);
                    NeedsExposure = NeedsExposure || PartNeedsExposure;
                }
            }

            if (!NeedsExposure)
            {
                return;
            }

            FoliageExposureBake.Fill(Device, ListSurface);
            for (int S = 0; S < ListSurface.Count; S++)
            {
                float[] ArrayExposure = ListSurface[S].ArrayExposure;
                if (ArrayExposure == null)
                {
                    continue;
                }

                RigidVertex[] ArrayVertex = ListSurfacePart[S].ArrayBindVertex;
                for (int V = 0; V < ArrayVertex.Length; V++)
                {
                    ArrayVertex[V].Occlusion = ArrayExposure[V];
                }
            }
        }

        private BoundingSphere MeasureRigidBounds(out float Radius, out float[] ArrayProfile, out Vector2 ProfileCenter)
        {
            Radius = 0f;
            ArrayProfile = null;
            ProfileCenter = Vector2.Zero;
            Vector3 Minimum = new Vector3(float.MaxValue);
            Vector3 Maximum = new Vector3(float.MinValue);
            List<Vector3> ListLeafPosition = new List<Vector3>();
            List<Vector3> ListSurfacePosition = new List<Vector3>();
            int GroupIndex = 0;
            foreach (DrawableInstance TreeInstance in Scene)
            {
                DrawableGroup TreeGroup = Groups[GroupIndex];
                GroupIndex++;
                Matrix Node = CopyRigidWorldMatrix(TreeInstance) * ReflectZ;
                foreach (MeshPart TreePart in TreeGroup.Parts)
                {
                    if (TreePart.BindPositions == null)
                    {
                        return new BoundingSphere();
                    }
                    bool IsLeaf = IsLeafPart(TreeGroup, TreePart);
                    foreach (Vector3 BindPosition in TreePart.BindPositions)
                    {
                        Vector3 Position = Vector3.Transform(BindPosition, Node);
                        Minimum = Vector3.Min(Minimum, Position);
                        Maximum = Vector3.Max(Maximum, Position);
                        ListSurfacePosition.Add(Position);
                        if (IsLeaf)
                        {
                            ListLeafPosition.Add(Position);
                        }
                    }
                }
            }
            if (Minimum.X > Maximum.X)
            {
                return new BoundingSphere();
            }
            Radius = ((Maximum.X - Minimum.X) + (Maximum.Z - Minimum.Z)) * 0.25f;
            List<Vector3> ListCrownPosition = ListLeafPosition;
            if (ListCrownPosition.Count == 0)
            {
                ListCrownPosition = ListSurfacePosition;
            }
            foreach (Vector3 Position in ListCrownPosition)
            {
                ProfileCenter += new Vector2(Position.X, Position.Z);
            }
            ProfileCenter /= ListCrownPosition.Count;
            ArrayProfile = MeasureCrownProfile(ListCrownPosition, ProfileCenter, Minimum.Y, Maximum.Y);
            return BoundingSphere.CreateFromBoundingBox(new BoundingBox(Minimum, Maximum));
        }

        // The radius around Center that nine in ten of the points of each band of heights lie within. Fewer points than a handful
        // leave a band empty, so a stray leaf does not widen the crown.
        static float[] MeasureCrownProfile(List<Vector3> ListPosition, Vector2 Center, float Lowest, float Highest)
        {
            List<float>[] ArrayBandDistances = new List<float>[CrownBands];
            for (int B = 0; B < CrownBands; B++)
            {
                ArrayBandDistances[B] = new List<float>();
            }

            float Span = Math.Max(Highest - Lowest, 0.0001f);
            foreach (Vector3 Position in ListPosition)
            {
                int Band = Math.Clamp(Convert.ToInt32(MathF.Floor((Position.Y - Lowest) / Span * CrownBands)), 0, CrownBands - 1);
                ArrayBandDistances[Band].Add(Vector2.Distance(new Vector2(Position.X, Position.Z), Center));
            }

            float[] ArrayProfile = new float[CrownBands];
            for (int B = 0; B < CrownBands; B++)
            {
                List<float> ListDistance = ArrayBandDistances[B];
                if (ListDistance.Count < 6)
                {
                    continue;
                }

                ListDistance.Sort();
                ArrayProfile[B] = ListDistance[Convert.ToInt32(MathF.Floor((ListDistance.Count - 1) * 0.9f))];
            }

            return ArrayProfile;
        }

        public override void Dispose()
        {
            // A failed base load can dispose the model before forest resources exist.
            if (DicForestMesh != null)
            {
                foreach (ForestMeshData MeshData in DicForestMesh.Values)
                {
                    if (MeshData.DetailIndices != null)
                    {
                        MeshData.DetailIndices.Dispose();
                    }
                    if (MeshData.FarIndices != null)
                    {
                        MeshData.FarIndices.Dispose();
                    }
                    if (MeshData.FacingVertices != null)
                    {
                        MeshData.FacingVertices.Dispose();
                    }
                    if (MeshData.WindVertices != null)
                    {
                        MeshData.WindVertices.Dispose();
                    }
                    foreach (IndexBuffer FacingIndices in MeshData.ArrayFacingIndices)
                    {
                        if (FacingIndices != null)
                        {
                            FacingIndices.Dispose();
                        }
                    }
                }
                DicForestMesh.Clear();
            }
            if (Instances != null)
            {
                Instances.Dispose();
                Instances = null;
            }
            if (TreeImpostor != null)
            {
                TreeImpostor.Dispose();
                TreeImpostor = null;
            }
            if (ListLevelCounts != null)
            {
                ListLevelCounts.Clear();
            }
            if (ListDetailGroup != null)
            {
                ListDetailGroup.Clear();
            }
            base.Dispose();
        }

        private void UpdateForestVertices()
        {
            PoseCorrectives();
            foreach (DrawableGroup Group in Groups)
            {
                foreach (MeshPart Part in Group.Parts)
                {
                    UpdateMaterialVertices(Part, out _);
                }
            }
            foreach (DrawableGroup DetailGroup in ListDetailGroup)
            {
                foreach (MeshPart DetailPart in DetailGroup.Parts)
                {
                    UpdateMaterialVertices(DetailPart, out _);
                }
            }
        }

        // Builds the leaves' facing levels from the authored cards, before PrepareLeafGeometry mirrors them.
        private void PrepareFacingLeaves(GraphicsDevice Device, MeshPart Part, Vector4[] ArrayWind)
        {
            RigidVertex[] ArrayAuthoredVertex = Part.ArrayBindVertex;
            Vector3[] ArrayPositions = new Vector3[ArrayAuthoredVertex.Length];
            Vector3[] ArrayNormals = new Vector3[ArrayAuthoredVertex.Length];
            Vector2[] ArrayUv = new Vector2[ArrayAuthoredVertex.Length];
            float[] ArrayOcclusion = new float[ArrayAuthoredVertex.Length];
            for (int V = 0; V < ArrayAuthoredVertex.Length; V++)
            {
                ArrayPositions[V] = ArrayAuthoredVertex[V].Position;
                ArrayNormals[V] = ArrayAuthoredVertex[V].Normal;
                ArrayUv[V] = ArrayAuthoredVertex[V].TextureCoordinate;
                ArrayOcclusion[V] = ArrayAuthoredVertex[V].Occlusion;
            }

            FacingLeafLevels Levels = new FacingLeafLevels(ForestLod.GetFacingLeafCards(ArrayPositions, ArrayNormals, ArrayUv, ArrayOcclusion, ArrayWind, Part.ShadowIndices));
            ForestMeshData PartMesh = DicForestMesh[Part];
            PartMesh.FacingVertices = new VertexBuffer(Device, FacingLeafVertex.Declaration, Levels.ListVertex.Count, BufferUsage.WriteOnly);
            PartMesh.FacingVertices.SetData(Levels.ListVertex.ToArray());
            for (int L = 0; L < FacingLeafLevels.LevelCount; L++)
            {
                int[] ArrayLevelIndices = Levels.ListLevelIndices[L];
                PartMesh.ArrayFacingIndices[L] = new IndexBuffer(Device, IndexElementSize.ThirtyTwoBits, ArrayLevelIndices.Length, BufferUsage.WriteOnly);
                PartMesh.ArrayFacingIndices[L].SetData(ArrayLevelIndices);
                PartMesh.ArrayFacingPrimitives[L] = ArrayLevelIndices.Length / 3;
            }
        }

        private void PrepareLeafGeometry(GraphicsDevice Device, MeshPart Part)
        {
            RigidVertex[] ArrayFrontVertex = Part.ArrayBindVertex;
            int[] ArrayFrontIndex = Part.ShadowIndices;
            BoundingBox Bounds = BoundingBox.CreateFromPoints(Part.BindPositions);
            DicForestMesh[Part].Center = (Bounds.Min + Bounds.Max) * 0.5f;
            RigidVertex[] ArrayLeafVertex = MirrorLeaves(ArrayFrontVertex);
            Part.BindPositions = new Vector3[ArrayLeafVertex.Length];
            for (int V = 0; V < ArrayLeafVertex.Length; V++)
            {
                Part.BindPositions[V] = ArrayLeafVertex[V].Position;
            }

            // The back faces must receive the same morph displacement and the opposite normal change.
            Part.MorphBasePosition = CopyMirroredVectors(Part.MorphBasePosition, false);
            Part.MorphBaseNormal = CopyMirroredVectors(Part.MorphBaseNormal, true);
            Part.MorphPositionDelta = CopyMirroredDeltas(Part.MorphPositionDelta, false);
            Part.MorphNormalDelta = CopyMirroredDeltas(Part.MorphNormalDelta, true);
            Part.Vertices.Dispose();
            if (Part.RigidSource != null)
            {
                Part.RigidSource = ArrayLeafVertex;
                Part.RigidScratch = new RigidVertex[ArrayLeafVertex.Length];
                Array.Copy(ArrayLeafVertex, Part.RigidScratch, ArrayLeafVertex.Length);
                Part.Vertices = new DynamicVertexBuffer(Device, RigidVertex.Declaration, ArrayLeafVertex.Length, BufferUsage.WriteOnly);
            }
            else
            {
                Part.Vertices = new VertexBuffer(Device, RigidVertex.Declaration, ArrayLeafVertex.Length, BufferUsage.WriteOnly);
            }
            Part.Vertices.SetData(ArrayLeafVertex);
            if (Part.LitVertices != null)
            {
                SkinnedVertex[] ArrayBoth = new SkinnedVertex[Part.ShadowVertices.Length * 2];
                Array.Copy(Part.ShadowVertices, ArrayBoth, Part.ShadowVertices.Length);
                for (int V = 0; V < Part.ShadowVertices.Length; V++)
                {
                    ArrayBoth[Part.ShadowVertices.Length + V] = Part.ShadowVertices[V];
                    ArrayBoth[Part.ShadowVertices.Length + V].Normal = -Part.ShadowVertices[V].Normal;
                }
                Part.ShadowVertices = ArrayBoth;
                Part.LitVertices.Dispose();
                Part.LitVertices = new VertexBuffer(Device, SkinnedVertex.Declaration, ArrayBoth.Length, BufferUsage.WriteOnly);
                Part.LitVertices.SetData(ArrayBoth);
            }
            if (Part.ArraySourceVertexColor != null)
            {
                System.Numerics.Vector4[] ArrayBoth = new System.Numerics.Vector4[Part.ArraySourceVertexColor.Length * 2];
                Array.Copy(Part.ArraySourceVertexColor, ArrayBoth, Part.ArraySourceVertexColor.Length);
                Array.Copy(Part.ArraySourceVertexColor, 0, ArrayBoth, Part.ArraySourceVertexColor.Length, Part.ArraySourceVertexColor.Length);
                Part.ArraySourceVertexColor = ArrayBoth;
            }

            int[] ArrayLeafIndex = new int[ArrayFrontIndex.Length * 2];
            Array.Copy(ArrayFrontIndex, ArrayLeafIndex, ArrayFrontIndex.Length);
            for (int I = 0; I < ArrayFrontIndex.Length; I += 3)
            {
                ArrayLeafIndex[ArrayFrontIndex.Length + I] = ArrayFrontIndex[I] + ArrayFrontVertex.Length;
                ArrayLeafIndex[ArrayFrontIndex.Length + I + 1] = ArrayFrontIndex[I + 2] + ArrayFrontVertex.Length;
                ArrayLeafIndex[ArrayFrontIndex.Length + I + 2] = ArrayFrontIndex[I + 1] + ArrayFrontVertex.Length;
            }
            Part.Indices.Dispose();
            Part.Indices = new IndexBuffer(Device, IndexElementSize.ThirtyTwoBits, ArrayLeafIndex.Length, BufferUsage.WriteOnly);
            Part.Indices.SetData(ArrayLeafIndex);
            Part.ShadowIndices = ArrayLeafIndex;
            Part.PrimitiveCount = ArrayLeafIndex.Length / 3;
            Part.WriteTranslucentDepth = true;
        }

        private static Vector3[] CopyMirroredVectors(Vector3[] ArraySource, bool Invert)
        {
            if (ArraySource == null)
            {
                return null;
            }
            Vector3[] ArrayBoth = new Vector3[ArraySource.Length * 2];
            Array.Copy(ArraySource, ArrayBoth, ArraySource.Length);
            for (int V = 0; V < ArraySource.Length; V++)
            {
                ArrayBoth[ArraySource.Length + V] = ArraySource[V];
                if (Invert)
                {
                    ArrayBoth[ArraySource.Length + V] = -ArraySource[V];
                }
            }
            return ArrayBoth;
        }

        private static Vector3[][] CopyMirroredDeltas(Vector3[][] ArraySource, bool Invert)
        {
            if (ArraySource == null)
            {
                return null;
            }
            Vector3[][] ArrayBoth = new Vector3[ArraySource.Length][];
            for (int M = 0; M < ArraySource.Length; M++)
            {
                ArrayBoth[M] = CopyMirroredVectors(ArraySource[M], Invert);
            }
            return ArrayBoth;
        }

        private static Matrix CopyRigidWorldMatrix(DrawableInstance Drawable)
        {
            RigidTransform Transform = (RigidTransform)Drawable.Transform;
            return ToXna(Transform.WorldMatrix);
        }

        public void DrawDepth(Effect Depth, Matrix View, Matrix Projection, Matrix World, bool Leaves)
        {
            if (IsDisposed || Depth == null || Groups.Count == 0 || Scene == null)
            {
                return;
            }
            UpdateForestVertices();
            GraphicsDevice Device = Depth.GraphicsDevice;
            int G = 0;
            foreach (DrawableInstance ForestInstance in Scene)
            {
                DrawableGroup Group = Groups[G];
                G++;
                if (!ForestInstance.Transform.Visible)
                {
                    continue;
                }
                foreach (MeshPart Part in Group.Parts)
                {
                    if (!Leaves && DicForestMesh[Part].IsLeaf)
                    {
                        continue;
                    }
                    DrawPartDepth(Device, Depth, Part, ForestInstance.Transform, World, View, Projection);
                }
            }
        }

        protected override void DrawRigidDepth(GraphicsDevice Device, Effect Depth, MeshPart Part, Matrix Node, Matrix Instance, Matrix View, Matrix Projection)
        {
            UpdateMaterialVertices(Part, out _);
            if (DicForestMesh[Part].IsLeaf && Part.ColorMap != null && Part.Vertices != null && DrawLeafDepth(Device, Depth, Part, Node, Instance, View, Projection))
            {
                return;
            }
            base.DrawRigidDepth(Device, Depth, Part, Node, Instance, View, Projection);
        }

        protected override EffectPassCollection GetRigidPasses(MeshPart Part, Matrix World, Matrix View, Matrix Projection)
        {
            if (DicForestMesh[Part].IsLeaf && LeafEffect != null && Part.ColorMap != null)
            {
                EffectTechnique Technique = FindTechnique(LeafEffect, "Leaf");
                if (Technique != null)
                {
                    BindLeaf(LeafEffect, World, View, Projection, Part);
                    LeafEffect.CurrentTechnique = Technique;
                    return Technique.Passes;
                }
            }
            else if (Part.BasicEffect != null && BarkPasses(World, View, Projection, Part, out EffectPassCollection Passes))
            {
                return Passes;
            }
            EffectPassCollection DefaultPasses = base.GetRigidPasses(Part, World, View, Projection);
            if (Part.BasicEffect != null)
            {
                LifeSimModelLighting.World.SetEffectLighting(Part.BasicEffect);
            }
            return DefaultPasses;
        }

        public void DrawMany(Matrix View, Matrix Projection, Matrix[] ArrayWorld, int Count, bool Translucent)
        {
            if (IsDisposed || Count <= 0 || ArrayWorld == null || Groups.Count == 0 || Scene == null)
            {
                return;
            }
            UpdateForestVertices();

            if (LeafEffect == null || FindTechnique(LeafEffect, "LeafInst") == null || FindTechnique(LeafEffect, "BarkInst") == null || HasSkinned())
            {
                for (int W = 0; W < Count; W++)
                {
                    DrawPass(View, Projection, ArrayWorld[W], Translucent);
                }

                return;
            }

            GraphicsDevice Device = LeafEffect.GraphicsDevice;
            EffectTechnique Previous = LeafEffect.CurrentTechnique;
            UploadInstances(Device, ArrayWorld, Count);
            bool ViewReflects = View.Determinant() < 0f;
            int GroupIndex = 0;
            foreach (DrawableInstance ForestInstance in Scene)
            {
                DrawableGroup Group = Groups[GroupIndex];
                GroupIndex++;
                if (!ForestInstance.Transform.Visible || Group.Parts.Count == 0)
                {
                    continue;
                }

                Matrix Node = CopyRigidWorldMatrix(ForestInstance) * ReflectZ;
                bool InverseCull = ForestInstance.Transform.FlipFaces ^ UndoReflectZ ^ ViewReflects ^ ReverseCulling;
                foreach (MeshPart Part in Group.Parts)
                {
                    if (Part.Translucent != Translucent || Part.Vertices == null || Part.Indices == null || Part.PrimitiveCount < 1 || Part.ColorMap == null)
                    {
                        continue;
                    }

                    // The Low tree setting draws the leaves' first facing level, opaque.
                    bool DrawsFacing = DicForestMesh[Part].IsLeaf && PictureOptions.Trees <= 0;
                    string TechniqueName = "BarkInst";
                    VertexBuffer Vertices = Part.Vertices;
                    VertexBuffer WindVertices = DicForestMesh[Part].WindVertices;
                    IndexBuffer Indices = Part.Indices;
                    int PrimitiveCount = Part.PrimitiveCount;
                    if (DrawsFacing)
                    {
                        TechniqueName = "LeafFacingInst";
                        Vertices = DicForestMesh[Part].FacingVertices;
                        WindVertices = null;
                        Indices = DicForestMesh[Part].ArrayFacingIndices[0];
                        PrimitiveCount = DicForestMesh[Part].ArrayFacingPrimitives[0];
                    }
                    else if (DicForestMesh[Part].IsLeaf)
                    {
                        TechniqueName = "LeafInst";
                    }
                    EffectTechnique Technique = FindTechnique(LeafEffect, TechniqueName);
                    if (Technique == null)
                    {
                        continue;
                    }

                    BindLeaf(LeafEffect, Node, View, Projection, Part);
                    LeafEffect.Parameters["PartWorld"].SetValue(Node);
                    LeafEffect.CurrentTechnique = Technique;
                    RasterizerState Cull;
                    if (Part.Translucent || Part.DoubleSided || DicForestMesh[Part].IsLeaf)
                    {
                        Cull = RasterizerState.CullNone;
                    }
                    else if (InverseCull)
                    {
                        Cull = RasterizerState.CullClockwise;
                    }
                    else
                    {
                        Cull = RasterizerState.CullCounterClockwise;
                    }
                    BlendState Blend;
                    if (Part.Translucent && !DrawsFacing)
                    {
                        Blend = BlendState.NonPremultiplied;
                    }
                    else
                    {
                        Blend = BlendState.Opaque;
                    }
                    DepthStencilState Depth;
                    if (Part.Translucent && !DicForestMesh[Part].IsLeaf)
                    {
                        Depth = DepthStencilState.DepthRead;
                    }
                    else
                    {
                        Depth = DepthStencilState.Default;
                    }
                    DrawInstanced(Device, Vertices, WindVertices, Indices, PrimitiveCount, Technique, Cull, Blend, Depth, Count);
                }
            }

            LeafEffect.CurrentTechnique = Previous;
        }

        public void DrawDepthMany(Effect Depth, Matrix View, Matrix Projection, Matrix[] ArrayWorld, int Count, bool Leaves)
        {
            if (IsDisposed || Depth == null || Count <= 0 || ArrayWorld == null || Groups.Count == 0 || Scene == null)
            {
                return;
            }
            UpdateForestVertices();

            if (FindTechnique(Depth, "RigidInst") == null || HasSkinned())
            {
                for (int W = 0; W < Count; W++)
                {
                    DrawDepth(Depth, View, Projection, ArrayWorld[W], Leaves);
                }

                return;
            }

            GraphicsDevice Device = Depth.GraphicsDevice;
            EffectTechnique Previous = Depth.CurrentTechnique;
            UploadInstances(Device, ArrayWorld, Count);
            Depth.Parameters["ViewProj"].SetValue(View * Projection);
            int GroupIndex = 0;
            foreach (DrawableInstance ForestInstance in Scene)
            {
                DrawableGroup Group = Groups[GroupIndex];
                GroupIndex++;
                if (!ForestInstance.Transform.Visible || Group.Parts.Count == 0 || !(ForestInstance.Transform is RigidTransform))
                {
                    continue;
                }

                Matrix Node = CopyRigidWorldMatrix(ForestInstance) * ReflectZ;
                Depth.Parameters["PartWorld"].SetValue(Node);
                foreach (MeshPart Part in Group.Parts)
                {
                    if (Part.Vertices == null || Part.Indices == null || Part.PrimitiveCount < 1)
                    {
                        continue;
                    }

                    if (DicForestMesh[Part].IsLeaf)
                    {
                        if (!Leaves || Part.ColorMap == null)
                        {
                            continue;
                        }

                        EffectTechnique LeavesTechnique = FindTechnique(Depth, "FoliageInst");
                        if (LeavesTechnique == null)
                        {
                            continue;
                        }

                        Depth.Parameters["World"].SetValue(Node);
                        if (Depth.Parameters["Pivot"] != null)
                        {
                            Depth.Parameters["Pivot"].SetValue(Node.Translation);
                        }
                        SetMeshHeight(Depth, DicForestMesh[Part].MeshHeight);
                        if (Depth.Parameters["WindTime"] != null)
                        {
                            Depth.Parameters["WindTime"].SetValue(LeafEffect.Parameters["WindTime"].GetValueSingle());
                        }
                        if (Depth.Parameters["WindDir"] != null)
                        {
                            Depth.Parameters["WindDir"].SetValue(LeafEffect.Parameters["WindDir"].GetValueVector2());
                        }
                        if (Depth.Parameters["WindStrength"] != null)
                        {
                            Depth.Parameters["WindStrength"].SetValue(LeafEffect.Parameters["WindStrength"].GetValueSingle());
                        }
                        if (Depth.Parameters["AlphaCut"] != null)
                        {
                            Depth.Parameters["AlphaCut"].SetValue(0.4f);
                        }
                        if (Depth.Parameters["ColorMap"] != null)
                        {
                            Depth.Parameters["ColorMap"].SetValue(Part.ColorMap);
                        }
                        Depth.CurrentTechnique = LeavesTechnique;
                        DrawInstanced(Device, Part.Vertices, DicForestMesh[Part].WindVertices, Part.Indices, Part.PrimitiveCount, LeavesTechnique, RasterizerState.CullNone, BlendState.Opaque, DepthStencilState.Default, Count);
                        continue;
                    }

                    EffectTechnique Trunks = FindTechnique(Depth, "RigidInst");
                    if (Trunks == null)
                    {
                        continue;
                    }

                    Depth.CurrentTechnique = Trunks;
                    SetMeshHeight(Depth, DicForestMesh[Part].MeshHeight);
                    DrawInstanced(Device, Part.Vertices, DicForestMesh[Part].WindVertices, Part.Indices, Part.PrimitiveCount, Trunks, RasterizerState.CullNone, BlendState.Opaque, DepthStencilState.Default, Count);
                }
            }

            Depth.CurrentTechnique = Previous;
        }

        public bool ClusterReady
        {
            get
            {
                return !HasSkinned();
            }
        }

        private List<ClusteredMesh> GetClusteredMeshes(Effect Effect, bool ViewReflects, bool Translucent, bool Depth, bool Leaves)
        {
            ListVisibleMesh.Clear();
            if (IsDisposed || Groups.Count == 0 || Scene == null || HasSkinned())
            {
                return ListVisibleMesh;
            }
            UpdateForestVertices();
            bool HasLeafTechnique;
            bool HasBarkTechnique;
            if (Depth)
            {
                HasLeafTechnique = FindTechnique(Effect, "FoliageVisible") != null;
                HasBarkTechnique = FindTechnique(Effect, "RigidVisible") != null;
            }
            else
            {
                HasLeafTechnique = FindTechnique(Effect, "LeafVisible") != null;
                HasBarkTechnique = FindTechnique(Effect, "BarkVisible") != null;
            }

            int GroupIndex = 0;
            foreach (DrawableInstance ForestInstance in Scene)
            {
                DrawableGroup Group = Groups[GroupIndex];
                GroupIndex++;
                if (!ForestInstance.Transform.Visible || Group.Parts.Count == 0 || !(ForestInstance.Transform is RigidTransform))
                {
                    continue;
                }

                Matrix Node = CopyRigidWorldMatrix(ForestInstance) * ReflectZ;
                bool InverseCull = ForestInstance.Transform.FlipFaces ^ UndoReflectZ ^ ViewReflects ^ ReverseCulling;
                foreach (MeshPart Part in Group.Parts)
                {
                    if (Part.Vertices == null || Part.Indices == null || Part.PrimitiveCount < 1 || !ClusterPart(Part, Translucent, Depth, Leaves, HasLeafTechnique, HasBarkTechnique))
                    {
                        continue;
                    }

                    ClusteredMesh ActiveMesh = DicForestMesh[Part].DrawMesh;
                    ActiveMesh.Node = Node;
                    ActiveMesh.InverseCull = InverseCull;
                    ListVisibleMesh.Add(ActiveMesh);
                }
            }
            return ListVisibleMesh;
        }

        bool ClusterPart(MeshPart Part, bool Translucent, bool Depth, bool Leaves, bool HasLeafTechnique, bool HasBarkTechnique)
        {
            if (Depth)
            {
                if (DicForestMesh[Part].IsLeaf)
                {
                    return Leaves && Part.ColorMap != null && HasLeafTechnique;
                }

                return HasBarkTechnique;
            }

            if (Part.Translucent != Translucent || Part.ColorMap == null)
            {
                return false;
            }

            if (DicForestMesh[Part].IsLeaf)
            {
                return HasLeafTechnique;
            }

            return HasBarkTechnique;
        }

        // The vertex shader reads each tree's rows from the visible trees the forest cull wrote, so only the part's vertices and its wind
        // are bound. Facing leaves carry their wind in their vertices and pass no WindVertices.
        void DrawIndirect(GraphicsDevice Device, VertexBuffer Vertices, VertexBuffer WindVertices, EffectTechnique Technique, RasterizerState Cull, BlendState Blend, DepthStencilState Depth,
            ComputeBuffer Arguments, int Offset, IndexBuffer Indices)
        {
            if (Technique == null || Indices == null)
            {
                return;
            }

            foreach (EffectPass Pass in Technique.Passes)
            {
                Pass.Apply();
                if (WindVertices == null)
                {
                    Device.SetVertexBuffer(Vertices);
                }
                else
                {
                    ArrayWindBindings[0] = new VertexBufferBinding(Vertices, 0, 0);
                    ArrayWindBindings[1] = new VertexBufferBinding(WindVertices, 0, 0);
                    Device.SetVertexBuffers(ArrayWindBindings);
                }
                Device.Indices = Indices;
                Device.RasterizerState = Cull;
                Device.BlendState = Blend;
                Device.DepthStencilState = Depth;
                Device.DrawIndexedInstancedIndirect(Microsoft.Xna.Framework.Graphics.PrimitiveType.TriangleList, Arguments, Offset);
            }
        }

        bool DrawLeafDepth(GraphicsDevice Device, Effect Depth, MeshPart Part, Matrix Node, Matrix Instance, Matrix View, Matrix Projection)
        {
            // The shadow effect is already loaded. Its Foliage pass cuts on the leaf texture.
            if (Depth == null)
            {
                return false;
            }

            EffectTechnique Technique = FindTechnique(Depth, "Foliage");
            if (Technique == null)
            {
                return false;
            }

            Matrix World = Node * Instance;
            SetMeshHeight(Depth, DicForestMesh[Part].MeshHeight);
            EffectParameter WorldParameter = Depth.Parameters["World"];
            EffectParameter ViewParameter = Depth.Parameters["ViewProj"];
            EffectParameter PivotParameter = Depth.Parameters["Pivot"];
            EffectParameter TimeParameter = Depth.Parameters["WindTime"];
            EffectParameter DirParameter = Depth.Parameters["WindDir"];
            EffectParameter StrengthParameter = Depth.Parameters["WindStrength"];
            EffectParameter CutParameter = Depth.Parameters["AlphaCut"];
            EffectParameter MapParameter = Depth.Parameters["ColorMap"];
            if (WorldParameter == null || ViewParameter == null || MapParameter == null)
            {
                return false;
            }

            WorldParameter.SetValue(World);
            ViewParameter.SetValue(View * Projection);
            if (PivotParameter != null)
            {
                PivotParameter.SetValue(World.Translation);
            }
            if (TimeParameter != null)
            {
                TimeParameter.SetValue(LeafEffect.Parameters["WindTime"].GetValueSingle());
            }
            if (DirParameter != null)
            {
                DirParameter.SetValue(LeafEffect.Parameters["WindDir"].GetValueVector2());
            }
            if (StrengthParameter != null)
            {
                StrengthParameter.SetValue(LeafEffect.Parameters["WindStrength"].GetValueSingle());
            }
            if (CutParameter != null)
            {
                CutParameter.SetValue(0.4f);
            }
            MapParameter.SetValue(Part.ColorMap);

            EffectTechnique Previous = Depth.CurrentTechnique;
            Depth.CurrentTechnique = Technique;
            Device.SetVertexBuffer(Part.Vertices);
            Device.Indices = Part.Indices;
            foreach (EffectPass Pass in Technique.Passes)
            {
                Pass.Apply();
                Device.RasterizerState = RasterizerState.CullNone;
                Device.BlendState = BlendState.Opaque;
                Device.DepthStencilState = DepthStencilState.Default;
                Device.DrawIndexedPrimitives(Microsoft.Xna.Framework.Graphics.PrimitiveType.TriangleList, 0, 0, Part.PrimitiveCount);
            }

            Depth.CurrentTechnique = Previous;
            return true;
        }

        // Facing leaves carry their wind in their vertices and pass no WindVertices.
        void DrawInstanced(GraphicsDevice Device, VertexBuffer Vertices, VertexBuffer WindVertices, IndexBuffer Indices, int PrimitiveCount, EffectTechnique Technique, RasterizerState Cull,
            BlendState Blend, DepthStencilState Depth, int Count)
        {
            foreach (EffectPass Pass in Technique.Passes)
            {
                Pass.Apply();
                if (WindVertices == null)
                {
                    ArrayMeshBindings[0] = new VertexBufferBinding(Vertices, 0, 0);
                    ArrayMeshBindings[1] = new VertexBufferBinding(Instances, 0, 1);
                    Device.SetVertexBuffers(ArrayMeshBindings);
                }
                else
                {
                    ArrayWindMeshBindings[0] = new VertexBufferBinding(Vertices, 0, 0);
                    ArrayWindMeshBindings[1] = new VertexBufferBinding(WindVertices, 0, 0);
                    ArrayWindMeshBindings[2] = new VertexBufferBinding(Instances, 0, 1);
                    Device.SetVertexBuffers(ArrayWindMeshBindings);
                }
                Device.Indices = Indices;
                Device.RasterizerState = Cull;
                Device.BlendState = Blend;
                Device.DepthStencilState = Depth;
                Device.DrawInstancedPrimitives(Microsoft.Xna.Framework.Graphics.PrimitiveType.TriangleList, 0, 0, PrimitiveCount, Count);
            }
        }

        void UploadInstances(GraphicsDevice Device, Matrix[] ArrayWorld, int Count)
        {
            if (ArrayInstanceScratch.Length < Count)
            {
                ArrayInstanceScratch = new InstanceVertex[Math.Max(Count, ArrayInstanceScratch.Length * 2)];
            }

            bool Changed = Count != UploadedInstances;
            for (int W = 0; W < Count; W++)
            {
                Matrix World = ArrayWorld[W];
                Vector4 Row0 = new Vector4(World.M11, World.M12, World.M13, World.M14);
                Vector4 Row1 = new Vector4(World.M21, World.M22, World.M23, World.M24);
                Vector4 Row2 = new Vector4(World.M31, World.M32, World.M33, World.M34);
                Vector4 Row3 = new Vector4(World.M41, World.M42, World.M43, World.M44);
                if (Row0 != ArrayInstanceScratch[W].Row0 || Row1 != ArrayInstanceScratch[W].Row1 || Row2 != ArrayInstanceScratch[W].Row2 || Row3 != ArrayInstanceScratch[W].Row3)
                {
                    Changed = true;
                    ArrayInstanceScratch[W].Row0 = Row0;
                    ArrayInstanceScratch[W].Row1 = Row1;
                    ArrayInstanceScratch[W].Row2 = Row2;
                    ArrayInstanceScratch[W].Row3 = Row3;
                }
            }

            if (Instances == null || Instances.IsDisposed || Instances.GraphicsDevice != Device || Instances.VertexCount < Count)
            {
                if (Instances != null && !Instances.IsDisposed)
                {
                    Instances.Dispose();
                }

                Instances = new DynamicVertexBuffer(Device, InstanceVertex.Declaration, Math.Max(Count, 256), BufferUsage.WriteOnly);
                Changed = true;
            }

            if (!Changed)
            {
                return;
            }

            Instances.SetData(ArrayInstanceScratch, 0, Count, SetDataOptions.Discard);
            UploadedInstances = Count;
        }

        void BindLeaf(Effect Effect, Matrix World, Matrix View, Matrix Projection, MeshPart Part)
        {
            BindLeaf(Effect, World, View, Projection, Part.ColorMap);
            SetMeshHeight(Effect, DicForestMesh[Part].MeshHeight);
            SetNormalMap(Effect, Part.NormalMap);
            EffectParameter CenterParameter = Effect.Parameters["FoliageCenter"];
            if (CenterParameter != null)
            {
                CenterParameter.SetValue(DicForestMesh[Part].Center);
            }
        }

        // Binds the part's normal map, or has the shader keep the mesh normals when the part has none.
        static void SetNormalMap(Effect Effect, Texture2D NormalMap)
        {
            EffectParameter StrengthParameter = Effect.Parameters["NormalStrength"];
            if (StrengthParameter == null)
            {
                return;
            }

            if (NormalMap == null)
            {
                StrengthParameter.SetValue(0f);
                return;
            }

            Effect.Parameters["NormalMap"].SetValue(NormalMap);
            StrengthParameter.SetValue(1f);
        }

        void BindLeaf(Effect Effect, Matrix World, Matrix View, Matrix Projection, Texture2D Texture)
        {
            Effect.Parameters["World"].SetValue(World);
            Effect.Parameters["ViewProj"].SetValue(View * Projection);
            Effect.Parameters["Pivot"].SetValue(World.Translation);
            Effect.Parameters["AlphaCut"].SetValue(0.4f);
            Effect.Parameters["ColorMap"].SetValue(Texture);
            // The shared forest effect already holds the frame's wind and light from PrepareWind. Only another effect needs them copied.
            if (Effect == LeafEffect)
            {
                return;
            }

            Effect.Parameters["WindTime"].SetValue(LeafEffect.Parameters["WindTime"].GetValueSingle());
            Effect.Parameters["WindDir"].SetValue(LeafEffect.Parameters["WindDir"].GetValueVector2());
            Effect.Parameters["WindStrength"].SetValue(LeafEffect.Parameters["WindStrength"].GetValueSingle());
            Effect.Parameters["SunDir"].SetValue(LeafEffect.Parameters["SunDir"].GetValueVector3());
            Effect.Parameters["SunColor"].SetValue(LeafEffect.Parameters["SunColor"].GetValueVector3());
            Effect.Parameters["Ambient"].SetValue(LeafEffect.Parameters["Ambient"].GetValueVector3());
            EffectParameter FillDirection = Effect.Parameters["FillDir"];
            if (FillDirection != null)
            {
                FillDirection.SetValue(LeafEffect.Parameters["FillDir"].GetValueVector3());
            }

            EffectParameter FillTint = Effect.Parameters["FillColor"];
            if (FillTint != null)
            {
                FillTint.SetValue(LeafEffect.Parameters["FillColor"].GetValueVector3());
            }
        }

        static void SetMeshHeight(Effect Shader, float MeshHeight)
        {
            EffectParameter HeightParameter = Shader.Parameters["MeshHeight"];
            if (HeightParameter != null)
            {
                HeightParameter.SetValue(MeshHeight);
            }
        }

        bool BarkPasses(Matrix World, Matrix View, Matrix Projection, MeshPart Part, out EffectPassCollection Passes)
        {
            Passes = null;
            if (LeafEffect == null || Part.ColorMap == null)
            {
                return false;
            }

            BindLeaf(LeafEffect, World, View, Projection, Part);
            foreach (EffectTechnique ActiveTechnique in LeafEffect.Techniques)
            {
                if (ActiveTechnique.Name != "Bark")
                {
                    continue;
                }

                LeafEffect.CurrentTechnique = ActiveTechnique;
                Passes = ActiveTechnique.Passes;
                return true;
            }

            return false;
        }

        private void PrepareMeshLevels(GraphicsDevice Device, MeshPart Part, int[] ArrayIndices)
        {
            if (Part.BindPositions == null)
            {
                return;
            }

            int[] ArrayDetail;
            int[] ArrayFar;
            if (Part.AlphaEffect != null || Part.Translucent)
            {
                ForestLod.SplitFoliage(Part.BindPositions, ArrayIndices, out ArrayDetail, out ArrayFar);
            }
            else
            {
                ForestLod.Split(Part.BindPositions, ArrayIndices, out ArrayDetail, out ArrayFar);
            }
            if (ArrayDetail != null && ArrayDetail.Length >= 3 && ArrayDetail.Length < ArrayIndices.Length)
            {
                DicForestMesh[Part].DetailIndices = new IndexBuffer(Device, IndexElementSize.ThirtyTwoBits, ArrayDetail.Length, BufferUsage.WriteOnly);
                DicForestMesh[Part].DetailIndices.SetData(ArrayDetail);
                DicForestMesh[Part].DetailPrimitives = ArrayDetail.Length / 3;
            }

            if (ArrayFar != null && ArrayFar.Length >= 3 && ArrayFar.Length < ArrayIndices.Length)
            {
                DicForestMesh[Part].FarIndices = new IndexBuffer(Device, IndexElementSize.ThirtyTwoBits, ArrayFar.Length, BufferUsage.WriteOnly);
                DicForestMesh[Part].FarIndices.SetData(ArrayFar);
                DicForestMesh[Part].FarPrimitives = ArrayFar.Length / 3;
            }
        }

        // The triangles one tree costs at the far level: the impostor's quad when it is captured, otherwise each part's lightest mesh.
        public int GetFarTriangleCount()
        {
            if (TreeImpostor != null && TreeImpostor.Ready)
            {
                return 2;
            }
            int Triangles = 0;
            foreach (ForestMeshData PartMesh in DicForestMesh.Values)
            {
                if (PartMesh.FarPrimitives > 0)
                {
                    Triangles += PartMesh.FarPrimitives;
                }
                else if (PartMesh.DetailPrimitives > 0)
                {
                    Triangles += PartMesh.DetailPrimitives;
                }
                else
                {
                    Triangles += PartMesh.AuthoredPrimitives;
                }
            }
            return Triangles;
        }

        // Captures the whole tree's impostor, bark and leaves, while the model loads.
        public void PrepareForestImpostors(Effect Effect)
        {
            if (TreeImpostor != null || HasMorphs)
            {
                return;
            }

            if (FindTechnique(Effect, "ImpostorCapture") == null || FindTechnique(Effect, "ImpostorBarkCapture") == null || FindTechnique(Effect, "ImpostorVisible") == null)
            {
                return;
            }

            // Both color passes' parts make up the whole tree. GetClusteredMeshes refills one list, so the first pass's parts are copied.
            List<ClusteredMesh> ListTreeMesh = new List<ClusteredMesh>(GetClusteredMeshes(Effect, false, false, false, false));
            ListTreeMesh.AddRange(GetClusteredMeshes(Effect, false, true, false, true));
            Vector3 Minimum = new Vector3(float.MaxValue);
            Vector3 Maximum = new Vector3(float.MinValue);
            foreach (ClusteredMesh TreeMesh in ListTreeMesh)
            {
                if (TreeMesh.Part.BindPositions == null)
                {
                    continue;
                }

                foreach (Vector3 Position in TreeMesh.Part.BindPositions)
                {
                    Vector3 Placed = Vector3.Transform(Position, TreeMesh.Node);
                    Minimum = Vector3.Min(Minimum, Placed);
                    Maximum = Vector3.Max(Maximum, Placed);
                }
            }

            if (Minimum.X > Maximum.X)
            {
                return;
            }

            Vector3 Center = (Minimum + Maximum) * 0.5f;
            float Radius = 0f;
            // The tree's reach from its upright axis through Center, which bounds its card's width.
            float Reach = 0f;
            List<FoliageImpostorPart> ListParts = new List<FoliageImpostorPart>();
            foreach (ClusteredMesh TreeMesh in ListTreeMesh)
            {
                MeshPart Part = TreeMesh.Part;
                if (Part.BindPositions != null)
                {
                    foreach (Vector3 Position in Part.BindPositions)
                    {
                        Vector3 Placed = Vector3.Transform(Position, TreeMesh.Node);
                        Radius = Math.Max(Radius, Vector3.Distance(Placed, Center));
                        Reach = Math.Max(Reach, new Vector2(Placed.X - Center.X, Placed.Z - Center.Z).Length());
                    }
                }

                ForestMeshData PartMesh = DicForestMesh[Part];
                ListParts.Add(new FoliageImpostorPart(Part.Vertices, Part.Indices, Part.PrimitiveCount, TreeMesh.Node, Part.ColorMap, Part.NormalMap, PartMesh.Center, PartMesh.IsLeaf));
            }

            TreeImpostor = new FoliageImpostor(Effect.GraphicsDevice, Center, Radius, TreeHeight, Reach, Maximum.Y - Center.Y, Center.Y - Minimum.Y);
            TreeImpostor.Capture(Effect, ListParts);
        }

        // The index counts of the clustered parts' levels for one kind of pass, built the first time the pass draws the model.
        public ForestLevelCounts GetForestLevelCounts(Effect Effect, bool Depth, bool Leaves)
        {
            bool Facing = !Depth && Leaves && PictureOptions.Trees <= 0;
            foreach (ForestLevelCounts ActiveCounts in ListLevelCounts)
            {
                if (ActiveCounts.PassEffect == Effect && ActiveCounts.Depth == Depth && ActiveCounts.Leaves == Leaves && ActiveCounts.Facing == Facing)
                {
                    return ActiveCounts;
                }
            }

            List<ClusteredMesh> ListPassMesh = GetClusteredMeshes(Effect, false, Leaves, Depth, Leaves);
            // The opaque color pass draws the impostor, as one more part after the meshes, and a depth pass with the leaves draws its
            // depth views. The other parts draw nothing at the far level.
            bool HasImpostor = TreeImpostor != null && TreeImpostor.Ready;
            bool DrawsImpostor = HasImpostor && !Depth && !Leaves;
            bool ImpostorReady = HasImpostor && !Depth;
            if (Depth)
            {
                DrawsImpostor = HasImpostor && Leaves && FindTechnique(Effect, "ImpostorDepth") != null;
                ImpostorReady = DrawsImpostor;
            }
            int Parts = ListPassMesh.Count;
            if (DrawsImpostor)
            {
                Parts++;
            }

            // Level 0 draws the full mesh, levels 1 and 2 the file's LOD1 and LOD2, and level 3 is the far level. A file without authored
            // levels draws the forest's own lighter mesh at level 1 and leaves level 2 empty, as do the lighter levels the file lacks.
            int LevelCount = ForestLevelCounts.LevelCount;
            uint[] ArrayIndexCounts = new uint[Parts * LevelCount];
            for (int P = 0; P < ListPassMesh.Count; P++)
            {
                MeshPart PassPart = ListPassMesh[P].Part;
                ForestMeshData PartMesh = DicForestMesh[PassPart];
                int AuthoredLevels = PartMesh.ListAuthoredPart.Count;
                for (int L = 0; L < LevelCount; L++)
                {
                    int TriangleCount = PartMesh.AuthoredPrimitives;
                    if (L == 3 && ImpostorReady)
                    {
                        TriangleCount = 0;
                    }
                    else if (L == 2 && Depth)
                    {
                        // The depth passes keep the forest's own thresholds, which sort no tree into level 2.
                        TriangleCount = 0;
                    }
                    else if (Facing && PartMesh.IsLeaf)
                    {
                        TriangleCount = PartMesh.ArrayFacingPrimitives[ArrayFacingLevels[L]];
                    }
                    else if (L <= 2 && AuthoredLevels > 0)
                    {
                        MeshPart LevelPart = GetLevelPart(PartMesh, PassPart, L);
                        TriangleCount = 0;
                        if (LevelPart != null)
                        {
                            TriangleCount = DicForestMesh[LevelPart].AuthoredPrimitives;
                        }
                    }
                    else if (L == 1 && PartMesh.DetailPrimitives > 0)
                    {
                        TriangleCount = PartMesh.DetailPrimitives;
                    }
                    else if (L == 2)
                    {
                        TriangleCount = 0;
                    }
                    else if (L == 3 && PartMesh.FarPrimitives > 0)
                    {
                        TriangleCount = PartMesh.FarPrimitives;
                    }
                    else if (L == 3 && PartMesh.DetailPrimitives > 0)
                    {
                        TriangleCount = PartMesh.DetailPrimitives;
                    }

                    ArrayIndexCounts[P * LevelCount + L] = Convert.ToUInt32(TriangleCount * 3);
                }
            }

            if (DrawsImpostor)
            {
                ArrayIndexCounts[ListPassMesh.Count * LevelCount + 3] = 6;
            }

            ForestLevelCounts PassCounts = new ForestLevelCounts(Effect, Depth, Leaves, Facing, ArrayIndexCounts, ImpostorReady, DrawsImpostor);
            ListLevelCounts.Add(PassCounts);
            return PassCounts;
        }

        // Draws the trees the forest cull sorted into the visible trees bound to the vertex shader. Each level's trees start at
        // VisibleStart + Level * Capacity, and the part's four draws read their counts from Arguments at FirstDraw + Part * 4. Only the
        // levels from FirstLevel to LastLevel can hold trees in this pass, and the others' draws are left out.
        public void DrawForestLevels(Effect Effect, Matrix View, Matrix Projection, ForestLevelCounts Counts, ComputeBuffer Arguments, int FirstDraw, int VisibleStart, int Capacity, int FirstLevel, int LastLevel)
        {
            if (IsDisposed || Effect == null || Arguments == null || Groups.Count == 0 || Scene == null || HasSkinned())
            {
                return;
            }

            bool Depth = Counts.Depth;
            bool Leaves = Counts.Leaves;
            GraphicsDevice Device = Effect.GraphicsDevice;
            EffectParameter VisibleStartParameter = Effect.Parameters["VisibleStart"];
            EffectTechnique Previous = Effect.CurrentTechnique;
            if (Depth)
            {
                Effect.Parameters["ViewProj"].SetValue(View * Projection);
            }

            EffectTechnique LeafTechnique;
            EffectTechnique BarkTechnique;
            if (Depth)
            {
                LeafTechnique = FindTechnique(Effect, "FoliageVisible");
                BarkTechnique = FindTechnique(Effect, "RigidVisible");
            }
            else
            {
                LeafTechnique = FindTechnique(Effect, "LeafVisible");
                BarkTechnique = FindTechnique(Effect, "BarkVisible");
            }

            // The Low tree setting draws the leaves' merged facing levels, opaque. The shadows keep the authored cards.
            bool FacingLeaves = Counts.Facing;
            EffectTechnique FacingTechnique = null;
            if (FacingLeaves)
            {
                FacingTechnique = FindTechnique(Effect, "LeafFacingVisible");
            }

            int PartIndex = 0;
            bool ViewReflects = !Depth && View.Determinant() < 0f;
            foreach (ClusteredMesh ActiveMesh in GetClusteredMeshes(Effect, ViewReflects, Leaves, Depth, Leaves))
            {
                if (PartIndex >= Counts.MeshParts)
                {
                    break;
                }

                MeshPart Part = ActiveMesh.Part;
                Matrix Node = ActiveMesh.Node;
                ForestMeshData PartMesh = DicForestMesh[Part];
                bool DrawsFacing = PartMesh.IsLeaf && FacingLeaves;
                EffectTechnique Technique = BarkTechnique;
                VertexBuffer Vertices = Part.Vertices;
                VertexBuffer WindVertices = PartMesh.WindVertices;
                if (DrawsFacing)
                {
                    Technique = FacingTechnique;
                    Vertices = PartMesh.FacingVertices;
                    WindVertices = null;
                }
                else if (PartMesh.IsLeaf)
                {
                    Technique = LeafTechnique;
                }

                // The part's parameters and states hold for its four levels, except the authored parts, which bind their own.
                RasterizerState Cull = RasterizerState.CullNone;
                BlendState Blend = BlendState.Opaque;
                DepthStencilState DepthState = DepthStencilState.Default;
                BindForestPart(Effect, Depth, View, Projection, Node, Part, PartMesh.IsLeaf);
                MeshPart BoundPart = Part;
                if (!Depth)
                {
                    if (!Part.Translucent && !Part.DoubleSided && !PartMesh.IsLeaf)
                    {
                        if (ActiveMesh.InverseCull)
                        {
                            Cull = RasterizerState.CullClockwise;
                        }
                        else
                        {
                            Cull = RasterizerState.CullCounterClockwise;
                        }
                    }

                    if (Part.Translucent && !DrawsFacing)
                    {
                        Blend = BlendState.NonPremultiplied;
                    }

                    if (Part.Translucent && !PartMesh.IsLeaf)
                    {
                        DepthState = DepthStencilState.DepthRead;
                    }
                }

                foreach (int DrawLevel in ArrayDrawLevels)
                {
                    // A level without triangles, such as the far level under the impostor, or one this pass cannot sort trees into, draws nothing.
                    int LevelDraw = PartIndex * ForestLevelCounts.LevelCount + DrawLevel;
                    if (DrawLevel < FirstLevel || DrawLevel > LastLevel || Counts.ArrayIndexCounts[LevelDraw] == 0)
                    {
                        continue;
                    }

                    int Offset = (FirstDraw + LevelDraw) * 20;
                    VisibleStartParameter.SetValue(Convert.ToSingle(VisibleStart + DrawLevel * Capacity));

                    VertexBuffer LevelVertices = Vertices;
                    VertexBuffer LevelWind = WindVertices;
                    IndexBuffer Indices = Part.Indices;
                    MeshPart LevelPart = Part;
                    // The level's part's node from the part's node: an authored level's own, and none for the part's own mesh space.
                    Matrix LevelPose = Matrix.Identity;
                    if (DrawsFacing)
                    {
                        Indices = PartMesh.ArrayFacingIndices[ArrayFacingLevels[DrawLevel]];
                    }
                    else if (DrawLevel <= 2 && PartMesh.ListAuthoredPart.Count > 0)
                    {
                        LevelPart = GetLevelPart(PartMesh, Part, DrawLevel);
                        LevelVertices = LevelPart.Vertices;
                        LevelWind = DicForestMesh[LevelPart].WindVertices;
                        Indices = LevelPart.Indices;
                        if (DrawLevel > 0)
                        {
                            LevelPose = PartMesh.ListAuthoredPose[DrawLevel - 1];
                        }
                    }
                    else if (DrawLevel == 1 && PartMesh.DetailIndices != null)
                    {
                        Indices = PartMesh.DetailIndices;
                    }
                    else if (DrawLevel == 3 && PartMesh.FarIndices != null)
                    {
                        Indices = PartMesh.FarIndices;
                    }
                    else if (DrawLevel == 3 && PartMesh.DetailIndices != null)
                    {
                        Indices = PartMesh.DetailIndices;
                    }

                    if (LevelPart != BoundPart)
                    {
                        BindForestPart(Effect, Depth, View, Projection, LevelPose * Node, LevelPart, PartMesh.IsLeaf);
                        BoundPart = LevelPart;
                    }

                    Effect.CurrentTechnique = Technique;
                    DrawIndirect(Device, LevelVertices, LevelWind, Technique, Cull, Blend, DepthState, Arguments, Offset, Indices);
                }

                PartIndex++;
            }

            if (Counts.DrawsImpostor && LastLevel == 3)
            {
                VisibleStartParameter.SetValue(Convert.ToSingle(VisibleStart + 3 * Capacity));
                // The impostors bend with the tree's whole transform, so the tree's height stays in its own space.
                SetMeshHeight(Effect, TreeHeight);
                if (Depth)
                {
                    TreeImpostor.DrawDepth(Effect, View, Projection, Arguments, (FirstDraw + Counts.MeshParts * ForestLevelCounts.LevelCount + 3) * 20);
                }
                else
                {
                    TreeImpostor.Draw(Effect, View, Projection, Arguments, (FirstDraw + Counts.MeshParts * ForestLevelCounts.LevelCount + 3) * 20);
                }
            }

            Effect.CurrentTechnique = Previous;
        }

        // Binds the part placed by Node for a forest pass: its depth values in a depth pass, otherwise its leaf or bark values.
        void BindForestPart(Effect Effect, bool Depth, Matrix View, Matrix Projection, Matrix Node, MeshPart Part, bool IsLeaf)
        {
            if (Depth)
            {
                BindPartDepth(Effect, Node, Part, IsLeaf);
                return;
            }

            BindLeaf(Effect, Node, View, Projection, Part);
            Effect.Parameters["PartWorld"].SetValue(Node);
        }

        // Binds one part's world and, for leaves, the wind and leaf texture the shadow effect cuts with.
        void BindPartDepth(Effect Depth, Matrix Node, MeshPart Part, bool IsLeaf)
        {
            Depth.Parameters["PartWorld"].SetValue(Node);
            SetMeshHeight(Depth, DicForestMesh[Part].MeshHeight);
            if (!IsLeaf)
            {
                return;
            }

            Depth.Parameters["World"].SetValue(Node);
            EffectParameter PivotParameter = Depth.Parameters["Pivot"];
            if (PivotParameter != null)
            {
                PivotParameter.SetValue(Node.Translation);
            }

            EffectParameter TimeParameter = Depth.Parameters["WindTime"];
            if (TimeParameter != null)
            {
                TimeParameter.SetValue(LeafEffect.Parameters["WindTime"].GetValueSingle());
            }

            EffectParameter DirectionParameter = Depth.Parameters["WindDir"];
            if (DirectionParameter != null)
            {
                DirectionParameter.SetValue(LeafEffect.Parameters["WindDir"].GetValueVector2());
            }

            EffectParameter StrengthParameter = Depth.Parameters["WindStrength"];
            if (StrengthParameter != null)
            {
                StrengthParameter.SetValue(LeafEffect.Parameters["WindStrength"].GetValueSingle());
            }

            EffectParameter CutParameter = Depth.Parameters["AlphaCut"];
            if (CutParameter != null)
            {
                CutParameter.SetValue(0.4f);
            }

            EffectParameter MapParameter = Depth.Parameters["ColorMap"];
            if (MapParameter != null)
            {
                MapParameter.SetValue(Part.ColorMap);
            }
        }

        static RigidVertex[] MirrorLeaves(RigidVertex[] ArraySource)
        {
            RigidVertex[] ArrayBoth = new RigidVertex[ArraySource.Length * 2];
            Array.Copy(ArraySource, ArrayBoth, ArraySource.Length);
            for (int S = 0; S < ArraySource.Length; S++)
            {
                ArrayBoth[ArraySource.Length + S] = ArraySource[S];
                ArrayBoth[ArraySource.Length + S].Normal = -ArraySource[S].Normal;
            }

            return ArrayBoth;
        }

        private struct InstanceVertex : IVertexType
        {
            public Vector4 Row0;
            public Vector4 Row1;
            public Vector4 Row2;
            public Vector4 Row3;

            public static readonly VertexDeclaration Declaration;

            VertexDeclaration IVertexType.VertexDeclaration => Declaration;

            static InstanceVertex()
            {
                Declaration = new VertexDeclaration(new VertexElement(0, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 1), new VertexElement(16, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 2), new VertexElement(32, VertexElementFormat.Vector4,
                    VertexElementUsage.TextureCoordinate, 3), new VertexElement(48, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 4));
            }

        }

    }
}
