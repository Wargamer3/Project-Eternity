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

        public readonly ModelRoot Root;
        public readonly Scene SourceScene;
        public readonly List<string> ListAnimationName;
        public readonly float[] ArrayAnimationDuration;
        public readonly bool[] ArrayUvOnlyAnimation;
        public readonly List<GltfMaterialAnimation> ListMaterialAnimation;
        private readonly Dictionary<Material, GltfMaterialData> DicMaterial;
        private readonly Dictionary<MeshPrimitive, GltfMeshData> DicMesh;
        private readonly GltfMaterialData DefaultMaterial;

        static GltfSceneData()
        {
            BaseColorPointer = new Regex(@"^/materials/(\d+)/pbrMetallicRoughness/baseColorFactor$");
            BaseColorOffsetPointer = new Regex(@"^/materials/(\d+)/pbrMetallicRoughness/baseColorTexture/extensions/KHR_texture_transform/offset$");
        }

        public GltfSceneData(string FilePath, GltfModelImportOptions Options)
            : this(LoadModel(FilePath, Options))
        {
        }

        public GltfSceneData(ModelRoot Root)
        {
            this.Root = Root;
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
                    else
                    {
                        HasOtherChannel = true;
                    }
                }
                ArrayUvOnlyAnimation[ActiveAnimation.LogicalIndex] = HasUvChannel && !HasOtherChannel;
            }
        }

        public SceneInstance CreateScene(bool IsolateMemory)
        {
            RuntimeOptions Options = new RuntimeOptions();
            Options.IsolateMemory = IsolateMemory;
            return SceneTemplate.Create(SourceScene, Options).CreateInstance();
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
