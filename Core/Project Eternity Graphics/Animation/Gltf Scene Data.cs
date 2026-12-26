using System.Collections.Generic;
using System.Text.RegularExpressions;
using SharpGLTF.Runtime;
using SharpGLTF.Schema2;

namespace ProjectEternity.Core.Graphics
{
    // Authored glTF data shared by model rendering and visual-effect playback.
    public sealed class GltfSceneData
    {
        private static readonly Regex BaseColorPointer;
        private static readonly Regex BaseColorOffsetPointer;
        private static readonly Regex LightIntensityPointer;

        public readonly ModelRoot Root;
        public readonly Scene SourceScene;
        internal readonly Dictionary<int, GltfAuthoredLod> DicAuthoredLods;
        // The authored LOD groups by the name of their full-detail node, so a model finds a drawable's group without going through all of them.
        public readonly Dictionary<string, List<GltfAuthoredLod>> DicAuthoredLodsByNodeName;
        // The scene pose of each authored LOD group's full-detail node, for drawables whose node name and mesh are shared by several groups.
        // Node.WorldMatrix looks for each parent among all the nodes, so the poses come from one walk down the tree.
        public readonly Dictionary<int, System.Numerics.Matrix4x4> DicWorldMatrixByAuthoredLodNode;
        public readonly List<string> ListAnimationName;
        public readonly float[] ArrayAnimationDuration;
        public readonly bool[] ArrayUvOnlyAnimation;
        public readonly List<GltfMaterialAnimation> ListMaterialAnimation;
        public readonly List<GltfLightAnimation> ListLightAnimation;
        private readonly Dictionary<Material, GltfMaterialData> DicMaterial;
        private readonly Dictionary<MeshPrimitive, GltfMeshData> DicMesh;
        private readonly GltfMaterialData DefaultMaterial;

        static GltfSceneData()
        {
            BaseColorPointer = new Regex(@"^/materials/(\d+)/pbrMetallicRoughness/baseColorFactor$");
            BaseColorOffsetPointer = new Regex(@"^/materials/(\d+)/pbrMetallicRoughness/baseColorTexture/extensions/KHR_texture_transform/offset$");
            LightIntensityPointer = new Regex(@"^/extensions/KHR_lights_punctual/lights/(\d+)/intensity$");
        }

        public GltfSceneData(string FilePath, GltfModelImportOptions Options)
            : this(LoadModel(FilePath, Options))
        {
            if (Options.UseAuthoredLods)
            {
                GltfAuthoredLod.Read(FilePath, Root, SourceScene, DicAuthoredLods);
            }
            foreach (GltfAuthoredLod Detail in DicAuthoredLods.Values)
            {
                string NodeName = Root.LogicalNodes[Detail.ArrayNodes[0]].Name;
                if (NodeName == null)
                {
                    NodeName = string.Empty;
                }
                List<GltfAuthoredLod> ListSameName;
                if (!DicAuthoredLodsByNodeName.TryGetValue(NodeName, out ListSameName))
                {
                    ListSameName = new List<GltfAuthoredLod>();
                    DicAuthoredLodsByNodeName.Add(NodeName, ListSameName);
                }
                ListSameName.Add(Detail);
            }
            if (DicAuthoredLods.Count > 0)
            {
                foreach (Node RootNode in SourceScene.VisualChildren)
                {
                    AddAuthoredLodWorldMatrices(RootNode, System.Numerics.Matrix4x4.Identity);
                }
            }
        }

