using System;
using System.IO;
using ProjectEternity.Core.Graphics;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Content;
using SharpGLTF.Runtime;
using SharpGLTF.Schema2;
using SharpGLTF.Transforms;
using SharpGLTF.Animations;

namespace ProjectEternity.Core.Rendering
{
    public partial class Animated3DModel : IPosedModel, IDisposable
    {
        public enum DrawStages { All, Solid, Blended, WithoutGlow, Glow }

        public readonly struct AnimationPoseSample
        {
            public readonly string Clip;
            public readonly double Seconds;
            public readonly float Weight;

            public AnimationPoseSample(string Clip, double Seconds, float Weight)
            {
                this.Clip = Clip;
                this.Seconds = Seconds;
                this.Weight = Weight;
            }
        }

        [StructLayout(LayoutKind.Explicit)]
        private struct TriangleDepthBits
        {
            [FieldOffset(0)]
            public float Value;
            [FieldOffset(0)]
            public int Bits;
        }

        private sealed class LoadedImageTexture
        {
            public readonly Texture2D Texture;
            public readonly bool HasTransparency;
            public readonly bool IsBlack;

            public LoadedImageTexture(Texture2D Texture, bool HasTransparency, bool IsBlack)
            {
                this.Texture = Texture;
                this.HasTransparency = HasTransparency;
                this.IsBlack = IsBlack;
            }
        }

        private sealed class TranslucentClusterDepth
        {
            public Vector3 CentroidSum;
            public int PartCount;
        }

        private readonly ContentManager Content;
        private IEffectGltfMetadata Metadata;
        // Render modes 2 and 3 (bit 1) use the source-alpha + one pass: flames and glows.
        internal const int RenderModeAdditive = 2;
        internal const int RenderModeAdditiveWithAlpha = 3;
        private const float ShadowDepthBias = -0.00001f;
        private const float ShadowSlopeScaleDepthBias = -1f;
        // The part of the height of a model that UpperReach measures: the head and the shoulders.
        private const float UpperPart = 0.4f;

        internal List<MeshPart> ListPart;
        private Vector3 Center;
        private float Radius = 1;
        // Height of the highest vertex, before any animation.
        public float Top { get; private set; }
        // How far the upper part goes to the sides from the middle of the model, before any animation.
        public float UpperReach { get; private set; }
        private ModelPreviewCamera _Camera;
        // The file of an effect whose preview camera nobody asked for yet; null once it is framed.
        private string UnframedEffectPath;
        internal readonly List<ModelTexture> ListTexture;

        internal readonly List<string> ListAnimationName;
        private SceneInstance AnimatedScene;
        internal IReadOnlyDictionary<int, ModelNodePose> DicNodePose;

        /// <summary>
        /// The turns put on nodes in their own space after the animation sets them (SetNodeTurns), or null.
        /// </summary>
        private IReadOnlyDictionary<int, System.Numerics.Matrix4x4> DicNodeTurn;
        private bool HasKeyedBillboards;
        private IReadOnlyDictionary<int, ModelMaterialSample> DicMaterialSample;
        private IReadOnlyDictionary<int, Texture2D> DicMaterialTextureOverride;
        internal readonly List<AnimatedPart> ListAnimatedPart;
        private readonly Dictionary<IDrawableTemplate, IGeometryTransform> DrawableTransforms;
        private readonly Dictionary<int, GltfMeshGeometry> DicGeometryByMesh;
        private readonly Dictionary<GltfPrimitiveGeometry, MorphTargetData> DicMorphTargetByGeometry;
        private readonly Dictionary<string, Node> BillboardNodes;
        private readonly Dictionary<string, BillboardTrack[]> BillboardTracks;
        private double AppliedAnimationTime = double.NaN;
        private int AppliedAnimationIndex = -1;
        private bool AppliedBillboards;
        internal float[] AnimationDurations;
        private double AnimationTime;
        private List<AnimationPoseSample> ListAnimationPoseSample;
        private AffineTransform[] ArrayPreviousLocalPose;
        // Played in order over the model's own animation; null when there is none.
        private List<ModelAnimationLayer> ListAnimationLayer;
        private readonly List<GltfUvAnimation> ListGltfUvAnimation;
        private bool[] IsUVOnlyAnimation;
        private double UVAnimationTime;
        internal bool IsEffectAsset;
        internal Texture2D[] ImageTextures;
        private readonly Dictionary<string, string> BillboardModes;
        public VisualEffectAnimation Definition { get; internal set; }
        internal readonly List<MaterialColorTrack> ListMaterialColorTrack;
        private readonly List<ModelPointLight> ListLight;
        internal readonly Dictionary<int, RawOpacityTrack> RawOpacityTracks;
        private Effect MaterialEffect;
        // Standard opaque materials need original RGB even under zero alpha. Keep a model's shared images in one convention.
        internal bool PremultipliedTextures;
        internal int DefaultAnimationIndex;
        public bool IsPaused { get; set; }
        public bool IsLooping { get; set; } = true;

        /// <summary>
        /// Swaps the left and the right of the parts that face the camera.
        /// </summary>
        public bool AreBillboardsMirrored;

        internal Texture2D WhiteTexture;
        private readonly List<AnimatedPart> ListTranslucentPart;
        private readonly List<TranslucentClusterDepth> ListTranslucentClusterDepth;
        private readonly List<AnimatedPart> ListAdditivePart;
        // Colors are premultiplied, so source * One equals straight-alpha source * SourceAlpha.
        // Created per model: a custom blend state binds to the first device that uses it.
        private BlendState AdditivePremultiplied;
        // Shadow decals (black texels with alpha) overlap themselves; each pixel is darkened once per part.
        internal readonly HashSet<int> ShadowTextureIndices;
        private readonly Dictionary<int, DepthStencilState> ShadowDepthStencilStates;
        // Shadow decals lie on the ground the model stands on; a depth bias keeps them in front of that coplanar surface.
        private readonly Dictionary<CullMode, RasterizerState> ShadowRasterizerStates;
        private SceneLighting CurrentLighting;
        private Matrix PointLightWorld;
        private Matrix PointLightNormalTransform;

        public SceneLighting Lighting
        {
            get
            {
                return CurrentLighting;
            }

            set
            {
                CurrentLighting = value;
                if (CurrentLighting == null)
                {
                    CurrentLighting = SceneLighting.Unlit;
                }

                if (UsesGpuMesh)
                {
                    return;
                }

                UpdateCpuLighting();
            }
        }
        public int SelectedAnimationIndex { get; private set; } = -1;
        public IReadOnlyList<string> AnimationNames => ListAnimationName;
        public double AnimationSeconds => AnimationTime;
        public double TextureSeconds => UVAnimationTime;
        public bool IsEffectModel => IsEffectAsset;
        /// <summary>
        /// The camera framing the whole model. An effect is framed through its whole animation, which takes long to go through: only the first request pays for it.
        /// </summary>
        public ModelPreviewCamera Camera
        {
            get
            {
                if (UnframedEffectPath != null && !Disposed)
                {
                    using Animated3DModel FramedModel = new Animated3DModel(WhiteTexture.GraphicsDevice, Content, ModelRoot.Load(UnframedEffectPath), false, Metadata);
                    UnframedEffectPath = null;
                    _Camera = FramedModel.Camera;
                }

                return _Camera;
            }
        }
        private bool Disposed;

        public string ActiveAnimationName
        {
            get
            {
                if (SelectedAnimationIndex < 0 || SelectedAnimationIndex >= ListAnimationName.Count)
                {
                    return null;
                }

                return ListAnimationName[SelectedAnimationIndex];
            }
        }

        internal sealed class AnimatedPart
        {
            public MeshPart Part;
            public GpuGeometry Gpu;
            public readonly SamplerState TextureSampler;
            public DynamicVertexBuffer Buffer;
            public IDrawableTemplate Drawable;
            public Node BillboardRoot;
            public GltfPrimitiveGeometry Geometry;
            public int[] Indices;
            public VertexPositionColorTexture[] Vertices;
            public int MaterialIndex = -1;
            public Vector2[] SourceUV;
            public Vector2 UVOffset;
            public Vector2 UVScale = Vector2.One;
            public float UVRotation;
            public VisualEffectAnimation.MaterialAlphaModes MaterialAlphaMode;
            public float AlphaCutoff = 0.5f;
            public bool DoubleSided;
            public bool IsTranslucent;
            public bool IsAdditive;
            public int RenderMode = -1;
            public bool IsShadowDecal;
            // Unlit straight-alpha vertex colour, before material colour and opacity.
            public System.Numerics.Vector4[] SourceColors;
            public System.Numerics.Vector4 MaterialColor;
            public float MaterialOpacity;
            public RawOpacityTrack RawOpacity;
            public bool HasNormals;
            public float SelfIllumination;
            public int DrawOrder;
            public Vector3 Centroid;
            public BoundingBox Bounds;
            public int Cluster;
            public float ViewDepth;
            // Back-to-front triangle order for translucent parts, rebuilt each frame from the view.
            public long[] ArrayTriangleSortKey;
            public int[] SortedIndices;
            // Uniform texture lists use the UV timer; effect lists can carry baked scene-frame selections.
            public Texture2D[] TextureFrames;
            public float TextureFramesPerSecond;
            public int[] EffectDataTextureFrameIndices;
            public float EffectDataTextureFramesPerSecond;

            public AnimatedPart()
            {
                TextureSampler = SamplerState.LinearWrap;
            }

            public AnimatedPart(GltfMaterialData Material)
            {
                TextureSampler = Material.CreateTextureSampler();
            }
        }

        private sealed class BillboardTrack
        {
            public ICurveSampler<System.Numerics.Vector3> Scale;
            public ICurveSampler<System.Numerics.Quaternion> Rotation;
            public ICurveSampler<System.Numerics.Vector3> Translation;
            public System.Numerics.Vector3 BaseScale;
            public System.Numerics.Quaternion BaseRotation;
            public System.Numerics.Vector3 BaseTranslation;
        }

        internal sealed class MaterialColorTrack
        {
            public int AnimationIndex;
            public int MaterialIndex;
            public bool ChangesOpacity;
            public ICurveSampler<System.Numerics.Vector4> Sampler;
        }

        internal sealed class RawOpacityTrack
        {
            public int AnimationIndex;
            public float[] Times;
            public float[] Values;
            public bool Linear;

            public float Sample(float Time)
            {
                int Index = Array.BinarySearch(Times, Time);
                if (Index >= 0)
                {
                    return Values[Index];
                }

                Index = ~Index;
                if (Index == 0)
                {
                    return Values[0];
                }

                if (Index == Times.Length || !Linear)
                {
                    return Values[Index - 1];
                }

                double Fraction = ((double)Time - Times[Index - 1]) / ((double)Times[Index] - Times[Index - 1]);
                return (float)(Values[Index - 1] * (1 - Fraction) + Values[Index] * Fraction);
            }
        }

        public IReadOnlyList<ModelTexture> Textures => ListTexture.AsReadOnly();
        public bool ReverseCullWinding { get; set; }

        public Animated3DModel(GraphicsDevice GraphicsDevice, ContentManager Content)
        {
            this.Content = Content;
            Metadata = NeutralEffectMetadata.Instance;
            ListPart = new List<MeshPart>();
            ListTexture = new List<ModelTexture>();
            ListAnimationName = new List<string>();
            ListAnimatedPart = new List<AnimatedPart>();
            DrawableTransforms = new Dictionary<IDrawableTemplate, IGeometryTransform>();
            DicGeometryByMesh = new Dictionary<int, GltfMeshGeometry>();
            DicMorphTargetByGeometry = new Dictionary<GltfPrimitiveGeometry, MorphTargetData>();
            BillboardNodes = new Dictionary<string, Node>();
            BillboardTracks = new Dictionary<string, BillboardTrack[]>();
            AnimationDurations = Array.Empty<float>();
            ListGltfUvAnimation = new List<GltfUvAnimation>();
            IsUVOnlyAnimation = Array.Empty<bool>();
            ImageTextures = Array.Empty<Texture2D>();
            BillboardModes = new Dictionary<string, string>(StringComparer.Ordinal);
            ListMaterialColorTrack = new List<MaterialColorTrack>();
            ListLight = new List<ModelPointLight>();
            RawOpacityTracks = new Dictionary<int, RawOpacityTrack>();
            ListTranslucentPart = new List<AnimatedPart>();
            ListTranslucentClusterDepth = new List<TranslucentClusterDepth>();
            ListAdditivePart = new List<AnimatedPart>();
            ShadowTextureIndices = new HashSet<int>();
            ShadowDepthStencilStates = new Dictionary<int, DepthStencilState>();
            ShadowRasterizerStates = new Dictionary<CullMode, RasterizerState>();
            CurrentLighting = SceneLighting.Default;
            PointLightWorld = Matrix.Identity;
            PointLightNormalTransform = Matrix.Identity;
            LightDirections = new Vector4[8];
            LightColors = new Vector3[8];
            ArrayPointLightPositionRadius = new Vector4[MaxGpuPointLights];
            ArrayPointLightColor = new Vector3[MaxGpuPointLights];
            ArrayPointLightFullDistance = new float[MaxGpuPointLights];
        }

        public Animated3DModel(GraphicsDevice GraphicsDevice, ContentManager Content, string ModelPath, IEffectGltfMetadata Metadata = null, SceneLighting Lighting = null)
            : this(GraphicsDevice, Content, ModelPath, true, Metadata, Lighting)
        {
        }

        public Animated3DModel(GraphicsDevice GraphicsDevice, ContentManager Content, string ModelPath, bool UseGpu, IEffectGltfMetadata Metadata = null, SceneLighting Lighting = null)
            : this(GraphicsDevice, Content)
        {
            EnableGpu = UseGpu;
            if (Metadata == null)
            {
                this.Metadata = NeutralEffectMetadata.Instance;
            }
            else
            {
                this.Metadata = Metadata;
            }

            if (Lighting == null)
            {
                CurrentLighting = SceneLighting.Unlit;
            }
            else
            {
                CurrentLighting = Lighting;
            }

            GltfSceneData LoadedModel = new GltfSceneData(ModelPath, new GltfModelImportOptions());
            Init(GraphicsDevice, LoadedModel, null, ModelPath);
        }

