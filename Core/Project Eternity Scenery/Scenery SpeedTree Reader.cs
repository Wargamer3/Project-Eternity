using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SharpGLTF.Schema2;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// Grows the trees of a scene's PE_speedtrees extension and places them for the nodes that carry a PE_speedtree extension. A node's transform
    /// takes the tree's Z-up space to glTF's axes; it is taken back to Unreal's axes, where the tree is turned and placed as the original does, by swapping Y and Z
    /// on both sides.
    /// </summary>
    public sealed class ScenerySpeedTreeReader
    {
        /// <summary>
        /// The length below which an axis of a placement is kept as it is when its scale is taken off, as Unreal's RemoveScaling does.
        /// </summary>
        private const float RemoveScalingTolerance = 1e-8f;

        private static readonly System.Numerics.Matrix4x4 UnrealToGltf;

        private readonly GraphicsDevice GraphicsDevice;
        private readonly SceneryModel LoadedModel;
        private readonly Dictionary<int, SceneryMaterial> DicMaterialByIndex;
        private readonly SceneryLightMapReader LightMapReader;

        static ScenerySpeedTreeReader()
        {
            UnrealToGltf = new System.Numerics.Matrix4x4(1f, 0f, 0f, 0f, 0f, 0f, 1f, 0f, 0f, 1f, 0f, 0f, 0f, 0f, 0f, 1f);
        }

        public ScenerySpeedTreeReader(GraphicsDevice GraphicsDevice, SceneryModel LoadedModel, Dictionary<int, SceneryMaterial> DicMaterialByIndex,
            SceneryLightMapReader LightMapReader)
        {
            this.GraphicsDevice = GraphicsDevice;
            this.LoadedModel = LoadedModel;
            this.DicMaterialByIndex = DicMaterialByIndex;
            this.LightMapReader = LightMapReader;
        }

        /// <summary>
        /// Grows each tree of the scene's extension, in its order, into the scenery's tree models, and makes the zero light map samples
        /// their parts are drawn with when they have none.
        /// </summary>
        public void AddModels(ModelRoot Root, JsonObject TreesContent)
        {
            int LargestVertexCount = ScenerySpeedTreeModel.BillboardVertexCount;
            foreach (JsonNode ListedTree in TreesContent["trees"].AsArray())
            {
                JsonObject TreeContent = ListedTree.AsObject();
                ArraySegment<byte> SptContent = Root.LogicalBufferViews[TreeContent["spt"].GetValue<int>()].Content;
                byte[] ArraySpt = new byte[SptContent.Count];
                Array.Copy(SptContent.Array, SptContent.Offset, ArraySpt, 0, SptContent.Count);
                SpeedTreeWindProperties WindProperties = CreateWindProperties(TreeContent["wind"].AsObject());
                string TreeName = TreeContent["name"].GetValue<string>();
                LoadedModel.ListSpeedTreeModel.Add(new ScenerySpeedTreeModel(GraphicsDevice, TreeName, ArraySpt, TreeContent["randomSeed"].GetValue<int>(), TreeContent["sink"].GetValue<float>(), WindProperties));
            }

            foreach (ScenerySpeedTreeModel GrownModel in LoadedModel.ListSpeedTreeModel)
            {
                LargestVertexCount = Math.Max(LargestVertexCount, GrownModel.BranchVertexCount);
                LargestVertexCount = Math.Max(LargestVertexCount, GrownModel.LeafCardVertexCount);
                LargestVertexCount = Math.Max(LargestVertexCount, GrownModel.MeshLeafVertexCount);
            }

            LoadedModel.NoSpeedTreeLightMap = new VertexBuffer(GraphicsDevice, SceneryLightMapVertex.Declaration, LargestVertexCount, BufferUsage.WriteOnly);
            LoadedModel.NoSpeedTreeLightMap.SetData(new SceneryLightMapVertex[LargestVertexCount]);
        }

        private static SpeedTreeWindProperties CreateWindProperties(JsonObject WindContent)
        {
            SpeedTreeWindProperties WindProperties = new SpeedTreeWindProperties();
            WindProperties.MaxBendAngle = WindContent["maxBendAngle"].GetValue<float>();
            WindProperties.BranchExponent = WindContent["branchExponent"].GetValue<float>();
            WindProperties.LeafExponent = WindContent["leafExponent"].GetValue<float>();
            WindProperties.Response = WindContent["response"].GetValue<float>();
            WindProperties.ResponseLimiter = WindContent["responseLimiter"].GetValue<float>();
            WindProperties.GustingStrength = WindContent["gustingStrength"].GetValue<float>();
            WindProperties.GustingFrequency = WindContent["gustingFrequency"].GetValue<float>();
            WindProperties.GustingDuration = WindContent["gustingDuration"].GetValue<float>();
            WindProperties.BranchHorizontalLowWindAngle = WindContent["branchHorizontalLowWindAngle"].GetValue<float>();
            WindProperties.BranchHorizontalLowWindSpeed = WindContent["branchHorizontalLowWindSpeed"].GetValue<float>();
            WindProperties.BranchHorizontalHighWindAngle = WindContent["branchHorizontalHighWindAngle"].GetValue<float>();
            WindProperties.BranchHorizontalHighWindSpeed = WindContent["branchHorizontalHighWindSpeed"].GetValue<float>();
            WindProperties.BranchVerticalLowWindAngle = WindContent["branchVerticalLowWindAngle"].GetValue<float>();
            WindProperties.BranchVerticalLowWindSpeed = WindContent["branchVerticalLowWindSpeed"].GetValue<float>();
            WindProperties.BranchVerticalHighWindAngle = WindContent["branchVerticalHighWindAngle"].GetValue<float>();
            WindProperties.BranchVerticalHighWindSpeed = WindContent["branchVerticalHighWindSpeed"].GetValue<float>();
            WindProperties.LeafRockingLowWindAngle = WindContent["leafRockingLowWindAngle"].GetValue<float>();
            WindProperties.LeafRockingLowWindSpeed = WindContent["leafRockingLowWindSpeed"].GetValue<float>();
            WindProperties.LeafRockingHighWindAngle = WindContent["leafRockingHighWindAngle"].GetValue<float>();
            WindProperties.LeafRockingHighWindSpeed = WindContent["leafRockingHighWindSpeed"].GetValue<float>();
            WindProperties.LeafRustlingLowWindAngle = WindContent["leafRustlingLowWindAngle"].GetValue<float>();
            WindProperties.LeafRustlingLowWindSpeed = WindContent["leafRustlingLowWindSpeed"].GetValue<float>();
            WindProperties.LeafRustlingHighWindAngle = WindContent["leafRustlingHighWindAngle"].GetValue<float>();
            WindProperties.LeafRustlingHighWindSpeed = WindContent["leafRustlingHighWindSpeed"].GetValue<float>();
            return WindProperties;
        }

        /// <summary>
        /// Places a node's tree with the parts it draws. A part drawn without vertices, or without a material, is left out.
        /// </summary>
        public void AddTree(ModelRoot Root, Node TreeNode, JsonObject TreeContent)
        {
            ScenerySpeedTreeModel Model = LoadedModel.ListSpeedTreeModel[TreeContent["tree"].GetValue<int>()];
            System.Numerics.Matrix4x4 TreeToScenery = TreeNode.WorldMatrix;
            System.Numerics.Matrix4x4 LocalToWorld = UnrealToGltf * TreeToScenery * UnrealToGltf;
            System.Numerics.Matrix4x4 RotationOnly;
            System.Numerics.Matrix4x4.Invert(GetRotation(LocalToWorld), out RotationOnly);
            System.Numerics.Vector3 TreeCenter = (Model.BoundingBox.Minimum + Model.BoundingBox.Maximum) * 0.5f;
            System.Numerics.Vector3 SceneryCenter = System.Numerics.Vector3.Transform(new System.Numerics.Vector3(TreeCenter.X, TreeCenter.Z, TreeCenter.Y), TreeToScenery);
            ScenerySpeedTree NewTree = new ScenerySpeedTree(TreeNode.Name, Model, ToXna(RotationOnly), ToXna(RotationOnly * LocalToWorld), ToXna(TreeToScenery),
                TreeContent["lodNearDistance"].GetValue<float>(), TreeContent["lodFarDistance"].GetValue<float>(), TreeContent["lodLevelOverride"].GetValue<float>(),
                TreeContent["windMatrixOffset"].GetValue<int>(), new Vector3(SceneryCenter.X, SceneryCenter.Y, SceneryCenter.Z), SceneryCullDistanceExtension.GetMaxDrawDistance(TreeNode));

            JsonObject LightMapsContent = new JsonObject();
            JsonNode LightMapsNode;
            if (TreeContent.TryGetPropertyValue("lightMaps", out LightMapsNode))
            {
                LightMapsContent = LightMapsNode.AsObject();
            }

            bool UseBranches = TreeContent["useBranches"].GetValue<bool>();
            bool UseFronds = TreeContent["useFronds"].GetValue<bool>();
            if (Model.BranchVertices != null && (UseBranches || UseFronds))
            {
                SceneryLightMap BranchLightMap = CreateLightMap(Root, LightMapsContent, "branches", Model.BranchVertexCount);
                if (UseBranches)
                {
                    NewTree.Branches = CreatePart(ScenerySpeedTreePart.Shapes.Branch, TreeContent, "branchMaterial", Model.BranchVertices, BranchLightMap, Model.ListBranchRange);
                }

                if (UseFronds)
                {
                    NewTree.Fronds = CreatePart(ScenerySpeedTreePart.Shapes.Branch, TreeContent, "frondMaterial", Model.BranchVertices, BranchLightMap, Model.ListFrondRange);
                }
            }

            if (TreeContent["useBillboards"].GetValue<bool>())
            {
                SceneryLightMap BillboardLightMap = CreateLightMap(Root, LightMapsContent, "billboards", ScenerySpeedTreeModel.BillboardVertexCount);
                NewTree.Billboards = CreatePart(ScenerySpeedTreePart.Shapes.Billboard, TreeContent, "billboardMaterial", null, BillboardLightMap, Model.ListBillboardRange);
            }

            if (TreeContent["useLeaves"].GetValue<bool>())
            {
                if (Model.LeafCardVertices != null)
                {
                    SceneryLightMap LeafCardLightMap = CreateLightMap(Root, LightMapsContent, "leafCards", Model.LeafCardVertexCount);
                    NewTree.LeafCards = CreatePart(ScenerySpeedTreePart.Shapes.LeafCard, TreeContent, "leafMaterial", Model.LeafCardVertices, LeafCardLightMap, Model.ListLeafCardRange);
                }

                if (Model.MeshLeafVertices != null)
                {
                    SceneryLightMap MeshLeafLightMap = CreateLightMap(Root, LightMapsContent, "meshLeaves", Model.MeshLeafVertexCount);
                    NewTree.MeshLeaves = CreatePart(ScenerySpeedTreePart.Shapes.LeafMesh, TreeContent, "leafMaterial", Model.MeshLeafVertices, MeshLeafLightMap, Model.ListMeshLeafRange);
                }
            }

            LoadedModel.ListSpeedTree.Add(NewTree);
        }

        /// <summary>
        /// A part's vertex light map, or null when the node has none for it.
        /// </summary>
        private SceneryLightMap CreateLightMap(ModelRoot Root, JsonObject LightMapsContent, string PartName, int VertexCount)
        {
            JsonNode PartLightMap;
            if (!LightMapsContent.TryGetPropertyValue(PartName, out PartLightMap))
            {
                return null;
            }

            return LightMapReader.CreateVertexLightMap(Root, PartLightMap.AsObject(), VertexCount);
        }

        /// <summary>
        /// A part drawn with its material, or null when the node gives it none.
        /// </summary>
        private ScenerySpeedTreePart CreatePart(ScenerySpeedTreePart.Shapes Shape, JsonObject TreeContent, string MaterialProperty, VertexBuffer PartVertices,
            SceneryLightMap PartLightMap, List<SpeedTreeDrawRange> ListRange)
        {
            JsonNode MaterialNode;
            if (!TreeContent.TryGetPropertyValue(MaterialProperty, out MaterialNode))
            {
                return null;
            }

            return new ScenerySpeedTreePart(Shape, DicMaterialByIndex[MaterialNode.GetValue<int>()], PartVertices, PartLightMap, ListRange);
        }

        /// <summary>
        /// The rotation of a placement, as Unreal's RemoveScaling leaves it with its translation taken off: each axis made of unit length.
        /// </summary>
        private static System.Numerics.Matrix4x4 GetRotation(System.Numerics.Matrix4x4 LocalToWorld)
        {
            System.Numerics.Vector3 AxisX = RemoveScaling(new System.Numerics.Vector3(LocalToWorld.M11, LocalToWorld.M12, LocalToWorld.M13));
            System.Numerics.Vector3 AxisY = RemoveScaling(new System.Numerics.Vector3(LocalToWorld.M21, LocalToWorld.M22, LocalToWorld.M23));
            System.Numerics.Vector3 AxisZ = RemoveScaling(new System.Numerics.Vector3(LocalToWorld.M31, LocalToWorld.M32, LocalToWorld.M33));
            return new System.Numerics.Matrix4x4(AxisX.X, AxisX.Y, AxisX.Z, 0f, AxisY.X, AxisY.Y, AxisY.Z, 0f, AxisZ.X, AxisZ.Y, AxisZ.Z, 0f, 0f, 0f, 0f, 1f);
        }

        private static System.Numerics.Vector3 RemoveScaling(System.Numerics.Vector3 Axis)
        {
            float SquareSum = Axis.LengthSquared();
            if (SquareSum <= RemoveScalingTolerance)
            {
                return Axis;
            }

            return Axis / Convert.ToSingle(Math.Sqrt(SquareSum));
        }

        private static Matrix ToXna(System.Numerics.Matrix4x4 Source)
        {
            return new Matrix(Source.M11, Source.M12, Source.M13, Source.M14, Source.M21, Source.M22, Source.M23, Source.M24,
                Source.M31, Source.M32, Source.M33, Source.M34, Source.M41, Source.M42, Source.M43, Source.M44);
        }
    }
}
