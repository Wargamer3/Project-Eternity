using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json.Nodes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SharpGLTF.IO;
using SharpGLTF.Schema2;
using GltfMesh = SharpGLTF.Schema2.Mesh;
using GltfTexture = SharpGLTF.Schema2.Texture;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// Reads a glTF scenery into a SceneryModel: each material, each mesh with its primitives, and an instance for each node of the default scene
    /// that draws a mesh, placed by the node's world matrix. Each image is made into one texture, whatever the materials sharing it, with its texels
    /// as stored: a graph may read the alpha as a mask, so a texel without alpha keeps its colour. A material runs its PE_material_graph extension,
    /// or else a graph of its base colour. An instance takes its light map from its node's PE_light_map extension, and the scenery its lights
    /// from the scene's PE_scenery_lighting extension. A mesh with a PE_terrain_layers extension draws its layers times their weights; a layer is
    /// left out where it weighs nothing. The scene's PE_height_fog, PE_reflection_captures and PE_post_process extensions give the scenery its fog,
    /// its planar reflections and its post-process, and a node's PE_translucent_pass extension the pass of its blended primitives. The scene's
    /// PE_speedtrees extension gives the SpeedTree models that nodes with a PE_speedtree extension place, and its PE_collision extension the shapes and
    /// physical materials that nodes with a PE_collider extension block rigid bodies with. Its PE_particle_systems extension gives the particle systems
    /// that nodes with a PE_particle_system extension place, each run from its load.
    /// </summary>
    public sealed class SceneryGltfReader
    {
        private const string BaseColorChannel = "BaseColor";
        private const string PositionAttribute = "POSITION";
        private const string NormalAttribute = "NORMAL";
        private const string TangentAttribute = "TANGENT";
        private const string FirstTextureCoordinateAttribute = "TEXCOORD_0";
        private const string SecondTextureCoordinateAttribute = "TEXCOORD_1";
        private const string LayerAlphaAttribute = "_LAYER_ALPHA";
        private const int TriangleCornerCount = 3;

        /// <summary>
        /// Swaps Y and Z, which takes Unreal's Z-up axes to glTF's and back.
        /// </summary>
        private static readonly System.Numerics.Matrix4x4 UnrealToGltf = new System.Numerics.Matrix4x4(1f, 0f, 0f, 0f, 0f, 0f, 1f, 0f, 0f, 1f, 0f, 0f, 0f, 0f, 0f, 1f);

        private readonly GraphicsDevice GraphicsDevice;
        private readonly SceneryModel LoadedModel;
        private readonly Dictionary<int, Texture2D> DicTextureByImage;
        private readonly Dictionary<int, SceneryMaterial> DicMaterialByIndex;
        private readonly Dictionary<int, SceneryMesh> DicMeshByIndex;

        /// <summary>
        /// The glTF primitives each mesh kept, in the order of its SceneryPrimitives.
        /// </summary>
        private readonly Dictionary<int, List<int>> DicKeptPrimitiveByMesh;
        private readonly List<SceneryMaterialTexture> ListTextureByIndex;
        private readonly SceneryMaterialTexture WhiteTexture;
        private readonly SceneryMaterial DefaultMaterial;

        static SceneryGltfReader()
        {
            ExtensionsFactory.RegisterExtension<Material, SceneryMaterialGraphExtension>(SceneryMaterialGraphExtension.ExtensionName, CreateGraphExtension);
            ExtensionsFactory.RegisterExtension<Node, SceneryLightMapExtension>(SceneryLightMapExtension.ExtensionName, CreateLightMapExtension);
            ExtensionsFactory.RegisterExtension<Scene, SceneryLightingExtension>(SceneryLightingExtension.ExtensionName, CreateLightingExtension);
            ExtensionsFactory.RegisterExtension<GltfMesh, SceneryTerrainLayersExtension>(SceneryTerrainLayersExtension.ExtensionName, CreateTerrainLayersExtension);
            ExtensionsFactory.RegisterExtension<Scene, SceneryFogExtension>(SceneryFogExtension.ExtensionName, CreateFogExtension);
            ExtensionsFactory.RegisterExtension<Scene, SceneryReflectionsExtension>(SceneryReflectionsExtension.ExtensionName, CreateReflectionsExtension);
            ExtensionsFactory.RegisterExtension<Scene, SceneryPostProcessExtension>(SceneryPostProcessExtension.ExtensionName, CreatePostProcessExtension);
            ExtensionsFactory.RegisterExtension<Node, SceneryTranslucentPassExtension>(SceneryTranslucentPassExtension.ExtensionName, CreateTranslucentPassExtension);
            ExtensionsFactory.RegisterExtension<Node, SceneryCullDistanceExtension>(SceneryCullDistanceExtension.ExtensionName, CreateCullDistanceExtension);
            ExtensionsFactory.RegisterExtension<Scene, ScenerySpeedTreesExtension>(ScenerySpeedTreesExtension.ExtensionName, CreateSpeedTreesExtension);
            ExtensionsFactory.RegisterExtension<Node, ScenerySpeedTreeExtension>(ScenerySpeedTreeExtension.ExtensionName, CreateSpeedTreeExtension);
            ExtensionsFactory.RegisterExtension<Scene, SceneryParticleSystemsExtension>(SceneryParticleSystemsExtension.ExtensionName, CreateParticleSystemsExtension);
            ExtensionsFactory.RegisterExtension<Node, SceneryParticleSystemExtension>(SceneryParticleSystemExtension.ExtensionName, CreateParticleSystemExtension);
            ExtensionsFactory.RegisterExtension<Scene, SceneryCollisionExtension>(SceneryCollisionExtension.ExtensionName, CreateCollisionExtension);
            ExtensionsFactory.RegisterExtension<Node, SceneryColliderExtension>(SceneryColliderExtension.ExtensionName, CreateColliderExtension);
        }

        public SceneryGltfReader(GraphicsDevice GraphicsDevice, SceneryModel LoadedModel)
        {
            this.GraphicsDevice = GraphicsDevice;
            this.LoadedModel = LoadedModel;
            DicTextureByImage = new Dictionary<int, Texture2D>();
            DicMaterialByIndex = new Dictionary<int, SceneryMaterial>();
            DicMeshByIndex = new Dictionary<int, SceneryMesh>();
            DicKeptPrimitiveByMesh = new Dictionary<int, List<int>>();
            ListTextureByIndex = new List<SceneryMaterialTexture>();
            Texture2D WhitePixel = new Texture2D(GraphicsDevice, 1, 1, false, SurfaceFormat.Color);
            WhitePixel.SetData(new Color[] { Color.White });
            LoadedModel.ListTexture.Add(WhitePixel);
            WhiteTexture = new SceneryMaterialTexture(WhitePixel, SamplerState.LinearWrap);
            List<SceneryMaterialTexture> ListNoTexture = new List<SceneryMaterialTexture>();
            DefaultMaterial = new SceneryMaterial(SceneryBaseColorGraph.Create(Vector4.One, false), ListNoTexture, null, SceneryMaterial.BlendModes.Opaque, false, 0f, false, null);
        }

        private static JsonSerializable CreateGraphExtension(Material ParentMaterial)
        {
            return new SceneryMaterialGraphExtension(ParentMaterial);
        }

        private static JsonSerializable CreateLightMapExtension(Node ParentNode)
        {
            return new SceneryLightMapExtension(ParentNode);
        }

        private static JsonSerializable CreateLightingExtension(Scene ParentScene)
        {
            return new SceneryLightingExtension(ParentScene);
        }

        private static JsonSerializable CreateTerrainLayersExtension(GltfMesh ParentMesh)
        {
            return new SceneryTerrainLayersExtension(ParentMesh);
        }

        private static JsonSerializable CreateFogExtension(Scene ParentScene)
        {
            return new SceneryFogExtension(ParentScene);
        }

        private static JsonSerializable CreateReflectionsExtension(Scene ParentScene)
        {
            return new SceneryReflectionsExtension(ParentScene);
        }

        private static JsonSerializable CreatePostProcessExtension(Scene ParentScene)
        {
            return new SceneryPostProcessExtension(ParentScene);
        }

        private static JsonSerializable CreateTranslucentPassExtension(Node ParentNode)
        {
            return new SceneryTranslucentPassExtension(ParentNode);
        }

        private static JsonSerializable CreateCullDistanceExtension(Node ParentNode)
        {
            return new SceneryCullDistanceExtension(ParentNode);
        }

        private static JsonSerializable CreateSpeedTreesExtension(Scene ParentScene)
        {
            return new ScenerySpeedTreesExtension(ParentScene);
        }

        private static JsonSerializable CreateSpeedTreeExtension(Node ParentNode)
        {
            return new ScenerySpeedTreeExtension(ParentNode);
        }

        private static JsonSerializable CreateParticleSystemsExtension(Scene ParentScene)
        {
            return new SceneryParticleSystemsExtension(ParentScene);
        }

        private static JsonSerializable CreateParticleSystemExtension(Node ParentNode)
        {
            return new SceneryParticleSystemExtension(ParentNode);
        }

        private static JsonSerializable CreateCollisionExtension(Scene ParentScene)
        {
            return new SceneryCollisionExtension(ParentScene);
        }

        private static JsonSerializable CreateColliderExtension(Node ParentNode)
        {
            return new SceneryColliderExtension(ParentNode);
        }

        public void ReadScenery(string FilePath)
        {
            ModelRoot Root = ModelRoot.Load(FilePath);
            ReadEnvironment(Root.DefaultScene);
            foreach (GltfTexture SourceTexture in Root.LogicalTextures)
            {
                ListTextureByIndex.Add(CreateMaterialTexture(SourceTexture));
            }

            SceneryMaterialGraphReader GraphReader = new SceneryMaterialGraphReader(GraphicsDevice, LoadedModel, ListTextureByIndex, WhiteTexture);
            foreach (Material SourceMaterial in Root.LogicalMaterials)
            {
                SceneryMaterial NewMaterial = CreateMaterial(SourceMaterial, GraphReader);
                DicMaterialByIndex.Add(SourceMaterial.LogicalIndex, NewMaterial);
                LoadedModel.ListMaterial.Add(NewMaterial);
            }

            foreach (GltfMesh SourceMesh in Root.LogicalMeshes)
            {
                SceneryMesh NewMesh = CreateMesh(SourceMesh);
                DicMeshByIndex.Add(SourceMesh.LogicalIndex, NewMesh);
                LoadedModel.ListMesh.Add(NewMesh);
            }

            SceneryLightMapReader LightMapReader = new SceneryLightMapReader(GraphicsDevice, LoadedModel, ListTextureByIndex);
            ScenerySpeedTreeReader SpeedTreeReader = new ScenerySpeedTreeReader(GraphicsDevice, LoadedModel, DicMaterialByIndex, LightMapReader);
            ScenerySpeedTreesExtension SpeedTreesExtension = Root.DefaultScene.GetExtension<ScenerySpeedTreesExtension>();
            if (SpeedTreesExtension != null)
            {
                SpeedTreeReader.AddModels(Root, SpeedTreesExtension.Content);
            }

            List<SceneryParticleSystemTemplate> ListParticleSystemTemplate = new List<SceneryParticleSystemTemplate>();
            SceneryParticleSystemsExtension ParticleSystemsExtension = Root.DefaultScene.GetExtension<SceneryParticleSystemsExtension>();
            if (ParticleSystemsExtension != null)
            {
                ListParticleSystemTemplate = SceneryParticleReader.CreateSystems(ParticleSystemsExtension.Content, DicMaterialByIndex, DicMeshByIndex,
                    Path.GetDirectoryName(Path.GetFullPath(FilePath)));

                LoadedModel.ListParticleSystemTemplate.AddRange(ListParticleSystemTemplate);
            }

            SceneryCollisionReader CollisionReader = null;
            SceneryCollisionExtension CollisionExtension = Root.DefaultScene.GetExtension<SceneryCollisionExtension>();
            if (CollisionExtension != null)
            {
                CollisionReader = new SceneryCollisionReader(Root, CollisionExtension.Content, Path.GetDirectoryName(Path.GetFullPath(FilePath)));
            }

            foreach (Node SceneNode in Root.DefaultScene.VisualChildren)
            {
                AddInstances(Root, SceneNode, LightMapReader, SpeedTreeReader, CollisionReader, ListParticleSystemTemplate);
            }
        }

        /// <summary>
        /// Reads the scene's lights, fog, planar reflections and post-process; the reflections come before the materials that read them.
        /// </summary>
        private void ReadEnvironment(Scene SourceScene)
        {
            SceneryLightingExtension LightingExtension = SourceScene.GetExtension<SceneryLightingExtension>();
            if (LightingExtension != null)
            {
                LoadedModel.Lighting = SceneryLightingReader.CreateLighting(LightingExtension.Content);
            }

            SceneryFogExtension FogExtension = SourceScene.GetExtension<SceneryFogExtension>();
            if (FogExtension != null)
            {
                LoadedModel.ListFogLayer.AddRange(SceneryFogReader.CreateFogLayers(FogExtension.Content));
            }

            SceneryReflectionsExtension ReflectionsExtension = SourceScene.GetExtension<SceneryReflectionsExtension>();
            if (ReflectionsExtension != null)
            {
                LoadedModel.ListReflection.AddRange(SceneryReflectionReader.CreateReflections(GraphicsDevice, ReflectionsExtension.Content));
            }

            SceneryPostProcessExtension PostProcessExtension = SourceScene.GetExtension<SceneryPostProcessExtension>();
            if (PostProcessExtension != null)
            {
                LoadedModel.PostProcess = SceneryPostProcessReader.CreateSettings(PostProcessExtension.Content);
            }
        }

        private void AddInstances(ModelRoot Root, Node SceneNode, SceneryLightMapReader LightMapReader, ScenerySpeedTreeReader SpeedTreeReader, SceneryCollisionReader CollisionReader,
            List<SceneryParticleSystemTemplate> ListParticleSystemTemplate)
        {
            SceneryColliderExtension ColliderExtension = SceneNode.GetExtension<SceneryColliderExtension>();
            if (ColliderExtension != null)
            {
                LoadedModel.ListCollider.Add(CollisionReader.CreateCollider(SceneNode, ColliderExtension.Content));
            }

            ScenerySpeedTreeExtension SpeedTreeExtension = SceneNode.GetExtension<ScenerySpeedTreeExtension>();
            if (SpeedTreeExtension != null)
            {
                SpeedTreeReader.AddTree(Root, SceneNode, SpeedTreeExtension.Content);
            }

            SceneryParticleSystemExtension ParticleSystemExtension = SceneNode.GetExtension<SceneryParticleSystemExtension>();
            if (ParticleSystemExtension != null)
            {
                SceneryParticleSystemTemplate PlacedTemplate = ListParticleSystemTemplate[ParticleSystemExtension.Content["system"].GetValue<int>()];
                LoadedModel.ListParticleSystem.Add(new SceneryParticleSystem(PlacedTemplate, ToXna(UnrealToGltf * SceneNode.WorldMatrix * UnrealToGltf), SceneryParticleSystem.PlacedPrerollTime));
            }

            if (SceneNode.Mesh != null)
            {
                SceneryLightMap NodeLightMap = null;
                SceneryLightMapExtension LightMapExtension = SceneNode.GetExtension<SceneryLightMapExtension>();
                if (LightMapExtension != null)
                {
                    NodeLightMap = LightMapReader.CreateLightMap(Root, LightMapExtension.Content, DicKeptPrimitiveByMesh[SceneNode.Mesh.LogicalIndex]);
                }

                int TranslucentPass = SceneryInstance.SortedPass;
                SceneryTranslucentPassExtension PassExtension = SceneNode.GetExtension<SceneryTranslucentPassExtension>();
                if (PassExtension != null)
                {
                    TranslucentPass = PassExtension.Content["pass"].GetValue<int>();
                }

                LoadedModel.ListInstance.Add(new SceneryInstance(SceneNode.Name, DicMeshByIndex[SceneNode.Mesh.LogicalIndex], ToXna(SceneNode.WorldMatrix), NodeLightMap, TranslucentPass,
                    SceneryCullDistanceExtension.GetMaxDrawDistance(SceneNode)));
            }

            foreach (Node ChildNode in SceneNode.VisualChildren)
            {
                AddInstances(Root, ChildNode, LightMapReader, SpeedTreeReader, CollisionReader, ListParticleSystemTemplate);
            }
        }

        private SceneryMaterial CreateMaterial(Material SourceMaterial, SceneryMaterialGraphReader GraphReader)
        {
            SceneryMaterialGraphExtension GraphExtension = SourceMaterial.GetExtension<SceneryMaterialGraphExtension>();
            if (GraphExtension != null)
            {
                return GraphReader.CreateMaterial(GraphExtension.Content, SourceMaterial.DoubleSided);
            }

            return CreateBaseColorMaterial(SourceMaterial);
        }

        private SceneryMaterial CreateBaseColorMaterial(Material SourceMaterial)
        {
            List<SceneryMaterialTexture> ListSlotTexture = new List<SceneryMaterialTexture>();
            Vector4 BaseColor = Vector4.One;
            foreach (MaterialChannel ActiveChannel in SourceMaterial.Channels)
            {
                if (ActiveChannel.Key != BaseColorChannel)
                {
                    continue;
                }

                BaseColor = new Vector4(ActiveChannel.Color.X, ActiveChannel.Color.Y, ActiveChannel.Color.Z, ActiveChannel.Color.W);
                if (ActiveChannel.Texture != null && ActiveChannel.Texture.PrimaryImage != null)
                {
                    ListSlotTexture.Add(ListTextureByIndex[ActiveChannel.Texture.LogicalIndex]);
                }
            }

            SceneryMaterialGraph BaseColorGraph = SceneryBaseColorGraph.Create(BaseColor, ListSlotTexture.Count > 0);
            return new SceneryMaterial(BaseColorGraph, ListSlotTexture, null, GetBlendMode(SourceMaterial.Alpha), false, SourceMaterial.AlphaCutoff, SourceMaterial.DoubleSided, null);
        }

        /// <summary>
        /// A glTF texture without an image is sampled as white.
        /// </summary>
        private SceneryMaterialTexture CreateMaterialTexture(GltfTexture SourceTexture)
        {
            if (SourceTexture.PrimaryImage == null)
            {
                return WhiteTexture;
            }

            return new SceneryMaterialTexture(GetTexture(SourceTexture), CreateSampler(SourceTexture.Sampler));
        }

        private Texture2D GetTexture(GltfTexture SourceTexture)
        {
            int ImageIndex = SourceTexture.PrimaryImage.LogicalIndex;
            Texture2D ImageTexture;
            if (DicTextureByImage.TryGetValue(ImageIndex, out ImageTexture))
            {
                return ImageTexture;
            }

            byte[] ArrayImageByte = SourceTexture.PrimaryImage.Content.Content.ToArray();
            using (MemoryStream ImageStream = new MemoryStream(ArrayImageByte))
            {
                ImageTexture = Texture2D.FromStream(GraphicsDevice, ImageStream, null);
            }

            DicTextureByImage.Add(ImageIndex, ImageTexture);
            LoadedModel.ListTexture.Add(ImageTexture);
            return ImageTexture;
        }

        /// <summary>
        /// A texture without a sampler repeats, as glTF defines it.
        /// </summary>
        private static SamplerState CreateSampler(TextureSampler SourceSampler)
        {
            if (SourceSampler == null)
            {
                return SamplerState.LinearWrap;
            }

            SamplerState NewSampler = new SamplerState();
            NewSampler.Filter = TextureFilter.Linear;
            NewSampler.AddressU = GetAddressMode(SourceSampler.WrapS);
            NewSampler.AddressV = GetAddressMode(SourceSampler.WrapT);
            return NewSampler;
        }

        private static TextureAddressMode GetAddressMode(TextureWrapMode WrapMode)
        {
            switch (WrapMode)
            {
                case TextureWrapMode.CLAMP_TO_EDGE:
                    return TextureAddressMode.Clamp;

                case TextureWrapMode.MIRRORED_REPEAT:
                    return TextureAddressMode.Mirror;

                default:
                    return TextureAddressMode.Wrap;
            }
        }

        private static SceneryMaterial.BlendModes GetBlendMode(AlphaMode SourceAlphaMode)
        {
            switch (SourceAlphaMode)
            {
                case AlphaMode.MASK:
                    return SceneryMaterial.BlendModes.Masked;

                case AlphaMode.BLEND:
                    return SceneryMaterial.BlendModes.Translucent;

                default:
                    return SceneryMaterial.BlendModes.Opaque;
            }
        }

        /// <summary>
        /// A mesh's primitives, each with its vertices' positions, normals, tangents and both texture coordinates, and its triangles; what a primitive
        /// leaves out is zero. The bounds cover every primitive's positions.
        /// </summary>
        private SceneryMesh CreateMesh(GltfMesh SourceMesh)
        {
            List<SceneryPrimitive> ListPrimitive = new List<SceneryPrimitive>();
            List<int> ListKeptPrimitive = new List<int>();
            List<Vector3> ListBoundedPosition = new List<Vector3>();
            List<float[]> ListLayerWeight = null;
            List<bool> ListLayerHidden = null;
            SceneryTerrainLayersExtension LayersExtension = SourceMesh.GetExtension<SceneryTerrainLayersExtension>();
            if (LayersExtension != null)
            {
                ListLayerHidden = GetHiddenLayers(LayersExtension.Content, SourceMesh.Primitives.Count);
                ListLayerWeight = GetLayerWeights(SourceMesh, ListLayerHidden);
            }

            bool HasDrawnLayer = false;
            foreach (MeshPrimitive SourcePrimitive in SourceMesh.Primitives)
            {
                if (ListLayerWeight != null && (ListLayerHidden[SourcePrimitive.LogicalIndex] || !HasWeight(ListLayerWeight[SourcePrimitive.LogicalIndex])))
                {
                    continue;
                }

                IList<System.Numerics.Vector3> ListPosition = SourcePrimitive.GetVertexAccessor(PositionAttribute).AsVector3Array();
                IList<System.Numerics.Vector3> ListNormal = null;
                Accessor NormalAccessor = SourcePrimitive.GetVertexAccessor(NormalAttribute);
                if (NormalAccessor != null)
                {
                    ListNormal = NormalAccessor.AsVector3Array();
                }

                IList<System.Numerics.Vector4> ListTangent = null;
                Accessor TangentAccessor = SourcePrimitive.GetVertexAccessor(TangentAttribute);
                if (TangentAccessor != null)
                {
                    ListTangent = TangentAccessor.AsVector4Array();
                }

                IList<System.Numerics.Vector2> ListTextureCoordinate = GetTextureCoordinates(SourcePrimitive, FirstTextureCoordinateAttribute);
                IList<System.Numerics.Vector2> ListSecondTextureCoordinate = GetTextureCoordinates(SourcePrimitive, SecondTextureCoordinateAttribute);
                SceneryVertex[] ArrayVertex = new SceneryVertex[ListPosition.Count];
                for (int V = 0; V < ArrayVertex.Length; V++)
                {
                    ArrayVertex[V].Position = new Vector3(ListPosition[V].X, ListPosition[V].Y, ListPosition[V].Z);
                    if (ListNormal != null)
                    {
                        ArrayVertex[V].Normal = new Vector3(ListNormal[V].X, ListNormal[V].Y, ListNormal[V].Z);
                    }

                    if (ListTangent != null)
                    {
                        ArrayVertex[V].Tangent = new Vector4(ListTangent[V].X, ListTangent[V].Y, ListTangent[V].Z, ListTangent[V].W);
                    }

                    if (ListTextureCoordinate != null)
                    {
                        ArrayVertex[V].TextureCoordinate = new Vector2(ListTextureCoordinate[V].X, ListTextureCoordinate[V].Y);
                    }

                    if (ListSecondTextureCoordinate != null)
                    {
                        ArrayVertex[V].SecondTextureCoordinate = new Vector2(ListSecondTextureCoordinate[V].X, ListSecondTextureCoordinate[V].Y);
                    }

                    ListBoundedPosition.Add(ArrayVertex[V].Position);
                }

                IList<uint> ListSourceIndex = SourcePrimitive.GetIndices();
                uint[] ArrayIndex = new uint[ListSourceIndex.Count];
                ListSourceIndex.CopyTo(ArrayIndex, 0);

                if (ArrayVertex.Length == 0 || ArrayIndex.Length < TriangleCornerCount)
                {
                    continue;
                }

                VertexBuffer PrimitiveVertices = new VertexBuffer(GraphicsDevice, SceneryVertex.Declaration, ArrayVertex.Length, BufferUsage.WriteOnly);
                PrimitiveVertices.SetData(ArrayVertex);
                IndexBuffer PrimitiveIndices = new IndexBuffer(GraphicsDevice, IndexElementSize.ThirtyTwoBits, ArrayIndex.Length, BufferUsage.WriteOnly);
                PrimitiveIndices.SetData(ArrayIndex);
                VertexBuffer LayerWeights = null;
                bool IsAddedLayer = false;
                if (ListLayerWeight != null)
                {
                    LayerWeights = CreateLayerWeights(ListLayerWeight[SourcePrimitive.LogicalIndex]);
                    IsAddedLayer = HasDrawnLayer;
                    HasDrawnLayer = true;
                }

                ListPrimitive.Add(new SceneryPrimitive(PrimitiveVertices, PrimitiveIndices, ArrayIndex.Length / TriangleCornerCount, GetMaterial(SourcePrimitive.Material), LayerWeights, IsAddedLayer));
                ListKeptPrimitive.Add(SourcePrimitive.LogicalIndex);
            }

            DicKeptPrimitiveByMesh.Add(SourceMesh.LogicalIndex, ListKeptPrimitive);

            BoundingSphere Bounds = new BoundingSphere(Vector3.Zero, 0f);
            Vector3 BoxCenter = Vector3.Zero;
            if (ListBoundedPosition.Count > 0)
            {
                Bounds = BoundingSphere.CreateFromPoints(ListBoundedPosition);
                BoundingBox Box = BoundingBox.CreateFromPoints(ListBoundedPosition);
                BoxCenter = (Box.Min + Box.Max) * 0.5f;
            }

            string MeshName = SourceMesh.Name;
            if (MeshName == null)
            {
                MeshName = string.Empty;
            }

            return new SceneryMesh(MeshName, ListPrimitive, Bounds, BoxCenter);
        }

        private static List<bool> GetHiddenLayers(JsonObject LayersContent, int LayerCount)
        {
            List<bool> ListLayerHidden = new List<bool>();
            for (int L = 0; L < LayerCount; L++)
            {
                ListLayerHidden.Add(false);
            }

            if (LayersContent.ContainsKey("hiddenLayers"))
            {
                foreach (JsonNode HiddenNode in LayersContent["hiddenLayers"].AsArray())
                {
                    ListLayerHidden[HiddenNode.GetValue<int>()] = true;
                }
            }

            return ListLayerHidden;
        }

        /// <summary>
        /// The weight of each layer at each vertex, from the layers' alphas; the layers share their vertices.
        /// </summary>
        private static List<float[]> GetLayerWeights(GltfMesh SourceMesh, List<bool> ListLayerHidden)
        {
            List<float[]> ListLayerAlpha = new List<float[]>();
            int VertexCount = SourceMesh.Primitives[0].GetVertexAccessor(PositionAttribute).Count;
            foreach (MeshPrimitive LayerPrimitive in SourceMesh.Primitives)
            {
                Accessor AlphaAccessor = LayerPrimitive.GetVertexAccessor(LayerAlphaAttribute);
                if (AlphaAccessor == null)
                {
                    ListLayerAlpha.Add(null);
                    continue;
                }

                IList<System.Numerics.Vector4> ListAlpha = AlphaAccessor.AsVector4Array();
                float[] ArrayAlpha = new float[VertexCount];
                for (int V = 0; V < VertexCount; V++)
                {
                    ArrayAlpha[V] = ListAlpha[V].X;
                }

                ListLayerAlpha.Add(ArrayAlpha);
            }

            return SceneryTerrainLayerWeights.GetWeights(ListLayerAlpha, ListLayerHidden, VertexCount);
        }

        private static bool HasWeight(float[] ArrayWeight)
        {
            foreach (float VertexWeight in ArrayWeight)
            {
                if (VertexWeight > 0f)
                {
                    return true;
                }
            }

            return false;
        }

        private VertexBuffer CreateLayerWeights(float[] ArrayWeight)
        {
            SceneryLayerWeightVertex[] ArrayWeightVertex = new SceneryLayerWeightVertex[ArrayWeight.Length];
            for (int V = 0; V < ArrayWeight.Length; V++)
            {
                ArrayWeightVertex[V].Weight = ArrayWeight[V];
            }

            VertexBuffer LayerWeights = new VertexBuffer(GraphicsDevice, SceneryLayerWeightVertex.Declaration, ArrayWeightVertex.Length, BufferUsage.WriteOnly);
            LayerWeights.SetData(ArrayWeightVertex);
            return LayerWeights;
        }

        private static IList<System.Numerics.Vector2> GetTextureCoordinates(MeshPrimitive SourcePrimitive, string AttributeName)
        {
            Accessor TextureCoordinateAccessor = SourcePrimitive.GetVertexAccessor(AttributeName);
            if (TextureCoordinateAccessor == null)
            {
                return null;
            }

            return TextureCoordinateAccessor.AsVector2Array();
        }

        private SceneryMaterial GetMaterial(Material SourceMaterial)
        {
            if (SourceMaterial == null)
            {
                return DefaultMaterial;
            }

            return DicMaterialByIndex[SourceMaterial.LogicalIndex];
        }

        public static Matrix ToXna(System.Numerics.Matrix4x4 Source)
        {
            return new Matrix(Source.M11, Source.M12, Source.M13, Source.M14, Source.M21, Source.M22, Source.M23, Source.M24,
                Source.M31, Source.M32, Source.M33, Source.M34, Source.M41, Source.M42, Source.M43, Source.M44);
        }
    }
}