        /// <summary>
        /// Makes a model from a file read in the background, waiting for it if needed.
        /// </summary>
        public Animated3DModel(GraphicsDevice GraphicsDevice, ContentManager Content, ModelFile File)
            : this(GraphicsDevice, Content, File, SceneLighting.Unlit)
        {
        }

        public Animated3DModel(GraphicsDevice GraphicsDevice, ContentManager Content, ModelFile File, SceneLighting Lighting)
            : this(GraphicsDevice, Content)
        {
            EnableGpu = true;
            CurrentLighting = Lighting;
            if (File.WaitUntilRead())
            {
                Init(GraphicsDevice, File.Scene, File, File.FilePath);
            }
            else
            {
                Init(GraphicsDevice, new GltfSceneData(File.FilePath, new GltfModelImportOptions()), null, File.FilePath);
            }
        }

        public Animated3DModel(GraphicsDevice GraphicsDevice, ContentManager Content, ModelRoot GLTFModel, IEffectGltfMetadata Metadata = null, SceneLighting Lighting = null)
            : this(GraphicsDevice, Content, GLTFModel, true, Metadata, Lighting)
        {
        }

        public Animated3DModel(GraphicsDevice GraphicsDevice, ContentManager Content, ModelRoot GLTFModel, bool UseGpu, IEffectGltfMetadata Metadata = null, SceneLighting Lighting = null)
            : this(GraphicsDevice, Content)
        {
            EnableGpu = UseGpu;
            this.Metadata = Metadata;
            if (this.Metadata == null)
            {
                this.Metadata = NeutralEffectMetadata.Instance;
            }
            CurrentLighting = Lighting;
            if (CurrentLighting == null)
            {
                CurrentLighting = SceneLighting.Unlit;
            }
            Init(GraphicsDevice, new GltfSceneData(GLTFModel), null, null);
        }

        internal static Texture2D LoadImage(GraphicsDevice Device, byte[] ArrayImage, string Name, bool PremultiplyAlpha, out bool HasTransparency, out bool IsBlack)
        {
            GltfImage.ColorProcessings ColorProcessing = GltfImage.ColorProcessings.Straight;
            if (PremultiplyAlpha)
            {
                ColorProcessing = GltfImage.ColorProcessings.Premultiplied;
            }
            GltfImage Image = new GltfImage(Device, ArrayImage, Name, ColorProcessing, 0f);
            HasTransparency = Image.HasTransparency;
            IsBlack = Image.IsBlack;
            return Image.Texture;
        }

        internal virtual IGeometryTransform GetPartTransform(AnimatedPart Part)
        {
            DrawableTransforms.TryGetValue(Part.Drawable, out IGeometryTransform Transform);
            return Transform;
        }