        public GltfSceneData(ModelRoot Root)
        {
            this.Root = Root;
            DicAuthoredLods = new Dictionary<int, GltfAuthoredLod>();
            DicAuthoredLodsByNodeName = new Dictionary<string, List<GltfAuthoredLod>>();
            DicWorldMatrixByAuthoredLodNode = new Dictionary<int, System.Numerics.Matrix4x4>();
            DicMaterial = new Dictionary<Material, GltfMaterialData>();
            DicMesh = new Dictionary<MeshPrimitive, GltfMeshData>();
            DefaultMaterial = new GltfMaterialData(null);
            SourceScene = Root.DefaultScene;
            if (SourceScene == null && Root.LogicalScenes.Count > 0)
            {
                SourceScene = Root.LogicalScenes[0];
            }
            ListAnimationName = new List<string>();
            ListMaterialAnimation = new List<GltfMaterialAnimation>();
            ListLightAnimation = new List<GltfLightAnimation>();
            ArrayAnimationDuration = new float[Root.LogicalAnimations.Count];
            ArrayUvOnlyAnimation = new bool[Root.LogicalAnimations.Count];
            foreach (Animation ActiveAnimation in Root.LogicalAnimations)
            {
                string AnimationName = ActiveAnimation.Name;
                if (string.IsNullOrWhiteSpace(AnimationName))
                {
                    AnimationName = "Animation " + ActiveAnimation.LogicalIndex;
                }
                if (ListAnimationName.Contains(AnimationName))
                {
                    AnimationName += " (" + (ActiveAnimation.LogicalIndex + 1) + ")";
                }
                ListAnimationName.Add(AnimationName);
                ArrayAnimationDuration[ActiveAnimation.LogicalIndex] = ActiveAnimation.Duration;
                bool HasUvChannel = false;
                bool HasOtherChannel = false;
                foreach (AnimationChannel ActiveChannel in ActiveAnimation.Channels)
                {
                    if (ActiveChannel.TargetNodePath != PropertyPath.pointer)
                    {
                        HasOtherChannel = true;
                        continue;
                    }
                    string Pointer = ActiveChannel.TargetPointerPath;
                    if (Pointer == null)
                    {
                        Pointer = string.Empty;
                    }
                    Match ColorPointer = BaseColorPointer.Match(Pointer);
                    Match UvPointer = BaseColorOffsetPointer.Match(Pointer);
                    Match IntensityPointer = LightIntensityPointer.Match(Pointer);
                    if (ColorPointer.Success)
                    {
                        GltfMaterialAnimation MaterialAnimation = new GltfMaterialAnimation(ActiveAnimation.LogicalIndex, int.Parse(ColorPointer.Groups[1].Value), ActiveAnimation.Duration);
                        MaterialAnimation.ColorSampler = ActiveChannel.GetSamplerOrNull<System.Numerics.Vector4>();
                        ListMaterialAnimation.Add(MaterialAnimation);
                        HasOtherChannel = true;
                    }
                    else if (UvPointer.Success)
                    {
                        GltfMaterialAnimation MaterialAnimation = new GltfMaterialAnimation(ActiveAnimation.LogicalIndex, int.Parse(UvPointer.Groups[1].Value), ActiveAnimation.Duration);
                        MaterialAnimation.UvSampler = ActiveChannel.GetSamplerOrNull<System.Numerics.Vector2>();
                        System.Text.Json.Nodes.JsonNode UvAnimation = GltfRenderingMetadata.Get(Root.LogicalMaterials[MaterialAnimation.MaterialIndex], "uvAnimation");
                        if (UvAnimation != null)
                        {
                            MaterialAnimation.AccumulateUvLoops = UvAnimation["accumulateLoops"].GetValue<bool>();
                        }
                        if (MaterialAnimation.UvSampler != null)
                        {
                            ListMaterialAnimation.Add(MaterialAnimation);
                            HasUvChannel = true;
                        }
                    }
                    else if (IntensityPointer.Success)
                    {
                        ListLightAnimation.Add(new GltfLightAnimation(ActiveAnimation.LogicalIndex, int.Parse(IntensityPointer.Groups[1].Value), ActiveChannel.GetSamplerOrNull<float>().CreateCurveSampler(true)));
                        HasOtherChannel = true;
                    }
                    else
                    {
                        HasOtherChannel = true;
                    }
                }
                ArrayUvOnlyAnimation[ActiveAnimation.LogicalIndex] = HasUvChannel && !HasOtherChannel;
            }
        }