        private string GetTextureDisplayName(ModelRoot Model, SharpGLTF.Schema2.Texture Texture)
        {
            bool IsEffect = Metadata.Effect(Model) != null;
            if (!string.IsNullOrWhiteSpace(Texture.Name) && (!IsEffect || !string.Equals(Texture.Name, "texture", StringComparison.OrdinalIgnoreCase)))
            {
                return Texture.Name;
            }

            string ImageName = null;
            if (Texture.PrimaryImage != null)
            {
                ImageName = Texture.PrimaryImage.Name;
            }
            if (!string.IsNullOrWhiteSpace(ImageName) && (!IsEffect || !string.Equals(ImageName, "image", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(ImageName, "texture", StringComparison.OrdinalIgnoreCase)))
            {
                return ImageName;
            }


            // Exported creature and cepter GLBs leave the texture and image unnamed. The source
            // file name, such as CR080_Phlogiston.png, is stored on the material that uses it.
            foreach (Material Material in Model.LogicalMaterials)
            {
                if (string.IsNullOrWhiteSpace(Material.Name))
                {
                    continue;
                }
                System.Nullable<MaterialChannel> BaseColorChannel = Material.FindChannel("BaseColor");
                if (BaseColorChannel.HasValue && BaseColorChannel.Value.Texture == Texture)
                {
                    return Material.Name;
                }

                System.Text.Json.Nodes.JsonObject Playlist = Metadata.Playlist(Material);
                if (Playlist != null && Playlist["textures"] is System.Text.Json.Nodes.JsonArray Frames)
                {
                    for (int F = 0; F < Frames.Count; F++)
                    {
                        if (Frames[F] is System.Text.Json.Nodes.JsonValue Value && Value.TryGetValue<int>(out int Index) && Index == Texture.LogicalIndex)
                        {
                            return $"{Material.Name}#{F}";
                        }
                    }
                }
            }

            return $"Texture {Texture.LogicalIndex}";
        }

        /// <summary>
        /// Builds the model. File gives what was already prepared, or null; ModelPath is null for a model that doesn't come from a file.
        /// </summary>
        private void Init(GraphicsDevice GraphicsDevice, GltfSceneData ModelData, ModelFile File, string ModelPath)
        {
            ModelRoot GLTFModel = ModelData.Root;
            List<MeshPart> ListPartTemp = new List<MeshPart>();
            Vector3 MinimumPosition = new Vector3(float.MaxValue);
            Vector3 MaximumPosition = new Vector3(float.MinValue);

            try
            {
                WhiteTexture = new Texture2D(GraphicsDevice, 1, 1);
                WhiteTexture.SetData(new[] { Color.White });
                if (File != null)
                {
                    Definition = File.Definition;
                }
                else
                {
                    Definition = VisualEffectAnimation.FromModel(ModelData, Metadata);
                }

                IsEffectAsset = Definition.IsEffect;

                // Particle playlists store one image slot per frame per card. Living Scroll repeats
                // ten pictures across 2257 slots; decoding every copy freezes the attack's first frame.
                PremultipliedTextures = !Definition.UsesStraightImages();
                ImageTextures = new Texture2D[Definition.Images.Count];
                Dictionary<int, LoadedImageTexture> DicSharedImages = new Dictionary<int, LoadedImageTexture>();
                foreach (SharpGLTF.Schema2.Texture ActiveTexture in GLTFModel.LogicalTextures)
                {
                    string Name = GetTextureDisplayName(GLTFModel, ActiveTexture);

                    if (ActiveTexture.PrimaryImage == null)
                    {
                        throw new NotSupportedException($"Texture {ActiveTexture.LogicalIndex} has no supported primary image.");
                    }


                    int ImageIndex = Definition.TextureToImage[ActiveTexture.LogicalIndex];
                    if (!DicSharedImages.TryGetValue(ImageIndex, out LoadedImageTexture Shared))
                    {
                        Texture2D LoadedTexture;
                        bool HasTransparency;
                        bool IsBlack;
                        if (File != null)
                        {
                            GltfImage PreparedTexture = new GltfImage(GraphicsDevice, File.ArrayImage[ImageIndex], Definition.Images[ImageIndex].Name);
                            LoadedTexture = PreparedTexture.Texture;
                            HasTransparency = PreparedTexture.HasTransparency;
                            IsBlack = PreparedTexture.IsBlack;
                        }
                        else
                        {
                            byte[] ArrayBytes = ActiveTexture.PrimaryImage.Content.Content.ToArray();
                            LoadedTexture = LoadImage(GraphicsDevice, ArrayBytes, Definition.Images[ImageIndex].Name, PremultipliedTextures, out HasTransparency, out IsBlack);
                        }

                        Shared = new LoadedImageTexture(LoadedTexture, HasTransparency, IsBlack);
                        DicSharedImages.Add(ImageIndex, Shared);
                        ImageTextures[ImageIndex] = LoadedTexture;
                    }

                    ListTexture.Add(new ModelTexture(ActiveTexture.LogicalIndex, Name, Shared.Texture, Shared.HasTransparency));

                    if (Shared.HasTransparency && Shared.IsBlack)
                    {
                        ShadowTextureIndices.Add(ActiveTexture.LogicalIndex);
                    }
                }


                ListAnimationName.AddRange(ModelData.ListAnimationName);
                if (File != null)
                {
                    AnimatedScene = File.Template.CreateInstance();
                    foreach (KeyValuePair<int, GltfMeshGeometry> FileGeometry in File.DicGeometryByMesh)
                    {
                        DicGeometryByMesh.Add(FileGeometry.Key, FileGeometry.Value);
                    }
                    foreach (KeyValuePair<GltfPrimitiveGeometry, MorphTargetData> FileTargets in File.DicMorphTargetByGeometry)
                    {
                        DicMorphTargetByGeometry.Add(FileTargets.Key, FileTargets.Value);
                    }
                }
                else
                {
                    AnimatedScene = ModelData.CreateScene(EnableGpu);
                }

                BillboardNodes.Clear();
                BillboardModes.Clear();
                foreach (VisualEffectAnimation.EffectBillboard Billboard in Definition.Billboards)
                {
                    Node BillboardNode = null;
                    foreach (Node ModelNode in GLTFModel.LogicalNodes)
                    {
                        if (ModelNode.Name == Billboard.Node)
                        {
                            BillboardNode = ModelNode;
                            break;
                        }
                    }
                    BillboardNodes.Add(Billboard.Node, BillboardNode);
                    BillboardModes.Add(Billboard.Node, Billboard.Mode);
                }

                LoadBillboardTracks(GLTFModel);
                LoadLights(ModelData);
                AnimationDurations = ModelData.ArrayAnimationDuration;
                ApplyEffectTracks(GraphicsDevice);
                DefaultAnimationIndex = Definition.DefaultAnimationIndex;
                RefreshDrawableTransforms();
                foreach (DrawableInstance Drawable in AnimatedScene)
                {
                    if (Drawable.InstanceCount != 1)
                    {
                        throw new NotSupportedException("GPU-instanced meshes are not supported by the animation preview.");
                    }

                    BuildMesh(GraphicsDevice, ModelData, GLTFModel.LogicalMeshes[Drawable.Template.LogicalMeshIndex], Drawable, ListPartTemp, ref MinimumPosition, ref MaximumPosition);
                }


                bool EmptyEffect = Definition.Empty;
                bool RenderlessEffect = Definition.Renderless;
                if (EmptyEffect && GLTFModel.LogicalMeshes.Count != 0)
                {
                    throw new InvalidDataException("An empty effect scene must not contain meshes.");
                }

                if (RenderlessEffect && GLTFModel.LogicalMeshes.Count != 0)
                {
                    throw new InvalidDataException("A renderless effect scene must not contain meshes.");
                }

                if (ListPartTemp.Count == 0 && !EmptyEffect && !RenderlessEffect)
                {
                    throw new InvalidDataException("The scene contains no triangle geometry.");
                }

                if (EmptyEffect || RenderlessEffect)
                {
                    MinimumPosition = -Vector3.One;
                    MaximumPosition = Vector3.One;
                }


                if (HasEffectAnimationBounds(GLTFModel, out int EffectFrames, out float EffectRate))
                {
                    if (ModelPath == null)
                    {
                        IncludeEffectAnimationBounds(GLTFModel, EffectFrames, EffectRate, ref MinimumPosition, ref MaximumPosition);
                    }
                    else
                    {
                        UnframedEffectPath = ModelPath;
                    }
                }

                foreach (MeshPart ActivePart in ListPart)
                {
                    ActivePart.Dispose();
                }


                ListPart = ListPartTemp;
                FinishLoading(GraphicsDevice, MinimumPosition, MaximumPosition);
            }
            catch
            {
                ListPart = ListPartTemp;
                Dispose();
                throw;
            }
        }

        internal void FinishLoading(GraphicsDevice Device, Vector3 Minimum, Vector3 Maximum)
        {
            Center = Minimum * 0.5f + Maximum * 0.5f;
            Top = Maximum.Y;
            UpperReach = GetUpperReach(Maximum.Y - (Maximum.Y - Minimum.Y) * UpperPart);
            float Radius = Vector3.Distance(Center, Maximum);

            if (!FloatingPoint.IsFinite(Radius))
            {
                throw new InvalidDataException("The model bounds exceed the preview's supported range.");
            }

            this.Radius = Math.Max(Radius, 0.001f);
            _Camera = new ModelPreviewCamera(Center, this.Radius);
            BuildGpuGeometry(Device);
            if (!UsesGpuMesh)
            {
                BuildCpuBuffers(Device);
            }
            if (ListAnimationName.Count > 0)
            {
                PlayAnimation(DefaultAnimationIndex);
            }
        }

        private float GetUpperReach(float LowestHeight)
        {
            float Reach = 0f;
            foreach (AnimatedPart ActivePart in ListAnimatedPart)
            {
                foreach (VertexPositionColorTexture ActiveVertex in ActivePart.Vertices)
                {
                    if (ActiveVertex.Position.Y >= LowestHeight)
                    {
                        Reach = Math.Max(Reach, Math.Abs(ActiveVertex.Position.X));
                    }
                }
            }

            return Reach;
        }

        // The model whose vertices are posed and lit here instead of on the GPU.
        private void BuildCpuBuffers(GraphicsDevice Device)
        {
            foreach (AnimatedPart Part in ListAnimatedPart)
            {
                ApplyLighting(Part, GetPartTransform(Part));
                if (Part.SourceUV != null)
                {
                    ApplyUVTransform(Part);
                }

                Part.Buffer = new DynamicVertexBuffer(Device, typeof(VertexPositionColorTexture), Part.Vertices.Length, BufferUsage.WriteOnly);
                Part.Buffer.SetData(Part.Vertices);
                Part.Part.Vertices = Part.Buffer;
            }
        }

        private bool HasEffectAnimationBounds(ModelRoot Model, out int Frames, out float Rate)
        {
            Frames = 0;
            Rate = 0;
            System.Text.Json.Nodes.JsonObject Scene = Metadata.Effect(Model);
            if (Scene == null || Scene["particleCount"] == null)
            {
                return false;
            }

            if (Scene["particleCount"] is not System.Text.Json.Nodes.JsonValue ParticleCount || !ParticleCount.TryGetValue<int>(out int Count) || Count < 0)
            {
                throw new InvalidDataException("effect particle metadata requires a non-negative particle count.");
            }

            bool HasVertexMotion = false;
            foreach (Mesh ModelMesh in Model.LogicalMeshes)
            {
                foreach (MeshPrimitive ActivePrimitive in ModelMesh.Primitives)
                {
                    if (ActivePrimitive.MorphTargetsCount > 0)
                    {
                        HasVertexMotion = true;
                        break;
                    }
                }
                if (HasVertexMotion)
                {
                    break;
                }
            }
            if (Count == 0 && !HasVertexMotion)
            {
                return false;
            }

            if (Scene["totalFrames"] is not System.Text.Json.Nodes.JsonValue FrameValue || !FrameValue.TryGetValue<int>(out Frames) || Frames < 1
                || Scene["framesPerSecond"] is not System.Text.Json.Nodes.JsonValue RateValue || !RateValue.TryGetValue<float>(out Rate) || !FloatingPoint.IsFinite(Rate) || Rate <= 0)
            {
                throw new InvalidDataException("effect particle metadata requires a valid frame count and rate.");
            }

            return true;
        }

        private void IncludeEffectAnimationBounds(ModelRoot Model, int Frames, float Rate, ref Vector3 Minimum, ref Vector3 Maximum)
        {
            for (int F = 0; F < Frames; F++)
            {
                AnimatedScene.Armature.SetAnimationFrame(DefaultAnimationIndex, F / Rate, false);
                RefreshDrawableTransforms();
                foreach (AnimatedPart Part in ListAnimatedPart)
                {
                    IGeometryTransform Transform = GetPartTransform(Part);
                    if (Transform == null)
                    {
                        throw new InvalidDataException("An effect mesh has no animated transform.");
                    }

                    // A billboard origin is constant for every vertex in this part/frame.
                    // Evaluating its curve per vertex used to dominate effect initialization.
                    Vector3 Origin = Vector3.Zero;
                    if (Part.BillboardRoot != null)
                    {
                        AffineTransform Pose = Part.BillboardRoot.GetLocalTransform(Model.LogicalAnimations[DefaultAnimationIndex], F / Rate);
                        Origin = new Vector3(Pose.Translation.X, Pose.Translation.Y, Pose.Translation.Z);
                    }

                    foreach (int Index in Part.Indices)
                    {
                        System.Numerics.Vector3 Position = Part.Geometry.GetPosition(Index, Transform);
                        Vector3 Point = new Vector3(Position.X, Position.Y, Position.Z);
                        if (Part.BillboardRoot != null)
                        {
                            Vector3 Extent = new Vector3(Vector3.Distance(Point, Origin));
                            Minimum = Vector3.Min(Minimum, Origin - Extent);
                            Maximum = Vector3.Max(Maximum, Origin + Extent);
                        }
                        else
                        {
                            Minimum = Vector3.Min(Minimum, Point);
                            Maximum = Vector3.Max(Maximum, Point);
                        }
                    }
                }
            }

            AnimatedScene.Armature.SetAnimationFrame(DefaultAnimationIndex, 0, false);
            RefreshDrawableTransforms();
        }

        public void Update(GameTime GameTime)
        {
            if (Disposed || IsPaused)
            {
                return;
            }


            double Elapsed = GameTime.ElapsedGameTime.TotalSeconds;
            UVAnimationTime += Elapsed;
            if (!IsEffectAsset)
            {
                ApplyTextureFrames();
            }


            if (SelectedAnimationIndex < 0)
            {
                return;
            }


            float Duration = AnimationDurations[SelectedAnimationIndex];
            if (Duration > 0)
            {
                AnimationTime += Elapsed;
                if (AnimationTime >= Duration)
                {
                    if (IsLooping)
                    {
                        AnimationTime = AnimationTime % Duration;
                    }
                    else
                    {
                        AnimationTime = Duration;
                    }
                }
            }
            else
            {
                AnimationTime = 0;
            }


            if (IsEffectAsset)
            {
                ApplyTextureFrames();
            }
        }

        private void ApplyTextureFrames()
        {
            foreach (AnimatedPart ActiveAnimatedPart in ListAnimatedPart)
            {
                if (ActiveAnimatedPart.TextureFrames == null)
                {
                    continue;
                }

                int Index;
                if (ActiveAnimatedPart.EffectDataTextureFrameIndices != null)
                {
                    int Frame = (int)Math.Min(Math.Floor(AnimationTime * ActiveAnimatedPart.EffectDataTextureFramesPerSecond), ActiveAnimatedPart.EffectDataTextureFrameIndices.Length - 1);
                    Index = ActiveAnimatedPart.EffectDataTextureFrameIndices[Frame];
                }
                else
                {
                    double TextureAnimationTime = UVAnimationTime;
                    if (IsEffectAsset)
                    {
                        TextureAnimationTime = AnimationTime;
                    }
                    long Frame = (long)Math.Floor(TextureAnimationTime * ActiveAnimatedPart.TextureFramesPerSecond);
                    Index = (int)(((Frame % ActiveAnimatedPart.TextureFrames.Length) + ActiveAnimatedPart.TextureFrames.Length) % ActiveAnimatedPart.TextureFrames.Length);
                }
                ActiveAnimatedPart.Part.Texture = ActiveAnimatedPart.TextureFrames[Index];
            }
        }

        public bool HasDrawableMaterial(string MaterialName)
        {
            foreach (AnimatedPart Part in ListAnimatedPart)
            {
                if (Part.MaterialIndex >= 0 && Definition.Materials[Part.MaterialIndex].Name == MaterialName)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Bind a borrowed texture for this instance. Ownership stays with the caller.</summary>
        public void BindMaterialTexture(string MaterialName, Texture2D Texture)
        {
            if (Texture == null || Texture.IsDisposed)
            {
                throw new ArgumentException("A live texture is required.", nameof(Texture));
            }

            int Matches = 0;
            foreach (AnimatedPart Part in ListAnimatedPart)
            {
                if (Part.MaterialIndex >= 0 && Definition.Materials[Part.MaterialIndex].Name == MaterialName)
                {
                    Part.TextureFrames = null;
                    Part.Part.Texture = Texture;
                    Matches++;
                }
            }

            if (Matches == 0)
            {
                throw new ArgumentException("No drawable material named '" + MaterialName + "'.", nameof(MaterialName));
            }
        }

        public double AnimationDuration(string Name)
        {
            int Index = ListAnimationName.IndexOf(Name);
            if (Index < 0)
            {
                throw new ArgumentException("The glTF file has no animation named \"" + Name + "\".", nameof(Name));
            }

            return AnimationDurations[Index];
        }

        private bool PartTextureIsPremultiplied(AnimatedPart Part)
        {
            return PremultipliedTextures || HasPartTextureOverride(Part);
        }

        public void SetMaterialTextures(IReadOnlyDictionary<int, Texture2D> DicTexture)
        {
            DicMaterialTextureOverride = DicTexture;
        }

        public void SetMaterialSamples(IReadOnlyDictionary<int, ModelMaterialSample> DicSample)
        {
            DicMaterialSample = DicSample;
            AppliedAnimationIndex = int.MinValue;
        }

        private Texture2D GetPartTexture(AnimatedPart Part)
        {
            if (DicMaterialTextureOverride != null && DicMaterialTextureOverride.TryGetValue(Part.MaterialIndex, out Texture2D ReplacementTexture))
            {
                return ReplacementTexture;
            }

            if (DicMaterialSample != null && DicMaterialSample.TryGetValue(Part.MaterialIndex, out ModelMaterialSample Sample) && Sample.Texture != null)
            {
                return Sample.Texture;
            }
            if (Part.Part.Texture != null)
            {
                return Part.Part.Texture;
            }
            return WhiteTexture;
        }

        private bool HasPartTextureOverride(AnimatedPart Part)
        {
            return DicMaterialTextureOverride != null && DicMaterialTextureOverride.ContainsKey(Part.MaterialIndex)
                || DicMaterialSample != null && DicMaterialSample.TryGetValue(Part.MaterialIndex, out ModelMaterialSample Sample) && Sample.Texture != null;
        }

        private bool HasTranslucentOpacityOverride(AnimatedPart ModelPart)
        {
            return DicMaterialSample != null && DicMaterialSample.TryGetValue(ModelPart.MaterialIndex, out ModelMaterialSample MaterialSample)
                && MaterialSample.ReplaceOpacity && MaterialSample.Opacity < 1;
        }

        private bool WritesOpaqueDepth(AnimatedPart Part)
        {
            return Part.MaterialAlphaMode == VisualEffectAnimation.MaterialAlphaModes.Blend && DicMaterialSample != null
                && DicMaterialSample.TryGetValue(Part.MaterialIndex, out ModelMaterialSample Sample) && Sample.WriteOpaqueDepth && !Sample.Additive;
        }

        internal float GetPartOpacity(AnimatedPart Part, float SceneOpacity)
        {
            if (DicMaterialSample != null && DicMaterialSample.TryGetValue(Part.MaterialIndex, out ModelMaterialSample Sample))
            {
                if (Sample.ReplaceOpacity && Sample.Opacity == 0)
                {
                    return 0;
                }

                // Blended materials use material alpha. Opaque and masked materials fade after coverage testing.
                if (Part.MaterialAlphaMode != VisualEffectAnimation.MaterialAlphaModes.Blend
                    && (!Sample.ReplaceOpacity || Part.MaterialAlphaMode != VisualEffectAnimation.MaterialAlphaModes.OpaqueAndBlend))
                {
                    return Sample.Opacity * SceneOpacity;
                }
            }
            return SceneOpacity;
        }

        internal void SetNodePoses(IReadOnlyDictionary<int, ModelNodePose> DicPose)
        {
            DicNodePose = DicPose;
            HasKeyedBillboards = false;
            foreach (ModelNodePose Pose in DicPose.Values)
            {
                if (Pose.UseTransform && Pose.BillboardMode != ModelBillboardModes.None)
                {
                    HasKeyedBillboards = true;
                    break;
                }
            }
            AppliedAnimationIndex = int.MinValue;
        }

        private void LoadLights(GltfSceneData ModelData)
        {
            foreach (Node LightNode in ModelData.Root.LogicalNodes)
            {
                if (LightNode.PunctualLight != null && LightNode.PunctualLight.LightType == PunctualLightType.Point)
                {
                    int NodeIndex = GetAttachedNodes(new List<string>() { LightNode.Name })[0];
                    ListLight.Add(new ModelPointLight(LightNode.PunctualLight, NodeIndex, ModelData.ListLightAnimation));
                }
            }
        }

        /// <summary>
        /// Adds the lights of the model, as they are now, to the ones that light other models. The shader has room for a few, the ones that come after are left out.
        /// </summary>
        public void AddLights(SceneLighting LitScene, Matrix World)
        {
            foreach (ModelPointLight ActiveLight in ListLight)
            {
                if (LitScene.ListPointLight.Count < MaxGpuPointLights)
                {
                    LitScene.ListPointLight.Add(ActiveLight.GetPointLight(this, World));
                }
            }
        }

        public Matrix GetNodeModelTransform(int NodeIndex)
        {
            ApplyAnimationFrame();
            if (NodeIndex < 0 || NodeIndex >= AnimatedScene.Armature.LogicalNodes.Count)
            {
                return Matrix.Identity;
            }
            return ToXna(AnimatedScene.Armature.LogicalNodes[NodeIndex].ModelMatrix);
        }

        /// <summary>
        /// Where a node is when no animation moves the model.
        /// </summary>
        public Matrix GetNodeRestTransform(int NodeIndex)
        {
            AnimatedScene.Armature.SetPoseTransforms();
            AppliedAnimationIndex = int.MinValue;

            return ToXna(AnimatedScene.Armature.LogicalNodes[NodeIndex].ModelMatrix);
        }

        /// <summary>
        /// Turns nodes in their own space on top of their animated pose, as a game bends a bone toward a target: each node's local matrix
        /// becomes its turn times the one the animation (or the node poses) gave it. The dictionary is read at each pose, keyed by node
        /// index; null removes the turns. The pose is built again at the next read or draw.
        /// </summary>
        public void SetNodeTurns(IReadOnlyDictionary<int, System.Numerics.Matrix4x4> DicTurn)
        {
            DicNodeTurn = DicTurn;
            AppliedAnimationIndex = int.MinValue;
        }

        /// <summary>
        /// The nodes with those names and everything attached to them, or the whole model when no name is given. A name several nodes share stands for the first one,
        /// and one the model doesn't have is left out.
        /// </summary>
        public List<int> GetAttachedNodes(List<string> ListNodeName)
        {
            return ArmatureNodes.GetAttachedNodes(AnimatedScene.Armature, ListNodeName);
        }

        /// <summary>
        /// The names nodes can be asked by, each node followed by those attached to it. A name several nodes share stands for the first one.
        /// </summary>
        public List<string> GetNodeNames()
        {
            return ArmatureNodes.GetNodeNames(AnimatedScene.Armature);
        }

        /// <summary>
        /// The node another one is attached to; -1 for a node of its own.
        /// </summary>
        public int GetHoldingNode(int NodeIndex)
        {
            return ArmatureNodes.GetHoldingNode(AnimatedScene.Armature, NodeIndex);
        }

        public ModelAnimationLayer CreateAnimationLayer(string AnimationName, List<int> ListNodeIndex)
        {
            return new ModelAnimationLayer(ListAnimationName.IndexOf(AnimationName), ListNodeIndex);
        }

        /// <summary>
        /// Plays animations on parts of the model over the one it plays, in the order of the list; null removes them. The list is read at each pose:
        /// give it again once a layer changed, so the pose is built again.
        /// </summary>
        public void SetAnimationLayers(List<ModelAnimationLayer> ListLayer)
        {
            ListAnimationLayer = ListLayer;
            AppliedAnimationIndex = int.MinValue;
        }

        private void ApplyAnimationLayers()
        {
            IReadOnlyList<NodeInstance> ListNode = AnimatedScene.Armature.LogicalNodes;
            foreach (ModelAnimationLayer Layer in ListAnimationLayer)
            {
                if (Layer.Weight <= 0)
                {
                    continue;
                }

                foreach (int NodeIndex in Layer.ListNodeIndex)
                {
                    NodeInstance LayerNode = ListNode[NodeIndex];
                    if (Layer.Weight >= 1)
                    {
                        LayerNode.SetAnimationFrame(Layer.AnimationIndex, Convert.ToSingle(Layer.Seconds));
                        continue;
                    }

                    AffineTransform PreviousPose = LayerNode.LocalTransform.GetDecomposed();
                    SparseWeight8 PreviousMorph = LayerNode.MorphWeights;
                    LayerNode.SetAnimationFrame(Layer.AnimationIndex, Convert.ToSingle(Layer.Seconds));
                    SparseWeight8 LayerMorph = LayerNode.MorphWeights;
                    LayerNode.LocalTransform = ArmatureNodes.BlendPoses(PreviousPose, LayerNode.LocalTransform.GetDecomposed(), Layer.Weight);
                    LayerNode.MorphWeights = SparseWeight8.InterpolateLinear(PreviousMorph, LayerMorph, Layer.Weight);
                }
            }
        }

        public void SetAnimationPoseSequence(List<AnimationPoseSample> ListPoseSample)
        {
            AnimationPoseSample LastSample = ListPoseSample[ListPoseSample.Count - 1];
            SelectedAnimationIndex = ListAnimationName.IndexOf(LastSample.Clip);
            AnimationTime = LastSample.Seconds;
            ListAnimationPoseSample = ListPoseSample;
            AppliedAnimationIndex = int.MinValue;
        }

        private void ApplyAnimationPoseSequence()
        {
            IReadOnlyList<NodeInstance> ListNode = AnimatedScene.Armature.LogicalNodes;
            if (ArrayPreviousLocalPose == null)
            {
                ArrayPreviousLocalPose = new AffineTransform[ListNode.Count];
            }

            foreach (AnimationPoseSample PoseSample in ListAnimationPoseSample)
            {
                if (PoseSample.Weight < 1)
                {
                    for (int N = 0; N < ListNode.Count; N++)
                    {
                        ArrayPreviousLocalPose[N] = ListNode[N].LocalTransform.GetDecomposed();
                    }
                }

                int AnimationIndex = ListAnimationName.IndexOf(PoseSample.Clip);
                AnimatedScene.Armature.SetAnimationFrame(AnimationIndex, Convert.ToSingle(PoseSample.Seconds), false);
                if (PoseSample.Weight < 1)
                {
                    for (int N = 0; N < ListNode.Count; N++)
                    {
                        ListNode[N].LocalTransform = ArmatureNodes.BlendPoses(ArrayPreviousLocalPose[N], ListNode[N].LocalTransform.GetDecomposed(), PoseSample.Weight);
                    }
                }
            }
        }

        public void SetTextureSeconds(double Seconds)
        {
            UVAnimationTime = Seconds;
            if (!IsEffectAsset)
            {
                ApplyTextureFrames();
            }
        }

        public void SetAnimationSeconds(double Seconds)
        {
            SetAnimationSeconds(Seconds, false);
        }

        public void SetAnimationSeconds(double Seconds, bool IncludeTextureClock)
        {
            if (ListAnimationPoseSample != null)
            {
                ListAnimationPoseSample = null;
                AppliedAnimationIndex = int.MinValue;
            }

            if (!FloatingPoint.IsFinite(Seconds) || Seconds < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(Seconds));
            }

            if (IncludeTextureClock)
            {
                SetTextureSeconds(Seconds);
            }

            if (SelectedAnimationIndex < 0)
            {
                return;
            }


            float Duration = AnimationDurations[SelectedAnimationIndex];
            if (Duration > 0)
            {
                AnimationTime = Math.Min(Math.Max(0, Seconds), Duration);
            }
            else
            {
                AnimationTime = 0;
            }
            if (IsEffectAsset)
            {
                ApplyTextureFrames();
            }
        }

        public void PlayAnimation(string Name)
        {
            int Index = ListAnimationName.IndexOf(Name);
            if (Index < 0)
            {
                throw new ArgumentException("The glTF file has no animation named \"" + Name + "\".", nameof(Name));
            }

            PlayAnimation(Index);
        }

        public void PlayAnimation(int Index)
        {
            if (Index < 0 || Index >= ListAnimationName.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(Index));
            }


            if (Index == SelectedAnimationIndex)
            {
                return;
            }


            SelectedAnimationIndex = Index;
            ListAnimationPoseSample = null;
            AnimationTime = 0;
            if (IsEffectAsset)
            {
                ApplyTextureFrames();
            }


            if (IsUVOnlyAnimation[Index])
            {
                UVAnimationTime = 0;
            }
        }

        public void StopAnimation()
        {
            if (SelectedAnimationIndex < 0)
            {
                return;
            }

            SelectedAnimationIndex = -1;
            ListAnimationPoseSample = null;
            AnimationTime = 0;
            if (IsEffectAsset)
            {
                ApplyTextureFrames();
            }
        }

        public void RestartAnimation()
        {
            if (SelectedAnimationIndex >= 0)
            {
                AnimationTime = 0;
                UVAnimationTime = 0;
                ApplyTextureFrames();
            }
        }

        internal void ApplyEffectTracks(GraphicsDevice Device)
        {
            IsUVOnlyAnimation = new bool[Definition.Animations.Count];
            for (int A = 0; A < Definition.Animations.Count; A++)
            {
                IsUVOnlyAnimation[A] = Definition.Animations[A].UvOnly;
            }
            if (IsUVOnlyAnimation.Length == 0)
            {
                IsUVOnlyAnimation = Array.Empty<bool>();
            }

            foreach (VisualEffectAnimation.EffectMaterial Material in Definition.Materials)
            {
                foreach (VisualEffectAnimation.EffectCurve4 Curve in Material.Color)
                {
                    ListMaterialColorTrack.Add(new MaterialColorTrack {
                        AnimationIndex = Curve.AnimationIndex,
                        MaterialIndex = Material.Index,
                        ChangesOpacity = ChangesOpacity(Curve),
                        Sampler = new EffectColorCurve(Curve)
                    });
                }

                if (Material.RawOpacity == null)
                {
                    continue;
                }

                RawOpacityTracks.Add(Material.Index, new RawOpacityTrack {
                    AnimationIndex = Material.RawOpacity.AnimationIndex,
                    Linear = Material.RawOpacity.Linear,
                    Times = Material.RawOpacity.Times,
                    Values = Material.RawOpacity.Values
                });
            }

            foreach (VisualEffectAnimation.EffectMaterial Material in Definition.Materials)
            {
                foreach (VisualEffectAnimation.EffectCurve2 Curve in Material.UvOffsetCurve)
                {
                    ListGltfUvAnimation.Add(new GltfUvAnimation {
                        AnimationIndex = Curve.AnimationIndex,
                        MaterialIndex = Material.Index,
                        Duration = Curve.Duration,
                        LoopDelta = Curve.LoopDelta,
                        AccumulateLoops = Curve.AccumulateLoops,
                        Sampler = new EffectUvCurve(Curve)
                    });
                }
            }

            if (RawOpacityTracks.Count == 0)
            {
                return;
            }

            MaterialEffect = Content.Load<Effect>("Shaders/RawOpacity").Clone();
        }

        private static bool ChangesOpacity(VisualEffectAnimation.EffectCurve4 ColorCurve)
        {
            foreach (Vector4 KeyColor in ColorCurve.Values)
            {
                if (KeyColor.W < 1)
                {
                    return true;
                }
            }

            return false;
        }

        private sealed class EffectColorCurve : ICurveSampler<System.Numerics.Vector4>
        {
            private readonly VisualEffectAnimation.EffectCurve4 Curve;

            public EffectColorCurve(VisualEffectAnimation.EffectCurve4 Curve)
            {
                this.Curve = Curve;
            }

            public System.Numerics.Vector4 GetPoint(float Offset)
            {
                Vector4 Value = Curve.Sample(Offset);
                return new System.Numerics.Vector4(Value.X, Value.Y, Value.Z, Value.W);
            }
        }

        private sealed class EffectUvCurve : ICurveSampler<System.Numerics.Vector2>
        {
            private readonly VisualEffectAnimation.EffectCurve2 Curve;

            public EffectUvCurve(VisualEffectAnimation.EffectCurve2 Curve)
            {
                this.Curve = Curve;
            }

            public System.Numerics.Vector2 GetPoint(float Offset)
            {
                Vector2 Value = Curve.Sample(Offset);
                return new System.Numerics.Vector2(Value.X, Value.Y);
            }
        }



        internal System.Numerics.Vector4 SampleMaterialColor(AnimatedPart Part)
        {
            foreach (MaterialColorTrack Track in ListMaterialColorTrack)
            {
                if (Track.AnimationIndex != SelectedAnimationIndex || Track.MaterialIndex != Part.MaterialIndex)
                {
                    continue;
                }

                System.Numerics.Vector4 Value = Track.Sampler.GetPoint((float)AnimationTime);
                if (!FloatingPoint.IsFinite(Value.X) || !FloatingPoint.IsFinite(Value.Y) || !FloatingPoint.IsFinite(Value.Z) || !FloatingPoint.IsFinite(Value.W) || Value.X < 0 || Value.X > 1
                    || Value.Y < 0 || Value.Y > 1
                    || Value.Z < 0 || Value.Z > 1 || Value.W < 0 || Value.W > 1)
                {
                    throw new InvalidDataException($"Material {Track.MaterialIndex} at {AnimationTime:R}s has invalid animated color/opacity {Value}.");
                }

                // An animated slot opacity replaces its initial material opacity rather than multiplying it.
                if (Part.RawOpacity != null && Part.RawOpacity.AnimationIndex == SelectedAnimationIndex)
                {
                    Value.W = Part.RawOpacity.Sample((float)AnimationTime);
                }

                return ApplyPartOpacity(Part, Value);
            }

            System.Numerics.Vector4 Color = Part.MaterialColor;
            Color.W *= Part.MaterialOpacity;
            return ApplyPartOpacity(Part, Color);
        }

        internal virtual System.Numerics.Vector4 ApplyPartOpacity(AnimatedPart Part, System.Numerics.Vector4 Color)
        {
            if (DicMaterialSample != null && DicMaterialSample.TryGetValue(Part.MaterialIndex, out ModelMaterialSample Sample))
            {
                // The sample's tint, which unlit parts take too (it multiplies the colour before any light).
                Color.X *= Sample.Color.X;
                Color.Y *= Sample.Color.Y;
                Color.Z *= Sample.Color.Z;

                if (Sample.ReplaceOpacity && (Part.MaterialAlphaMode == VisualEffectAnimation.MaterialAlphaModes.Blend
                    || Part.MaterialAlphaMode == VisualEffectAnimation.MaterialAlphaModes.OpaqueAndBlend))
                {
                    Color.W = Sample.Opacity;
                }
                else if (Part.MaterialAlphaMode == VisualEffectAnimation.MaterialAlphaModes.Blend)
                {
                    Color.W *= Sample.Opacity;
                }
            }
            return Color;
        }





        // Explicit continuous UV-only clips use their own timer. Ordinary material tracks follow the selected clip clock.
        internal bool TryGetAnimatedUVOffset(int MaterialIndex, out Vector2 Offset)
        {
            Vector2? AmbientOffset = null;
            foreach (GltfUvAnimation Track in ListGltfUvAnimation)
            {
                if (Track.MaterialIndex != MaterialIndex)
                {
                    continue;
                }
                bool IsUVOnly = IsUVOnlyAnimation[Track.AnimationIndex];
                if (Track.AnimationIndex == SelectedAnimationIndex)
                {
                    double TrackTime = AnimationTime;
                    if (IsUVOnly && Track.AccumulateLoops)
                    {
                        TrackTime = UVAnimationTime;
                    }
                    Offset = Track.Sample(TrackTime);
                    if (DicMaterialSample != null && DicMaterialSample.TryGetValue(MaterialIndex, out ModelMaterialSample AnimatedSample))
                    {
                        Offset += AnimatedSample.TextureOffset;
                    }
                    return true;
                }
                if (AmbientOffset == null && IsUVOnly && Track.AccumulateLoops)
                {
                    AmbientOffset = Track.Sample(UVAnimationTime);
                }
            }
            if (AmbientOffset.HasValue)
            {
                Offset = AmbientOffset.Value;
                if (DicMaterialSample != null && DicMaterialSample.TryGetValue(MaterialIndex, out ModelMaterialSample AmbientSample))
                {
                    Offset += AmbientSample.TextureOffset;
                }
                return true;
            }
            if (DicMaterialSample != null && DicMaterialSample.TryGetValue(MaterialIndex, out ModelMaterialSample StaticSample))
            {
                Offset = Definition.Materials[MaterialIndex].UvOffset + StaticSample.TextureOffset;
                return true;
            }
            Offset = Vector2.Zero;
            return false;
        }

        // Each completed loop adds the clip's end-start offset, so scrolling continues instead of
        // snapping back to the first key. The result is wrapped to [0, 1) to keep float precision.
        internal void ApplyUVTransform(AnimatedPart Part)
        {
            Vector2 Offset;
            if (TryGetAnimatedUVOffset(Part.MaterialIndex, out Vector2 AnimatedOffset))
            {
                Offset = AnimatedOffset;
            }
            else
            {
                Offset = Part.UVOffset;
            }
            // Wrapping keeps precision; the preview samples textures with LinearWrap.
            Offset = ProjectEternity.Core.Graphics.GltfTextureCoordinates.Wrap(Offset);
            for (int V = 0; V < Part.Vertices.Length; V++)
            {
                Part.Vertices[V].TextureCoordinate = GltfTextureCoordinates.Transform(Part.SourceUV[V], Part.UVScale, Part.UVRotation, Offset);
            }
        }

        private void RefreshDrawableTransforms()
        {
            DrawableTransforms.Clear();
            foreach (DrawableInstance Drawable in AnimatedScene)
            {
                DrawableTransforms.Add(Drawable.Template, Drawable.Transform);
            }
        }

        private void LoadBillboardTracks(ModelRoot Model)
        {
            BillboardTracks.Clear();
            foreach (Node Root in BillboardNodes.Values)
            {
                AffineTransform Local = Root.LocalTransform;
                BillboardTrack[] ArrayTracks = new BillboardTrack[Model.LogicalAnimations.Count];
                for (int T = 0; T < ArrayTracks.Length; T++)
                {
                    BillboardTrack Track = new BillboardTrack
                    {
                        BaseScale = Local.Scale,
                        BaseRotation = Local.Rotation,
                        BaseTranslation = Local.Translation
                    };
                    foreach (AnimationChannel Channel in Model.LogicalAnimations[T].Channels)
                    {
                        if (Channel.TargetNode != Root)
                        {
                            continue;
                        }

                        if (Channel.TargetNodePath == PropertyPath.scale)
                        {
                            IAnimationSampler<System.Numerics.Vector3> ScaleSampler = Channel.GetSamplerOrNull<System.Numerics.Vector3>();
                            if (ScaleSampler != null)
                            {
                                Track.Scale = ScaleSampler.CreateCurveSampler(true);
                            }
                            if (Track.Scale == null)
                            {
                                throw new InvalidDataException("A billboard scale channel has no VEC3 samples.");
                            }
                        }
                        else if (Channel.TargetNodePath == PropertyPath.rotation)
                        {
                            IAnimationSampler<System.Numerics.Quaternion> RotationSampler = Channel.GetSamplerOrNull<System.Numerics.Quaternion>();
                            if (RotationSampler != null)
                            {
                                Track.Rotation = RotationSampler.CreateCurveSampler(true);
                            }
                            if (Track.Rotation == null)
                            {
                                throw new InvalidDataException("A billboard rotation channel has no quaternion samples.");
                            }
                        }
                        else if (Channel.TargetNodePath == PropertyPath.translation)
                        {
                            IAnimationSampler<System.Numerics.Vector3> TranslationSampler = Channel.GetSamplerOrNull<System.Numerics.Vector3>();
                            if (TranslationSampler != null)
                            {
                                Track.Translation = TranslationSampler.CreateCurveSampler(true);
                            }
                            if (Track.Translation == null)
                            {
                                throw new InvalidDataException("A billboard translation channel has no VEC3 samples.");
                            }
                        }
                    }

                    ArrayTracks[T] = Track;
                }

                BillboardTracks.Add(Root.Name, ArrayTracks);
            }
        }

        /// <summary>
        /// Tells if the whole model turns to the camera, like a sprite.
        /// </summary>
        public bool IsSprite()
        {
            foreach (AnimatedPart Part in ListAnimatedPart)
            {
                if (Part.BillboardRoot == null)
                {
                    return false;
                }
            }

            return ListAnimatedPart.Count > 0;
        }

        private void ApplyBillboardPose(Matrix BillboardView)
        {
            if (!BillboardView.Decompose(out _, out Quaternion ViewRotation, out _))
            {
                throw new InvalidDataException("The view transform cannot be decomposed for effect billboards.");
            }

            System.Numerics.Quaternion Facing = new System.Numerics.Quaternion(-ViewRotation.X, -ViewRotation.Y, -ViewRotation.Z, ViewRotation.W);
            float Time = (float)AnimationTime;
            foreach (Node Root in BillboardNodes.Values)
            {
                System.Numerics.Matrix4x4 Basis = System.Numerics.Matrix4x4.CreateFromQuaternion(Facing);
                if (BillboardModes[Root.Name] == "verticalProjected")
                {
                    // The game projects the camera basis without renormalizing it.
                    Basis.M12 = Basis.M21 = Basis.M23 = Basis.M32 = 0;
                    Basis.M22 = 1;
                }
                if (AreBillboardsMirrored)
                {
                    Basis = System.Numerics.Matrix4x4.CreateScale(-1, 1, 1) * Basis;
                }

                System.Numerics.Vector3 Scale;
                System.Numerics.Quaternion Rotation;
                System.Numerics.Vector3 Translation;
                if (SelectedAnimationIndex >= 0)
                {
                    BillboardTrack Track = BillboardTracks[Root.Name][SelectedAnimationIndex];
                    if (Track.Scale != null)
                    {
                        Scale = Track.Scale.GetPoint(Time);
                    }
                    else
                    {
                        Scale = Track.BaseScale;
                    }
                    if (Track.Rotation != null)
                    {
                        Rotation = Track.Rotation.GetPoint(Time);
                    }
                    else
                    {
                        Rotation = Track.BaseRotation;
                    }
                    if (Track.Translation != null)
                    {
                        Translation = Track.Translation.GetPoint(Time);
                    }
                    else
                    {
                        Translation = Track.BaseTranslation;
                    }
                }
                else
                {
                    AffineTransform Pose = Root.LocalTransform;
                    Scale = Pose.Scale;
                    Rotation = Pose.Rotation;
                    Translation = Pose.Translation;
                }

                System.Numerics.Matrix4x4 Matrix = System.Numerics.Matrix4x4.CreateScale(Scale) * System.Numerics.Matrix4x4.CreateFromQuaternion(
                    Rotation) * Basis * System.Numerics.Matrix4x4.CreateTranslation(Translation);
                AnimatedScene.Armature.SetLocalMatrix(Root.Name, Matrix);
            }
        }

        private void ApplyKeyedBillboards(Matrix BillboardView)
        {
            BillboardView.Decompose(out _, out Quaternion ViewRotation, out _);
            System.Numerics.Quaternion Facing = new System.Numerics.Quaternion(-ViewRotation.X, -ViewRotation.Y, -ViewRotation.Z, ViewRotation.W);
            System.Numerics.Matrix4x4 CameraFacing = System.Numerics.Matrix4x4.CreateFromQuaternion(Facing);
            if (AreBillboardsMirrored)
            {
                CameraFacing = System.Numerics.Matrix4x4.CreateScale(-1, 1, 1) * CameraFacing;
            }
            System.Numerics.Matrix4x4 VerticalFacing = CameraFacing;
            VerticalFacing.M12 = VerticalFacing.M21 = VerticalFacing.M23 = VerticalFacing.M32 = 0;
            VerticalFacing.M22 = 1;
            foreach (KeyValuePair<int, ModelNodePose> Entry in DicNodePose)
            {
                ModelNodePose Pose = Entry.Value;
                if (!Pose.UseTransform || Pose.BillboardMode == ModelBillboardModes.None)
                {
                    continue;
                }

                System.Numerics.Matrix4x4 Local = Pose.LocalTransform;
                System.Numerics.Vector3 Position = Local.Translation;
                Local.Translation = System.Numerics.Vector3.Zero;
                if (Pose.BillboardMode == ModelBillboardModes.ProjectedVertical)
                {
                    Local *= VerticalFacing;
                }
                else
                {
                    Local *= CameraFacing;
                }
                Local.Translation = Position;
                AnimatedScene.Armature.LogicalNodes[Entry.Key].LocalMatrix = Local;
            }
        }

        internal virtual void ApplyScenePose(bool TimeChanged, bool FaceCamera, Matrix BillboardView)
        {
            if (TimeChanged)
            {
                if (ListAnimationPoseSample != null)
                {
                    ApplyAnimationPoseSequence();
                }
                else
                {
                    AnimatedScene.Armature.SetAnimationFrame(SelectedAnimationIndex, Convert.ToSingle(AnimationTime), false);
                }

                if (ListAnimationLayer != null)
                {
                    ApplyAnimationLayers();
                }

                if (DicNodePose != null)
                {
                    foreach (KeyValuePair<int, ModelNodePose> Entry in DicNodePose)
                    {
                        NodeInstance Node = AnimatedScene.Armature.LogicalNodes[Entry.Key];
                        ModelNodePose Pose = Entry.Value;
                        if (Pose.UseTransform)
                        {
                            Node.LocalMatrix = Pose.LocalTransform;
                        }
                        if (Pose.ArrayMorphWeight != null)
                        {
                            Node.MorphWeights = SparseWeight8.Create(Pose.ArrayMorphWeight);
                        }
                    }
                }

                if (DicNodeTurn != null)
                {
                    foreach (KeyValuePair<int, System.Numerics.Matrix4x4> Entry in DicNodeTurn)
                    {
                        NodeInstance Node = AnimatedScene.Armature.LogicalNodes[Entry.Key];
                        Node.LocalMatrix = Entry.Value * Node.LocalMatrix;
                    }
                }
            }

            if (FaceCamera)
            {
                ApplyBillboardPose(BillboardView);
                if (HasKeyedBillboards)
                {
                    ApplyKeyedBillboards(BillboardView);
                }
            }

            RefreshDrawableTransforms();
        }

        internal virtual bool HasCameraFacingParts()
        {
            return HasKeyedBillboards || BillboardNodes.Count > 0;
        }

        internal virtual bool IsCameraFacingPart(AnimatedPart Part)
        {
            return Part.BillboardRoot != null;
        }

        /// <summary>
        /// Poses the model at its current time. Posing is slow, so only a draw or a pose read asks for it, not each time change.
        /// </summary>
        private void ApplyAnimationFrame(Matrix? BillboardView = null)
        {
            bool TimeChanged = AppliedAnimationIndex != SelectedAnimationIndex || AppliedAnimationTime != AnimationTime;
            bool FaceCamera = BillboardView.HasValue;
            TimeChanged |= !FaceCamera && AppliedBillboards;
            if (!TimeChanged && !FaceCamera)
            {
                return;
            }


            ApplyScenePose(TimeChanged, FaceCamera, BillboardView.GetValueOrDefault());

            AppliedAnimationIndex = SelectedAnimationIndex;
            AppliedAnimationTime = AnimationTime;
            AppliedBillboards = FaceCamera;
            if (UsesGpuMesh)
            {
                UpdateGpuPose();
                return;
            }

            // The spell panel samples the pose, then draws it. Camera-facing cards are the only
            // vertices that still change between those two calls.
            bool OnlyBillboards = !TimeChanged && BillboardView.HasValue && !HasKeyedBillboards;
            foreach (AnimatedPart Part in ListAnimatedPart)
            {
                if (OnlyBillboards && !IsCameraFacingPart(Part))
                {
                    continue;
                }

                IGeometryTransform Transform = GetPartTransform(Part);
                if (Transform == null)
                {
                    continue;
                }

                for (int V = 0; V < Part.Vertices.Length; V++)
                {
                    System.Numerics.Vector3 Position = Part.Geometry.GetPosition(Part.Indices[V], Transform);
                    if (!FloatingPoint.IsFinite(Position.X) || !FloatingPoint.IsFinite(Position.Y) || !FloatingPoint.IsFinite(Position.Z))
                    {
                        throw new InvalidDataException("An animated vertex has a non-finite position.");
                    }

                    Part.Vertices[V].Position = new Vector3(Position.X, Position.Y, Position.Z);
                }

                ApplyLighting(Part, Transform);
                if (KeepsPosedPositions(Part))
                {
                    ComputeBounds(Part);
                }

                if (Part.SourceUV != null)
                {
                    ApplyUVTransform(Part);
                }

                Part.Buffer.SetData(Part.Vertices, 0, Part.Vertices.Length, SetDataOptions.Discard);
            }
        }

        private void BuildMesh(GraphicsDevice GraphicsDevice, GltfSceneData ModelData, Mesh GltfMesh, DrawableInstance Drawable, List<MeshPart> ListPart, ref Vector3 MinimumPosition, ref Vector3 MaximumPosition)
        {
            if (GltfMesh != null)
            {
                HashSet<Node> BillboardRoots = new HashSet<Node>();
                if (BillboardNodes.Count > 0)
                {
                    foreach (Node MeshNode in GltfMesh.LogicalParent.LogicalNodes)
                    {
                        if (MeshNode.Mesh != GltfMesh)
                        {
                            continue;
                        }
                        Node Root = MeshNode;
                        while (Root.VisualParent != null)
                        {
                            Root = Root.VisualParent;
                        }

                        if (Root.Name != null && BillboardNodes.ContainsKey(Root.Name))
                        {
                            BillboardRoots.Add(Root);
                        }
                        else
                        {
                            BillboardRoots.Add(null);
                        }
                    }

                    if (BillboardRoots.Count > 1)
                    {
                        throw new NotSupportedException("A mesh shared across different billboard roots must be exported as separate instances.");
                    }
                }

                GltfMeshGeometry MeshGeometry;
                if (!DicGeometryByMesh.TryGetValue(GltfMesh.LogicalIndex, out MeshGeometry))
                {
                    MeshGeometry = new GltfMeshGeometry(ModelData, GltfMesh);
                    DicGeometryByMesh.Add(GltfMesh.LogicalIndex, MeshGeometry);
                }

                Node BillboardRoot = null;
                foreach (Node MeshBillboardRoot in BillboardRoots)
                {
                    BillboardRoot = MeshBillboardRoot;
                    break;
                }
                IGeometryTransform Transform = Drawable.Transform;
                int PrimitiveIndex = 0;
                foreach (MeshPrimitive ActiveMeshPrimitive in GltfMesh.Primitives)
                {
                    GltfPrimitiveGeometry PrimitiveGeometry = MeshGeometry.ListPrimitive[PrimitiveIndex++];
                    GltfMeshData MeshData = ModelData.GetMesh(ActiveMeshPrimitive);
                    GltfMaterialData MaterialData = ModelData.GetMaterial(ActiveMeshPrimitive.Material);
                    SharpGLTF.Memory.IAccessorArray<System.Numerics.Vector3> ArrayVertexPosition = MeshData.Positions;
                    List<int> ListVertexIndex = MeshData.ListVertexIndex;
                    SharpGLTF.Memory.IAccessorArray<System.Numerics.Vector4> ArrayVertexColor = MeshData.Colors;
                    System.Numerics.Vector4 ColorMultiplier = MaterialData.Color;
                    SharpGLTF.Schema2.Texture MaterialTexture = MaterialData.Texture;
                    SharpGLTF.Memory.IAccessorArray<System.Numerics.Vector2> ArrayUV = null;
                    if (MaterialTexture != null)
                    {
                        ArrayUV = MeshData.GetTextureCoordinates(MaterialData.TextureCoordinate);
                    }

                    VisualEffectAnimation.EffectMaterial EffectMaterial;
                    if (ActiveMeshPrimitive.Material == null)
                    {
                        EffectMaterial = null;
                    }
                    else
                    {
                        EffectMaterial = Definition.FindMaterial(ActiveMeshPrimitive.Material.LogicalIndex);
                    }
                    float MaterialOpacity;
                    int RenderMode;
                    float SelfIllumination;
                    if (EffectMaterial != null)
                    {
                        MaterialOpacity = EffectMaterial.Opacity;
                        RenderMode = EffectMaterial.RenderMode;
                        SelfIllumination = EffectMaterial.SelfIllumination;
                    }
                    else
                    {
                        MaterialOpacity = GetMaterialFloat(ActiveMeshPrimitive.Material, "opacity", 1);
                        RenderMode = GetRenderMode(ActiveMeshPrimitive.Material);
                        SelfIllumination = GetSelfIllumination(ActiveMeshPrimitive.Material);
                    }
                    VertexPositionColorTexture[] ArrayVertex = new VertexPositionColorTexture[ListVertexIndex.Count];
                    System.Numerics.Vector4[] ArraySourceVertexColor = new System.Numerics.Vector4[ArrayVertex.Length];
                    int[] ArraySourceIndices = new int[ArrayVertex.Length];
                    int CurrentVertexID = 0;

                    foreach (int VertexIndex in ListVertexIndex)
                    {
                        ArraySourceIndices[CurrentVertexID] = VertexIndex;
                        AddVertex(VertexIndex, PrimitiveGeometry, Transform, ArrayVertexColor, System.Numerics.Vector4.One, ArrayUV, ArrayVertex, ArraySourceVertexColor, ref CurrentVertexID);
                    }

                    foreach (VertexPositionColorTexture ActiveVertex in ArrayVertex)
                    {
                        MinimumPosition = Vector3.Min(MinimumPosition, ActiveVertex.Position);
                        MaximumPosition = Vector3.Max(MaximumPosition, ActiveVertex.Position);
                    }


                    MeshPart NewMeshPart = new MeshPart { TriangleCount = ListVertexIndex.Count / 3, OwnsTexture = false };

                    ListPart.Add(NewMeshPart);
                    int MaterialIndex = -1;
                    RawOpacityTrack MaterialRawOpacity = null;
                    bool HasAnimatedOpacity = false;
                    if (ActiveMeshPrimitive.Material != null)
                    {
                        MaterialIndex = ActiveMeshPrimitive.Material.LogicalIndex;
                        RawOpacityTracks.TryGetValue(MaterialIndex, out MaterialRawOpacity);
                        foreach (MaterialColorTrack ColorTrack in ListMaterialColorTrack)
                        {
                            // Sorting the triangles of a solid model at each frame is slow, so a color that only changes its shade keeps it solid.
                            if (ColorTrack.MaterialIndex == MaterialIndex && (IsEffectAsset || ColorTrack.ChangesOpacity))
                            {
                                HasAnimatedOpacity = true;
                                break;
                            }
                        }
                    }
                    System.Nullable<bool> TextureHasTransparency = null;
                    if (MaterialTexture != null)
                    {
                        TextureHasTransparency = ListTexture[MaterialTexture.LogicalIndex].HasTransparency;
                    }
                    AnimatedPart NewAnimatedPart = new AnimatedPart(MaterialData)
                    {
                        Part = NewMeshPart,
                        Drawable = Drawable.Template,
                        BillboardRoot = BillboardRoot,
                        Geometry = PrimitiveGeometry,
                        Indices = ArraySourceIndices,
                        Vertices = ArrayVertex,
                        SourceColors = ArraySourceVertexColor,
                        MaterialIndex = MaterialIndex,
                        MaterialColor = ColorMultiplier,
                        MaterialOpacity = MaterialOpacity,
                        RawOpacity = MaterialRawOpacity,
                        HasNormals = MeshData.Normals != null,
                        SelfIllumination = Math.Clamp(SelfIllumination, 0, 1),
                        DrawOrder = ListAnimatedPart.Count,
                        IsAdditive = RenderMode == RenderModeAdditive || RenderMode == RenderModeAdditiveWithAlpha,
                        RenderMode = RenderMode,
                        IsShadowDecal = MaterialTexture != null && ShadowTextureIndices.Contains(MaterialTexture.LogicalIndex),
                        IsTranslucent = HasAnimatedOpacity || ColorMultiplier.W < 1 || IsBlended(RenderMode, MaterialOpacity, TextureHasTransparency, ArraySourceVertexColor)
                    };
                    NewAnimatedPart.MaterialAlphaMode = VisualEffectAnimation.MaterialAlphaModes.Opaque;
                    NewAnimatedPart.AlphaCutoff = MaterialData.AlphaCutoff;
                    NewAnimatedPart.DoubleSided = MaterialData.DoubleSided;
                    if (EffectMaterial != null)
                    {
                        NewAnimatedPart.MaterialAlphaMode = EffectMaterial.AlphaMode;
                    }
                    if (NewAnimatedPart.MaterialAlphaMode != VisualEffectAnimation.MaterialAlphaModes.OpaqueAndBlend)
                    {
                        NewAnimatedPart.IsShadowDecal = false;
                    }
                    if (KeepsPosedPositions(NewAnimatedPart))
                    {
                        ComputeBounds(NewAnimatedPart);
                    }

                    ListAnimatedPart.Add(NewAnimatedPart);
                    if (ArrayUV != null)
                    {
                        NewAnimatedPart.MaterialIndex = ActiveMeshPrimitive.Material.LogicalIndex;
                        NewAnimatedPart.SourceUV = new Vector2[ArrayVertex.Length];
                        for (int V = 0; V < ArrayVertex.Length; V++)
                        {
                            NewAnimatedPart.SourceUV[V] = ArrayVertex[V].TextureCoordinate;
                        }
                        NewAnimatedPart.UVOffset = MaterialData.UvOffset;
                        NewAnimatedPart.UVScale = MaterialData.UvScale;
                        NewAnimatedPart.UVRotation = MaterialData.UvRotation;
                    }

                    if (MaterialTexture != null)
                    {
                        NewMeshPart.Texture = ListTexture[MaterialTexture.LogicalIndex].Texture;
                        if (EffectMaterial != null && EffectMaterial.Playlist != null)
                        {
                            NewAnimatedPart.TextureFrames = new Texture2D[EffectMaterial.Playlist.Frames.Length];
                            for (int F = 0; F < EffectMaterial.Playlist.Frames.Length; F++)
                            {
                                NewAnimatedPart.TextureFrames[F] = ImageTextures[EffectMaterial.Playlist.Frames[F]];
                            }
                            NewAnimatedPart.TextureFramesPerSecond = EffectMaterial.Playlist.FramesPerSecond;
                            NewAnimatedPart.EffectDataTextureFrameIndices = EffectMaterial.Playlist.SceneFrameIndices;
                            NewAnimatedPart.EffectDataTextureFramesPerSecond = EffectMaterial.Playlist.SceneFramesPerSecond;
                        }
                    }
                }
            }

        }

        private static void AddVertex(int VertexIndex, GltfPrimitiveGeometry PrimitiveGeometry, IGeometryTransform Transform, SharpGLTF.Memory.IAccessorArray<System.Numerics.Vector4> ArrayVertexColor,
            System.Numerics.Vector4 ColorMultiplier, SharpGLTF.Memory.IAccessorArray<System.Numerics.Vector2> ArrayUV, VertexPositionColorTexture[] ArrayVertex,
            System.Numerics.Vector4[] ArraySourceVertexColor, ref int CurrentVertexID)
        {
            System.Numerics.Vector3 VertexPosition = PrimitiveGeometry.GetPosition(VertexIndex, Transform);

            if (!FloatingPoint.IsFinite(VertexPosition.X) || !FloatingPoint.IsFinite(VertexPosition.Y) || !FloatingPoint.IsFinite(VertexPosition.Z))
            {
                throw new InvalidDataException("A vertex has a non-finite position.");
            }

            System.Numerics.Vector4 VertexColor = System.Numerics.Vector4.One;
            if (ArrayVertexColor != null)
            {
                VertexColor = ArrayVertexColor[VertexIndex];
            }
            VertexColor *= ColorMultiplier;

            System.Numerics.Vector2 UV = System.Numerics.Vector2.Zero;
            if (ArrayUV != null)
            {
                UV = ArrayUV[VertexIndex];
            }

            ArraySourceVertexColor[CurrentVertexID] = VertexColor;

            ArrayVertex[CurrentVertexID++] = new VertexPositionColorTexture(new Vector3(VertexPosition.X, VertexPosition.Y, VertexPosition.Z), Color.White, new Vector2(UV.X, UV.Y));
        }

        private void UpdateCpuLighting()
        {
            foreach (AnimatedPart LitPart in ListAnimatedPart)
            {
                IGeometryTransform Transform = GetPartTransform(LitPart);
                if (Transform != null)
                {
                    ApplyLighting(LitPart, Transform);
                    LitPart.Buffer.SetData(LitPart.Vertices, 0, LitPart.Vertices.Length, SetDataOptions.Discard);
                }
            }
        }

        // Normals follow skinning and morphing, so this runs again for every animation frame.
        internal void ApplyLighting(AnimatedPart Part, IGeometryTransform Transform)
        {
            System.Numerics.Vector4 MaterialColor = SampleMaterialColor(Part);
            if (Part.RawOpacity != null)
            {
                MaterialColor.W = 1;
            }

            bool PreserveVertexAlpha = Part.IsTranslucent || HasTranslucentOpacityOverride(Part);
            for (int V = 0; V < Part.Vertices.Length; V++)
            {
                System.Numerics.Vector4 Source = Part.SourceColors[V] * MaterialColor;

                Vector3 VertexColor = new Vector3(Source.X, Source.Y, Source.Z);

                if (Part.HasNormals && CurrentLighting.Enabled && Part.SelfIllumination < 1)
                {
                    System.Numerics.Vector3 Normal = Part.Geometry.GetNormal(Part.Indices[V], Transform);

                    Vector3 ModelNormal = Vector3.Zero;
                    if (FloatingPoint.IsFinite(Normal.X) && FloatingPoint.IsFinite(Normal.Y) && FloatingPoint.IsFinite(Normal.Z))
                    {
                        ModelNormal = new Vector3(Normal.X, Normal.Y, Normal.Z);
                    }

                    bool TwoSidedLight = Part.IsTranslucent || Part.IsAdditive;
                    if (Part.MaterialAlphaMode != VisualEffectAnimation.MaterialAlphaModes.OpaqueAndBlend)
                    {
                        TwoSidedLight = Part.DoubleSided;
                    }
                    Vector3 WorldPosition = Vector3.Zero;
                    Vector3 WorldNormal = Vector3.Zero;
                    if (CurrentLighting.ListPointLight.Count != 0)
                    {
                        WorldPosition = Vector3.Transform(Part.Vertices[V].Position, PointLightWorld);
                        WorldNormal = Vector3.TransformNormal(ModelNormal, PointLightNormalTransform);
                    }

                    VertexColor = CurrentLighting.Apply(VertexColor, ModelNormal, Part.SelfIllumination, TwoSidedLight, WorldPosition, WorldNormal);
                }

                VertexColor = Vector3.Clamp(VertexColor, Vector3.Zero, Vector3.One);
                if (Part.RawOpacity != null || Part.MaterialAlphaMode != VisualEffectAnimation.MaterialAlphaModes.OpaqueAndBlend)
                {
                    Part.Vertices[V].Color = new Color(VertexColor.X, VertexColor.Y, VertexColor.Z, Source.W);
                    continue;
                }

                if (!PreserveVertexAlpha)
                {
                    // The opaque pass keeps only alpha 255, so a zero vertex alpha is discarded.
                    // Writing it as opaque black covers whatever is behind the triangle.
                    if (Source.W == 0)
                    {
                        Part.Vertices[V].Color = new Color(0, 0, 0, 0);
                    }
                    else
                    {
                        Part.Vertices[V].Color = new Color(VertexColor.X, VertexColor.Y, VertexColor.Z, 1f);
                    }
                    continue;
                }

                Part.Vertices[V].Color = new Color(VertexColor.X * Source.W, VertexColor.Y * Source.W, VertexColor.Z * Source.W, Source.W);
            }
        }

        private float GetSelfIllumination(Material GltfMaterial)
        {
            return GetMaterialFloat(GltfMaterial, "selfIllumination", 0);
        }

        private float GetMaterialFloat(Material GltfMaterial, string Name, float Fallback)
        {
            if (Metadata.Material(GltfMaterial) is not System.Text.Json.Nodes.JsonObject MaterialData || MaterialData[Name] is not System.Text.Json.Nodes.JsonValue Value
                || !Value.TryGetValue(out float Result) || !FloatingPoint.IsFinite(Result))
            {
                return Fallback;
            }

            return Result;
        }

        // The opaque pass still blends: source alpha, one minus source alpha. Vertex alpha below 1
        // therefore fades the triangle, including render mode 0. Render mode 1 always blends.
        // Files without source material data fall back to texture or vertex alpha.
        internal static bool IsBlended(int Mode, float Opacity, bool? TextureHasTransparency, System.Numerics.Vector4[] VertexColors)
        {
            if (Mode == 1)
            {
                return true;
            }
            if (TextureHasTransparency == true || Opacity < 1)
            {
                return true;
            }

            foreach (System.Numerics.Vector4 VertexColor in VertexColors)
            {
                if (VertexColor.W < 1)
                {
                    return true;
                }
            }
            return false;
        }

        // Bit 1 of the material render mode selects the source-alpha + one queue (modes 2 and 3).




        private int GetRenderMode(Material GltfMaterial)
        {
            return Metadata.RenderMode(GltfMaterial);
        }

        internal static void ComputeBounds(AnimatedPart Part)
        {
            Vector3 Sum = Vector3.Zero;
            Vector3 Min = new Vector3(float.MaxValue), Max = new Vector3(float.MinValue);
            foreach (VertexPositionColorTexture Vertex in Part.Vertices)
            {
                Sum += Vertex.Position;
                Min = Vector3.Min(Min, Vertex.Position);
                Max = Vector3.Max(Max, Vertex.Position);
            }

            Part.Centroid = Sum / Part.Vertices.Length;
            Part.Bounds = new BoundingBox(Min, Max);
        }

        // Translucent parts whose bounds intersect (e.g. a fountain's water surface, foam ring and spray, which share
        // almost the same centroid) keep the file's draw order, as the game does; a centroid sort would flip them as
        // the camera turns. Separate groups are still sorted back to front.
        private void SortTranslucentParts(Matrix View)
        {
            List<AnimatedPart> ListParts = ListTranslucentPart;
            for (int P = 0; P < ListParts.Count; P++)
            {
                ListParts[P].Cluster = P;
            }

            int Find(int Index)
            {
                while (ListParts[Index].Cluster != Index)
                {
                    Index = ListParts[Index].Cluster = ListParts[ListParts[Index].Cluster].Cluster;
                }

                return Index;
            }

            for (int P = 0; P < ListParts.Count; P++)
            {
                for (int S = P + 1; S < ListParts.Count; S++)
                {
                    if (ListParts[P].Bounds.Intersects(ListParts[S].Bounds))
                    {
                        int A = Find(P), B = Find(S);
                        if (A != B)
                        {
                            ListParts[Math.Max(A, B)].Cluster = Math.Min(A, B);
                        }
                    }
                }
            }


            while (ListTranslucentClusterDepth.Count < ListParts.Count)
            {
                ListTranslucentClusterDepth.Add(new TranslucentClusterDepth());
            }
            foreach (TranslucentClusterDepth ClusterDepth in ListTranslucentClusterDepth)
            {
                ClusterDepth.CentroidSum = Vector3.Zero;
                ClusterDepth.PartCount = 0;
            }
            for (int P = 0; P < ListParts.Count; P++)
            {
                int Root = Find(P);
                TranslucentClusterDepth ClusterDepth = ListTranslucentClusterDepth[Root];

                ClusterDepth.CentroidSum += ListParts[P].Centroid;
                ClusterDepth.PartCount++;
            }

            for (int P = 0; P < ListParts.Count; P++)
            {
                TranslucentClusterDepth ClusterDepth = ListTranslucentClusterDepth[ListParts[P].Cluster = Find(P)];
                ListParts[P].ViewDepth = Vector3.Transform(ClusterDepth.CentroidSum / ClusterDepth.PartCount, View).Z;
            }

            // View space looks down -Z, so the most negative depth is the farthest group.
            ListParts.Sort((First, Second) =>
            {
                int Order = First.ViewDepth.CompareTo(Second.ViewDepth);
                if (Order == 0)
                {
                    Order = First.Cluster.CompareTo(Second.Cluster);
                }

                if (Order != 0)
                {
                    return Order;
                }
                else
                {
                    return First.DrawOrder.CompareTo(Second.DrawOrder);
                }
            });
        }

        // Two passes, matching how the game's textures carry alpha (materials are all flagged OPAQUE):
        // 1. Every part, opaque, writing depth, keeping only texels with alpha == 255.
        // 2. Parts whose texture/color has alpha, sorted back to front, blended (premultiplied),
        //    depth-tested but not written, keeping only texels with alpha < 255.
        // 3. Additive parts (render modes 2 and 3), colour added on top, depth-tested but not written.
        public void Draw(GraphicsDevice GraphicsDevice, GameTime GameTime, AlphaTestEffect ModelEffect)
        {
            if (GraphicsDevice == null || ModelEffect == null || Disposed || ListPart.Count == 0 || Camera == null)
            {
                return;
            }

            float AspectRatio = GraphicsDevice.Viewport.AspectRatio;
            Draw(GraphicsDevice, GameTime, ModelEffect, Camera.CreateView(AspectRatio), Camera.CreateProjection(AspectRatio), Matrix.Identity);
        }

        // Draws into the bound target without clearing it. Life Sim weather reads that color and depth afterward.
        public void Draw(GraphicsDevice GraphicsDevice, GameTime GameTime, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection, Matrix World, float Opacity = 1)
        {
            DrawStage(GraphicsDevice, ModelEffect, View, Projection, World, Opacity, DrawStages.All);
        }

        /// <summary>
        /// Draws a part of the model's passes, for a scene whose models are all solid before any of them blends: Solid does the first pass, Blended the ones after it.
        /// Glow is only the parts that add their light, such as a flame, for a scene that draws them over everything else, and WithoutGlow is the rest.
        /// Returns whether the model has parts that blend.
        /// </summary>
        public bool DrawStage(GraphicsDevice GraphicsDevice, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection, Matrix World, float Opacity, DrawStages Stage)
        {
            if (!FloatingPoint.IsFinite(Opacity) || Opacity < 0 || Opacity > 1)
            {
                throw new ArgumentOutOfRangeException(nameof(Opacity));
            }

            if (Opacity == 0)
            {
                return false;
            }

            if (GraphicsDevice == null || ModelEffect == null || Disposed || ListPart.Count == 0)
            {
                return false;
            }

            bool DrawsSolid = Stage != DrawStages.Blended && Stage != DrawStages.Glow;
            BlendState PreviousBlend = GraphicsDevice.BlendState;
            DepthStencilState PreviousDepth = GraphicsDevice.DepthStencilState;
            RasterizerState PreviousRaster = GraphicsDevice.RasterizerState;
            SamplerState PreviousSampler = GraphicsDevice.SamplerStates[0];
            bool GpuDraw = UsesGpuMesh;
            SamplerState PreviousVertexSampler0;
            if (GpuDraw)
            {
                PreviousVertexSampler0 = GraphicsDevice.VertexSamplerStates[0];
            }
            else
            {
                PreviousVertexSampler0 = null;
            }
            Microsoft.Xna.Framework.Graphics.Texture PreviousVertexTexture0;
            if (GpuDraw)
            {
                PreviousVertexTexture0 = GraphicsDevice.VertexTextures[0];
            }
            else
            {
                PreviousVertexTexture0 = null;
            }
            try
            {
                Matrix ModelView = World * View;
                PrepareModelDraw(ModelEffect, World, ModelView, Projection);
                SetModelDrawMatrices(ModelEffect, View, Projection, World);
                ModelEffect.Alpha = Opacity;
                ModelEffect.ReferenceAlpha = 255;

                GraphicsDevice.BlendState = BlendState.Opaque;
                GraphicsDevice.DepthStencilState = DepthStencilState.Default;
                ModelEffect.AlphaFunction = CompareFunction.Equal;
                ListTranslucentPart.Clear();
                ListAdditivePart.Clear();
                foreach (AnimatedPart Binding in ListAnimatedPart)
                {
                    if (!IsPartVisible(Binding))
                    {
                        continue;
                    }

                    float PartOpacity = GetPartOpacity(Binding, Opacity);
                    if (PartOpacity <= 0)
                    {
                        continue;
                    }
                    ModelEffect.Alpha = PartOpacity;
                    if (DicMaterialSample != null && DicMaterialSample.TryGetValue(Binding.MaterialIndex, out ModelMaterialSample Sample) && Sample.Additive)
                    {
                        ListAdditivePart.Add(Binding);
                        continue;
                    }

                    if (Binding.MaterialAlphaMode != VisualEffectAnimation.MaterialAlphaModes.OpaqueAndBlend)
                    {
                        if (Binding.MaterialAlphaMode == VisualEffectAnimation.MaterialAlphaModes.Blend || PartOpacity < 1)
                        {
                            if (DrawsSolid && WritesOpaqueDepth(Binding))
                            {
                                DrawPart(GraphicsDevice, ModelEffect, Binding);
                            }
                            ListTranslucentPart.Add(Binding);
                        }
                        else if (DrawsSolid)
                        {
                            ModelEffect.AlphaFunction = CompareFunction.Always;
                            DrawPart(GraphicsDevice, ModelEffect, Binding);
                            ModelEffect.AlphaFunction = CompareFunction.Equal;
                        }
                        continue;
                    }

                    if (Binding.IsAdditive)
                    {
                        ListAdditivePart.Add(Binding);
                        continue;
                    }

                    if (DrawsSolid && PartOpacity == 1)
                    {
                        DrawPart(GraphicsDevice, ModelEffect, Binding);
                    }

                    if (IsPartTranslucent(Binding, PartOpacity))
                    {
                        ListTranslucentPart.Add(Binding);
                    }
                }

                bool HasBlendedPart = ListTranslucentPart.Count > 0 || ListAdditivePart.Count > 0;
                if (Stage == DrawStages.Solid)
                {
                    return HasBlendedPart;
                }

                GraphicsDevice.DepthStencilState = DepthStencilState.DepthRead;
                if (ListTranslucentPart.Count > 0 && Stage != DrawStages.Glow)
                {
                    SortTranslucentParts(ModelView);
                    GraphicsDevice.BlendState = BlendState.AlphaBlend;
                    foreach (AnimatedPart Binding in ListTranslucentPart)
                    {
                        ModelEffect.Alpha = GetPartOpacity(Binding, Opacity);
                        if (ModelEffect.Alpha < 1 && !WritesOpaqueDepth(Binding))
                        {
                            ModelEffect.AlphaFunction = CompareFunction.Always;
                        }
                        else
                        {
                            ModelEffect.AlphaFunction = CompareFunction.Less;
                        }
                        if (Binding.IsShadowDecal)
                        {
                            GraphicsDevice.DepthStencilState = GetShadowDepthStencilState(GraphicsDevice, Binding.DrawOrder % 255 + 1);
                        }
                        else
                        {
                            GraphicsDevice.DepthStencilState = DepthStencilState.DepthRead;
                        }
                        // The stencil already makes shadow decals order independent.
                        if (Binding.IsShadowDecal)
                        {
                            DrawPart(GraphicsDevice, ModelEffect, Binding);
                        }
                        else
                        {
                            DrawSortedPart(GraphicsDevice, ModelEffect, Binding, ModelView);
                        }
                    }

                    GraphicsDevice.DepthStencilState = DepthStencilState.DepthRead;
                }


                if (ListAdditivePart.Count == 0 || Stage == DrawStages.WithoutGlow)
                {
                    return HasBlendedPart;
                }

                GraphicsDevice.BlendState = GetAdditiveBlend(GraphicsDevice);
                ModelEffect.AlphaFunction = CompareFunction.Always;
                foreach (AnimatedPart Binding in ListAdditivePart)
                {
                    ModelEffect.Alpha = GetPartOpacity(Binding, Opacity);
                    DrawPart(GraphicsDevice, ModelEffect, Binding);
                }

                return true;
            }
            finally
            {
                GraphicsDevice.BlendState = PreviousBlend;
                GraphicsDevice.DepthStencilState = PreviousDepth;
                GraphicsDevice.RasterizerState = PreviousRaster;
                GraphicsDevice.SamplerStates[0] = PreviousSampler;
                if (GpuDraw)
                {
                    GraphicsDevice.VertexSamplerStates[0] = PreviousVertexSampler0;
                    GraphicsDevice.VertexTextures[0] = PreviousVertexTexture0;
                }
            }
        }

        internal BlendState GetAdditiveBlend(GraphicsDevice GraphicsDevice)
        {
            if (AdditivePremultiplied == null || AdditivePremultiplied.GraphicsDevice != GraphicsDevice)
            {
                if (AdditivePremultiplied != null)
                {
                    AdditivePremultiplied.Dispose();
                }
                AdditivePremultiplied = new BlendState
                {
                    Name = "AdditivePremultiplied",
                    ColorSourceBlend = Blend.One,
                    ColorDestinationBlend = Blend.One,
                    AlphaSourceBlend = Blend.Zero,
                    AlphaDestinationBlend = Blend.One,
                };
            }

            return AdditivePremultiplied;
        }

        internal void PrepareModelDraw(AlphaTestEffect ModelEffect, Matrix World, Matrix ModelView, Matrix Projection)
        {
            if (CurrentLighting.ListPointLight.Count != 0 && PointLightWorld != World)
            {
                PointLightWorld = World;
                PointLightNormalTransform = Matrix.Transpose(Matrix.Invert(World));
                GpuLightingVersion++;
                if (!UsesGpuMesh)
                {
                    UpdateCpuLighting();
                }
            }

            if (UsesGpuMesh)
            {
                UpdateGpuView(ModelView * Projection, GetFogVector(ModelEffect, ModelView));
                UpdateGpuLighting();
            }

            if (HasCameraFacingParts())
            {
                ApplyAnimationFrame(ModelView);
            }
            else
            {
                ApplyAnimationFrame();
            }
        }

        internal static void SetModelDrawMatrices(AlphaTestEffect ModelEffect, Matrix View, Matrix Projection, Matrix World)
        {
            ModelEffect.World = World;
            ModelEffect.View = View;
            ModelEffect.Projection = Projection;
            ModelEffect.VertexColorEnabled = true;
            ModelEffect.DiffuseColor = Vector3.One;
        }

        internal bool IsPartVisible(AnimatedPart ModelPart)
        {
            IGeometryTransform Transform = GetPartTransform(ModelPart);
            return Transform != null && Transform.Visible;
        }

        internal bool IsPartAdditive(AnimatedPart ModelPart)
        {
            return ModelPart.IsAdditive || DicMaterialSample != null
                && DicMaterialSample.TryGetValue(ModelPart.MaterialIndex, out ModelMaterialSample MaterialSample) && MaterialSample.Additive;
        }

        internal bool IsPartTranslucent(AnimatedPart ModelPart, float PartOpacity)
        {
            if (ModelPart.MaterialAlphaMode == VisualEffectAnimation.MaterialAlphaModes.OpaqueAndBlend)
            {
                return ModelPart.IsTranslucent || PartOpacity < 1 || HasPartTextureOverride(ModelPart) || HasTranslucentOpacityOverride(ModelPart);
            }

            return ModelPart.MaterialAlphaMode == VisualEffectAnimation.MaterialAlphaModes.Blend || PartOpacity < 1;
        }

        internal bool HasOpaqueTexels(AnimatedPart ModelPart, float PartOpacity)
        {
            return WritesOpaqueDepth(ModelPart) || ModelPart.MaterialAlphaMode == VisualEffectAnimation.MaterialAlphaModes.OpaqueAndBlend && PartOpacity == 1;
        }

        private DepthStencilState GetShadowDepthStencilState(GraphicsDevice GraphicsDevice, int Reference)
        {
            if (ShadowDepthStencilStates.TryGetValue(Reference, out DepthStencilState State) && State.GraphicsDevice == GraphicsDevice)
            {
                return State;
            }

            if (State != null)
            {
                State.Dispose();
            }
            State = new DepthStencilState
            {
                Name = "ShadowDecal",
                DepthBufferEnable = true,
                DepthBufferWriteEnable = false,
                StencilEnable = true,
                StencilFunction = CompareFunction.NotEqual,
                StencilPass = StencilOperation.Replace,
                ReferenceStencil = Reference,
            };
            ShadowDepthStencilStates[Reference] = State;
            return State;
        }

        // Ordinary cloth (render mode 0) is culled the way the game culls it. The inner belt shell
        // faces the body, and drawing it covers the lit outer shell. Flame cards stay double-sided.
        private void SetCull(GraphicsDevice GraphicsDevice, AnimatedPart Part, AlphaTestEffect ModelEffect)
        {
            SetCullMode(GraphicsDevice, Part, ModelEffect);
            if (Part.IsShadowDecal)
            {
                GraphicsDevice.RasterizerState = GetShadowRasterizerState(GraphicsDevice, GraphicsDevice.RasterizerState.CullMode);
            }
        }

        private RasterizerState GetShadowRasterizerState(GraphicsDevice GraphicsDevice, CullMode ShadowCullMode)
        {
            RasterizerState State;
            if (ShadowRasterizerStates.TryGetValue(ShadowCullMode, out State) && State.GraphicsDevice == GraphicsDevice)
            {
                return State;
            }

            if (State != null)
            {
                State.Dispose();
            }

            State = new RasterizerState();
            State.Name = "ShadowDecal";
            State.CullMode = ShadowCullMode;
            State.DepthBias = ShadowDepthBias;
            State.SlopeScaleDepthBias = ShadowSlopeScaleDepthBias;
            ShadowRasterizerStates[ShadowCullMode] = State;
            return State;
        }

        private void SetCullMode(GraphicsDevice GraphicsDevice, AnimatedPart Part, AlphaTestEffect ModelEffect)
        {
            bool Reversed = ((ModelEffect.World * ModelEffect.View * ModelEffect.Projection).Determinant() > 0) ^ ReverseCullWinding;
            if (Part.MaterialAlphaMode != VisualEffectAnimation.MaterialAlphaModes.OpaqueAndBlend)
            {
                if (Part.DoubleSided)
                {
                    GraphicsDevice.RasterizerState = RasterizerState.CullNone;
                }
                else if (Reversed)
                {
                    GraphicsDevice.RasterizerState = RasterizerState.CullCounterClockwise;
                }
                else
                {
                    GraphicsDevice.RasterizerState = RasterizerState.CullClockwise;
                }
                return;
            }
            if (Part.RenderMode == 0)
            {
                if (Reversed)
                {
                    GraphicsDevice.RasterizerState = RasterizerState.CullCounterClockwise;
                }
                else
                {
                    GraphicsDevice.RasterizerState = RasterizerState.CullClockwise;
                }
            }
            else
            {
                GraphicsDevice.RasterizerState = RasterizerState.CullNone;
            }
        }

        internal void DrawPart(GraphicsDevice GraphicsDevice, AlphaTestEffect ModelEffect, AnimatedPart Binding)
        {
            if (UsesGpuMesh)
            {
                DrawGpuPart(GraphicsDevice, ModelEffect, Binding, false);
                return;
            }
            SetCull(GraphicsDevice, Binding, ModelEffect);
            MeshPart ActivePart = Binding.Part;
            ModelEffect.Texture = GetPartTexture(Binding);
            GraphicsDevice.SetVertexBuffer(ActivePart.Vertices);

            foreach (EffectPass ActivePass in PreparePartEffect(ModelEffect, Binding).CurrentTechnique.Passes)
            {
                ActivePass.Apply();
                GraphicsDevice.SamplerStates[0] = Binding.TextureSampler;
                GraphicsDevice.DrawPrimitives(Microsoft.Xna.Framework.Graphics.PrimitiveType.TriangleList, 0, ActivePart.TriangleCount);
            }
        }

        private Effect PreparePartEffect(AlphaTestEffect ModelEffect, AnimatedPart Binding)
        {
            if (Binding.RawOpacity == null && Binding.MaterialAlphaMode == VisualEffectAnimation.MaterialAlphaModes.OpaqueAndBlend && PartTextureIsPremultiplied(Binding))
            {
                return ModelEffect;
            }

            if (MaterialEffect == null)
            {
                MaterialEffect = Content.Load<Effect>("Shaders/RawOpacity").Clone();
            }
            MaterialEffect.Parameters["MaterialAlphaMode"].SetValue(Convert.ToInt32(Binding.MaterialAlphaMode));
            MaterialEffect.Parameters["AlphaCutoff"].SetValue(Binding.AlphaCutoff);
            MaterialEffect.Parameters["WriteOpaqueDepth"].SetValue(WritesOpaqueDepth(Binding));
            MaterialEffect.Parameters["GlobalOpacity"].SetValue(ModelEffect.Alpha);
            MaterialEffect.Parameters["TexturePremultiplied"].SetValue(Convert.ToSingle(PartTextureIsPremultiplied(Binding)));
            MaterialEffect.Parameters["VertexPremultiplied"].SetValue(Convert.ToSingle(Binding.RawOpacity == null && Binding.MaterialAlphaMode == VisualEffectAnimation.MaterialAlphaModes.OpaqueAndBlend));
            Matrix ModelView = ModelEffect.World * ModelEffect.View;
            MaterialEffect.Parameters["WorldViewProjection"].SetValue(ModelView * ModelEffect.Projection);
            MaterialEffect.Parameters["FogVector"].SetValue(GetFogVector(ModelEffect, ModelView));
            MaterialEffect.Parameters["FogColor"].SetValue(ModelEffect.FogColor);
            float ShaderOpacity = 1f;
            if (Binding.RawOpacity != null)
            {
                ShaderOpacity = SampleMaterialColor(Binding).W;
            }
            if (Binding.MaterialAlphaMode == VisualEffectAnimation.MaterialAlphaModes.OpaqueAndBlend)
            {
                ShaderOpacity *= ModelEffect.Alpha;
            }
            MaterialEffect.Parameters["RawOpacity"].SetValue(ShaderOpacity);
            int AlphaPass;
            switch (ModelEffect.AlphaFunction)
            {
                case CompareFunction.Equal:
                    AlphaPass = 0;
                    break;

                case CompareFunction.Less:
                    AlphaPass = 1;
                    break;

                default:
                    AlphaPass = 2;
                    break;
            }
            MaterialEffect.Parameters["AlphaPass"].SetValue(AlphaPass);
            MaterialEffect.Parameters["ModelTexture"].SetValue(GetPartTexture(Binding));
            return MaterialEffect;
        }

        // Use the same camera-depth fog factor as MonoGame's AlphaTestEffect.
        private static Vector4 GetFogVector(AlphaTestEffect ModelEffect, Matrix ModelView)
        {
            if (!ModelEffect.FogEnabled)
            {
                return Vector4.Zero;
            }

            float FogSpan = ModelEffect.FogStart - ModelEffect.FogEnd;
            if (FogSpan == 0)
            {
                return Vector4.UnitW;
            }

            float FogScale = 1 / FogSpan;
            return new Vector4(ModelView.M13 * FogScale, ModelView.M23 * FogScale, ModelView.M33 * FogScale, (ModelView.M43 + ModelEffect.FogStart) * FogScale);
        }

        // Depth writes are off for blended parts, so a closed shell (e.g. a glass bulb) drawn in file order can paint
        // its far side over its near side. Draw the triangles back to front from the current view instead; triangles
        // at equal depth keep the file order.
        private void DrawSortedPart(GraphicsDevice GraphicsDevice, AlphaTestEffect ModelEffect, AnimatedPart Binding, Matrix View)
        {
            SetCull(GraphicsDevice, Binding, ModelEffect);
            MeshPart ActivePart = Binding.Part;
            int TriangleCount = ActivePart.TriangleCount;
            if (TriangleCount < 2)
            {
                DrawPart(GraphicsDevice, ModelEffect, Binding);
                return;
            }


            if (Binding.ArrayTriangleSortKey == null)
            {
                Binding.ArrayTriangleSortKey = new long[TriangleCount];
                Binding.SortedIndices = new int[TriangleCount * 3];
            }

            if (Binding.Vertices == null)
            {
                AddSortPositions(Binding);
            }

            VertexPositionColorTexture[] ArrayVertices = Binding.Vertices;
            for (int T = 0; T < TriangleCount; T++)
            {
                int First = T * 3;
                Vector3 PositionA = ArrayVertices[First].Position;
                Vector3 PositionB = ArrayVertices[First + 1].Position;
                Vector3 PositionC = ArrayVertices[First + 2].Position;
                float Depth = (PositionA.X + PositionB.X + PositionC.X) * View.M13 + (PositionA.Y + PositionB.Y + PositionC.Y) * View.M23
                    + (PositionA.Z + PositionB.Z + PositionC.Z) * View.M33;
                TriangleDepthBits DepthBits = new TriangleDepthBits();
                DepthBits.Value = Depth;
                int OrderedDepth = DepthBits.Bits;
                if (OrderedDepth < 0)
                {
                    OrderedDepth = int.MinValue - OrderedDepth;
                }
                // The low bits retain file order when two triangles have the same depth.
                Binding.ArrayTriangleSortKey[T] = (Convert.ToInt64(OrderedDepth) << 32) + T;
            }

            // View space looks down -Z, so the most negative depth is the farthest triangle.
            Array.Sort(Binding.ArrayTriangleSortKey);
            for (int T = 0; T < TriangleCount; T++)
            {
                int First = Convert.ToInt32(Binding.ArrayTriangleSortKey[T] & uint.MaxValue) * 3;
                Binding.SortedIndices[T * 3] = First;
                Binding.SortedIndices[T * 3 + 1] = First + 1;
                Binding.SortedIndices[T * 3 + 2] = First + 2;
            }

            if (UsesGpuMesh)
            {
                for (int C = 0; C < Binding.SortedIndices.Length; C++)
                {
                    Binding.SortedIndices[C] = Binding.Gpu.ArrayCornerVertex[Binding.SortedIndices[C]];
                }
            }


            if (ActivePart.Indices == null || ActivePart.Indices.GraphicsDevice != GraphicsDevice)
            {
                if (ActivePart.Indices != null)
                {
                    ActivePart.Indices.Dispose();
                }
                ActivePart.Indices = new DynamicIndexBuffer(GraphicsDevice, IndexElementSize.ThirtyTwoBits, Binding.SortedIndices.Length, BufferUsage.WriteOnly);
            }

            ((DynamicIndexBuffer)ActivePart.Indices).SetData(Binding.SortedIndices, 0, Binding.SortedIndices.Length, SetDataOptions.Discard);

            if (UsesGpuMesh)
            {
                DrawGpuPart(GraphicsDevice, ModelEffect, Binding, true);
                return;
            }

            ModelEffect.Texture = GetPartTexture(Binding);
            GraphicsDevice.SetVertexBuffer(ActivePart.Vertices);
            GraphicsDevice.Indices = ActivePart.Indices;
            foreach (EffectPass ActivePass in PreparePartEffect(ModelEffect, Binding).CurrentTechnique.Passes)
            {
                ActivePass.Apply();
                GraphicsDevice.SamplerStates[0] = Binding.TextureSampler;
                GraphicsDevice.DrawIndexedPrimitives(Microsoft.Xna.Framework.Graphics.PrimitiveType.TriangleList, 0, 0, TriangleCount);
            }

            GraphicsDevice.Indices = null;
        }

        public List<string> GetAnimationNames()
        {
            return new List<string>(ListAnimationName);
        }

        public List<string> GetTextureNames()
        {
            List<string> ListTextureName = new List<string>(ListTexture.Count);
            foreach (ModelTexture ActiveTexture in ListTexture)
            {
                ListTextureName.Add(ActiveTexture.Name);
            }
            return ListTextureName;
        }

        public List<string> GetMaterialNames()
        {
            List<string> ListMaterialName = new List<string>(Definition.Materials.Count);
            foreach (VisualEffectAnimation.EffectMaterial ModelMaterial in Definition.Materials)
            {
                ListMaterialName.Add(ModelMaterial.Name);
            }

            return ListMaterialName;
        }

        public void Dispose()
        {
            if (Disposed)
            {
                return;
            }

            Disposed = true;
            UnloadContent();
        }

        public void UnloadContent()
        {
            DisposeGpuGeometry();
            foreach (MeshPart ActiveParts in ListPart)
            {
                ActiveParts.Dispose();
            }


            ListPart.Clear();
            foreach (ModelTexture Texture in ListTexture)
            {
                Texture.Texture.Dispose();
            }

            ListTexture.Clear();
            if (WhiteTexture != null)
            {
                WhiteTexture.Dispose();
            }
            WhiteTexture = null;
            ListTranslucentPart.Clear();
            ListAdditivePart.Clear();
            if (AdditivePremultiplied != null)
            {
                AdditivePremultiplied.Dispose();
            }
            AdditivePremultiplied = null;
            foreach (DepthStencilState State in ShadowDepthStencilStates.Values)
            {
                State.Dispose();
            }

            ShadowDepthStencilStates.Clear();
            foreach (RasterizerState State in ShadowRasterizerStates.Values)
            {
                State.Dispose();
            }

            ShadowRasterizerStates.Clear();
            ShadowTextureIndices.Clear();
            ListAnimationName.Clear();
            foreach (AnimatedPart Part in ListAnimatedPart)
            {
                if (Part.TextureSampler != SamplerState.LinearWrap)
                {
                    Part.TextureSampler.Dispose();
                }
            }
            ListAnimatedPart.Clear();
            DrawableTransforms.Clear();
            DicGeometryByMesh.Clear();
            DicMorphTargetByGeometry.Clear();
            ListGltfUvAnimation.Clear();
            ListMaterialColorTrack.Clear();
            RawOpacityTracks.Clear();
            if (MaterialEffect != null)
            {
                MaterialEffect.Dispose();
            }
            MaterialEffect = null;
            IsUVOnlyAnimation = Array.Empty<bool>();
            AnimatedScene = null;
            SelectedAnimationIndex = -1;
        }
    }
}