        private void AddAuthoredLodWorldMatrices(Node SourceNode, System.Numerics.Matrix4x4 ParentWorld)
        {
            System.Numerics.Matrix4x4 World = SourceNode.LocalMatrix * ParentWorld;
            if (DicAuthoredLods.ContainsKey(SourceNode.LogicalIndex))
            {
                DicWorldMatrixByAuthoredLodNode.Add(SourceNode.LogicalIndex, World);
            }
            foreach (Node ChildNode in SourceNode.VisualChildren)
            {
                AddAuthoredLodWorldMatrices(ChildNode, World);
            }
        }

        internal IEnumerable<Mesh> RenderMeshes()
        {
            foreach (Node MeshNode in Node.Flatten(SourceScene))
            {
                if (MeshNode.Mesh != null)
                {
                    yield return MeshNode.Mesh;
                }
            }
            foreach (GltfAuthoredLod Detail in DicAuthoredLods.Values)
            {
                for (int L = 1; L < Detail.ArrayNodes.Length; L++)
                {
                    yield return Root.LogicalNodes[Detail.ArrayNodes[L]].Mesh;
                }
            }
        }

        public SceneInstance CreateScene(bool IsolateMemory)
        {
            return CreateSceneTemplate(IsolateMemory).CreateInstance();
        }

        // Building the template walks the whole node tree and its animations; a model prepared in the background builds it there.
        public SceneTemplate CreateSceneTemplate(bool IsolateMemory)
        {
            RuntimeOptions Options = new RuntimeOptions();
            Options.IsolateMemory = IsolateMemory;

            // SharpGLTF also computes the normals and the tangents of every mesh and morph target, for the size of the scene, which nothing reads.
            // It takes up to half a second for a creature, so the meshes are empty while it reads the nodes and their animations.
            List<GltfPrimitiveAccessors> ListPrimitiveAccessors = new List<GltfPrimitiveAccessors>();
            foreach (Mesh ActiveMesh in Root.LogicalMeshes)
            {
                foreach (MeshPrimitive ActivePrimitive in ActiveMesh.Primitives)
                {
                    GltfPrimitiveAccessors PrimitiveAccessors = new GltfPrimitiveAccessors(ActivePrimitive);
                    PrimitiveAccessors.EmptyPrimitive();
                    ListPrimitiveAccessors.Add(PrimitiveAccessors);
                }
            }

            SceneTemplate NewTemplate = SceneTemplate.Create(SourceScene, Options);
            foreach (GltfPrimitiveAccessors PrimitiveAccessors in ListPrimitiveAccessors)
            {
                PrimitiveAccessors.RestorePrimitive();
            }

            return NewTemplate;
        }

        public GltfMaterialData GetMaterial(Material Material)
        {
            if (Material == null)
            {
                return DefaultMaterial;
            }
            GltfMaterialData MaterialData;
            if (!DicMaterial.TryGetValue(Material, out MaterialData))
            {
                MaterialData = new GltfMaterialData(Material);
                DicMaterial.Add(Material, MaterialData);
            }
            return MaterialData;
        }

        public GltfMeshData GetMesh(MeshPrimitive Primitive)
        {
            GltfMeshData MeshData;
            if (!DicMesh.TryGetValue(Primitive, out MeshData))
            {
                MeshData = new GltfMeshData(Primitive);
                DicMesh.Add(Primitive, MeshData);
            }
            return MeshData;
        }

        private static ModelRoot LoadModel(string FilePath, GltfModelImportOptions Options)
        {
            ModelRoot Root = ModelRoot.Load(FilePath);
            if (Options.PrepareModel != null)
            {
                Options.PrepareModel.Invoke(Root);
            }
            return Root;
        }
    }
}
