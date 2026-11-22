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
    public partial class Animated3DModel : IDisposable
    {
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
        private const int RenderModeAdditive = 2;
        private const int RenderModeAdditiveWithAlpha = 3;

        private List<MeshPart> ListPart;
        private Vector3 Center;
        private float Radius = 1;
        private readonly List<ModelTexture> ListTexture;

        private readonly List<string> ListAnimationName;
        private SceneInstance AnimatedScene;
        private EffectModelPlayback EffectPlayback;
        private readonly List<AnimatedPart> ListAnimatedPart;
        private readonly Dictionary<IDrawableTemplate, IGeometryTransform> DrawableTransforms;
        private readonly Dictionary<int, IMeshDecoder<Material>> MeshDecoders;
        private readonly Dictionary<string, Node> BillboardNodes;
        private readonly Dictionary<string, BillboardTrack[]> BillboardTracks;
        private double AppliedAnimationTime = double.NaN;
        private int AppliedAnimationIndex = -1;
        private bool AppliedBillboards;
        private float[] AnimationDurations;
        private double AnimationTime;
        private readonly List<GltfUvAnimation> ListGltfUvAnimation;
        private bool[] IsUVOnlyAnimation;
        private double UVAnimationTime;
        private bool IsEffectAsset;
        private Texture2D[] ImageTextures;
        private readonly Dictionary<string, string> BillboardModes;
        public VisualEffectAnimation Definition { get; private set; }
        private readonly List<MaterialColorTrack> ListMaterialColorTrack;
        private readonly Dictionary<int, RawOpacityTrack> RawOpacityTracks;
        private Effect MaterialEffect;
        // Standard opaque materials need original RGB even under zero alpha. Keep a model's shared images in one convention.
        private bool PremultipliedTextures;
        private int DefaultAnimationIndex;
        public bool IsPaused { get; set; }
        public bool IsLooping { get; set; } = true;

        private Texture2D WhiteTexture;
        private readonly List<AnimatedPart> ListTranslucentPart;
        private readonly List<TranslucentClusterDepth> ListTranslucentClusterDepth;
        private readonly List<AnimatedPart> ListAdditivePart;
        // Colors are premultiplied, so source * One equals straight-alpha source * SourceAlpha.
        // Created per model: a custom blend state binds to the first device that uses it.
        private BlendState AdditivePremultiplied;
        // Shadow decals (black texels with alpha) overlap themselves; each pixel is darkened once per part.
        private readonly HashSet<int> ShadowTextureIndices;
        private readonly Dictionary<int, DepthStencilState> ShadowDepthStencilStates;
        private SceneLighting CurrentLighting;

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
                if (UsesGpuMesh && (CurrentLighting.LightDirections.Length > 8 || CurrentLighting.LightColors.Length > 8))
                {
                    DisposeGpuGeometry();
                    GpuFallbackReason = "More than eight lights requires the CPU renderer.";
                    ApplyAnimationFrame();
                    return;
                }

                if (UsesGpuMesh)
                {
                    return;
                }

                foreach (AnimatedPart Part in ListAnimatedPart)
                {
                    IGeometryTransform Transform = GetPartTransform(Part);
                    if (Transform == null)
                    {
                        continue;
                    }

                    ApplyLighting(Part, Transform);
                    Part.Buffer.SetData(Part.Vertices, 0, Part.Vertices.Length, SetDataOptions.Discard);
                }
            }
        }
        public int SelectedAnimationIndex { get; private set; } = -1;
        public IReadOnlyList<string> AnimationNames => ListAnimationName;
        public double AnimationSeconds => AnimationTime;
        public bool IsEffectModel => IsEffectAsset;
        public ModelPreviewCamera Camera { get; private set; }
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

        private sealed partial class AnimatedPart
        {
            public MeshPart Part;
            public DynamicVertexBuffer Buffer;
            public IDrawableTemplate Drawable;
            public Node BillboardRoot;
            public IMeshPrimitiveDecoder Decoder;
            public EffectModelPlayback.Drawable EffectDrawable;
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
            public EffectEmitter Emitter;
            public EffectParticle Particle;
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
            public int[] TriangleOrder;
            public long[] ArrayTriangleSortKey;
            public int[] SortedIndices;
            // Uniform texture lists use the UV timer; effect lists can carry baked scene-frame selections.
            public Texture2D[] TextureFrames;
            public float TextureFramesPerSecond;
            public int[] EffectDataTextureFrameIndices;
            public float EffectDataTextureFramesPerSecond;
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

        private sealed class MaterialColorTrack
        {
            public int AnimationIndex;
            public int MaterialIndex;
            public ICurveSampler<System.Numerics.Vector4> Sampler;
        }

        private sealed class RawOpacityTrack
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
            MeshDecoders = new Dictionary<int, IMeshDecoder<Material>>();
            BillboardNodes = new Dictionary<string, Node>();
            BillboardTracks = new Dictionary<string, BillboardTrack[]>();
            AnimationDurations = Array.Empty<float>();
            ListGltfUvAnimation = new List<GltfUvAnimation>();
            IsUVOnlyAnimation = Array.Empty<bool>();
            ImageTextures = Array.Empty<Texture2D>();
            BillboardModes = new Dictionary<string, string>(StringComparer.Ordinal);
            ListMaterialColorTrack = new List<MaterialColorTrack>();
            RawOpacityTracks = new Dictionary<int, RawOpacityTrack>();
            ListTranslucentPart = new List<AnimatedPart>();
            ListTranslucentClusterDepth = new List<TranslucentClusterDepth>();
            ListAdditivePart = new List<AnimatedPart>();
            ShadowTextureIndices = new HashSet<int>();
            ShadowDepthStencilStates = new Dictionary<int, DepthStencilState>();
            CurrentLighting = SceneLighting.Default;
            LightDirections = new Vector4[8];
            LightColors = new Vector3[8];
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

            if (string.Equals(Path.GetExtension(ModelPath), ".pefx", StringComparison.OrdinalIgnoreCase))
            {
                InitNative(GraphicsDevice, VisualEffectAnimation.FromFile(ModelPath));
                return;
            }

            GltfSceneData LoadedModel = new GltfSceneData(ModelPath, new GltfModelImportOptions());
            Init(GraphicsDevice, LoadedModel);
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
            Init(GraphicsDevice, new GltfSceneData(GLTFModel));
        }

        internal Animated3DModel(GraphicsDevice Device, ContentManager Content, VisualEffectAnimation Document, bool UseGpu = true)
            : this(Device, Content)
        {
            EnableGpu = UseGpu;
            InitNative(Device, Document);
        }

        private void InitNative(GraphicsDevice Device, VisualEffectAnimation Document)
        {
            Document.Model.Validate(Document);
            Definition = Document;
            IsEffectAsset = Definition.IsEffect;
            DefaultAnimationIndex = Definition.DefaultAnimationIndex;
            AnimationDurations = new float[Definition.Animations.Count];
            foreach (VisualEffectAnimation.EffectAnimation Clip in Definition.Animations)
            {
                string Name = Clip.Name;
                if (string.IsNullOrWhiteSpace(Name))
                {
                    Name = $"Animation {Clip.Index}";
                }
                ListAnimationName.Add(Name);
                AnimationDurations[Clip.Index] = Math.Max(Clip.Duration, 0.000001f);
            }

            Vector3 Minimum = new Vector3(float.MaxValue);
            Vector3 Maximum = new Vector3(float.MinValue);
            try
            {
                WhiteTexture = new Texture2D(Device, 1, 1);
                WhiteTexture.SetData(new Color[] { Color.White });
                PremultipliedTextures = !UsesStraightImages();
                ImageTextures = new Texture2D[Document.ImageBytes.Count];
                for (int I = 0; I < ImageTextures.Length; I++)
                {
                    string ImageName = Definition.Images[I].Name;
                    Texture2D Texture = LoadImage(Device, Document.ImageBytes[I], ImageName, PremultipliedTextures, out bool HasTransparency, out bool IsBlack);
                    ImageTextures[I] = Texture;
                    ListTexture.Add(new ModelTexture(I, ImageName, Texture, HasTransparency));
                    if (HasTransparency && IsBlack)
                    {
                        ShadowTextureIndices.Add(I);
                    }
                }

                ApplyEffectTracks(Device);
                EffectPlayback = new EffectModelPlayback(Document.Model, Definition);
                EffectPlayback.SetFrame(-1, 0, false, System.Numerics.Quaternion.Identity);
                Dictionary<EffectPrimitive, EffectPrimitiveDecoder> DicDecoder = new Dictionary<EffectPrimitive, EffectPrimitiveDecoder>();
                foreach (EffectModelPlayback.Drawable Drawable in EffectPlayback.ListDrawable)
                {
                    foreach (EffectPrimitive Primitive in Drawable.Mesh.Primitives)
                    {
                        if (Primitive.Indices.Length == 0)
                        {
                            continue;
                        }
                        if (!DicDecoder.TryGetValue(Primitive, out EffectPrimitiveDecoder Decoder))
                        {
                            Decoder = new EffectPrimitiveDecoder(Primitive);
                            DicDecoder.Add(Primitive, Decoder);
                        }
                        BuildEffectPart(Device, Drawable, Primitive, Decoder);
                    }
                }

                if (ListAnimatedPart.Count == 0)
                {
                    Minimum = -Vector3.One;
                    Maximum = Vector3.One;
                }
                else
                {
                    IncludeNativeEffectBounds(ref Minimum, ref Maximum);
                }
                Center = Minimum * 0.5f + Maximum * 0.5f;
                Radius = Math.Max(Vector3.Distance(Center, Maximum), 0.001f);
                Camera = new ModelPreviewCamera(Center, Radius);
                BuildGpuGeometry(Device);
                if (ListAnimationName.Count > 0)
                {
                    PlayAnimation(DefaultAnimationIndex);
                }
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        private bool UsesStraightImages()
        {
            foreach (VisualEffectAnimation.EffectMaterial Material in Definition.Materials)
            {
                if (Material.AlphaMode != VisualEffectAnimation.MaterialAlphaModes.OpaqueAndBlend)
                {
                    return true;
                }
            }
            return false;
        }

        private static Texture2D LoadImage(GraphicsDevice Device, byte[] ArrayImage, string Name, bool PremultiplyAlpha, out bool HasTransparency, out bool IsBlack)
        {
            GltfImage.ColorProcessings ColorProcessing = GltfImage.ColorProcessings.Straight;
            if (PremultiplyAlpha)
            {
                ColorProcessing = GltfImage.ColorProcessings.Premultiplied;
            }
            GltfImage Image = new GltfImage(Device, ArrayImage, Name, ColorProcessing);
            HasTransparency = Image.HasTransparency;
            IsBlack = Image.IsBlack;
            return Image.Texture;
        }

        private void IncludeNativeEffectBounds(ref Vector3 Minimum, ref Vector3 Maximum)
        {
            foreach (AnimatedPart Part in ListAnimatedPart)
            {
                foreach (VertexPositionColorTexture Vertex in Part.Vertices)
                {
                    Minimum = Vector3.Min(Minimum, Vertex.Position);
                    Maximum = Vector3.Max(Maximum, Vertex.Position);
                }
            }

            if (AnimationDurations.Length == 0 || DefaultAnimationIndex < 0)
            {
                return;
            }
            bool HasAnimatedBounds = EffectPlayback.HasBillboards;
            foreach (AnimatedPart Part in ListAnimatedPart)
            {
                HasAnimatedBounds |= Part.Particle != null || Part.Decoder.MorphTargetsCount > 0;
            }
            if (!HasAnimatedBounds)
            {
                return;
            }

            float Rate = Definition.FramesPerSecond;
            if (Rate <= 0)
            {
                Rate = 60;
            }
            int FrameCount = Math.Max(1, Convert.ToInt32(Math.Round(AnimationDurations[DefaultAnimationIndex] * Rate)));
            for (int F = 0; F < FrameCount; F++)
            {
                EffectPlayback.SetFrame(DefaultAnimationIndex, F / Rate, false, System.Numerics.Quaternion.Identity);
                foreach (AnimatedPart Part in ListAnimatedPart)
                {
                    Vector3 Origin = Vector3.Zero;
                    if (Part.EffectDrawable.HasBillboard)
                    {
                        Origin = ToXna(Part.EffectDrawable.BillboardOrigin);
                    }
                    foreach (int Vertex in Part.Indices)
                    {
                        Vector3 Position = ToXna(Part.Decoder.GetPosition(Vertex, Part.EffectDrawable.Transform));
                        if (Part.EffectDrawable.HasBillboard)
                        {
                            Vector3 Extent = new Vector3(Vector3.Distance(Origin, Position));
                            Minimum = Vector3.Min(Minimum, Origin - Extent);
                            Maximum = Vector3.Max(Maximum, Origin + Extent);
                        }
                        else
                        {
                            Minimum = Vector3.Min(Minimum, Position);
                            Maximum = Vector3.Max(Maximum, Position);
                        }
                    }
                }
            }
            EffectPlayback.SetFrame(DefaultAnimationIndex, 0, false, System.Numerics.Quaternion.Identity);
        }

        private void BuildEffectPart(GraphicsDevice Device, EffectModelPlayback.Drawable Drawable, EffectPrimitive Primitive, EffectPrimitiveDecoder Decoder)
        {
            AnimatedPart Part = new AnimatedPart
            {
                EffectDrawable = Drawable,
                Decoder = Decoder,
                Indices = Primitive.Indices,
                Vertices = new VertexPositionColorTexture[Primitive.Indices.Length],
                SourceColors = new System.Numerics.Vector4[Primitive.Indices.Length],
                MaterialIndex = Primitive.Material,
                MaterialColor = System.Numerics.Vector4.One,
                MaterialOpacity = 1,
                Emitter = Drawable.Emitter,
                Particle = Drawable.Particle,
                HasNormals = Decoder.HasNormals,
                DrawOrder = ListAnimatedPart.Count
            };
            int Image = -1;
            VisualEffectAnimation.EffectMaterial Material = Definition.FindMaterial(Primitive.Material);
            if (Material != null)
            {
                Image = Material.Image;
                Part.MaterialAlphaMode = Material.AlphaMode;
                Part.AlphaCutoff = Material.AlphaCutoff;
                Part.DoubleSided = Material.DoubleSided;
                Part.MaterialColor = Material.BaseColor;
                Part.MaterialOpacity = Material.Opacity;
                Part.RenderMode = Material.RenderMode;
                Part.IsAdditive = Material.RenderMode == RenderModeAdditive || Material.RenderMode == RenderModeAdditiveWithAlpha;
                Part.SelfIllumination = Math.Clamp(Material.SelfIllumination, 0, 1);
                RawOpacityTracks.TryGetValue(Primitive.Material, out Part.RawOpacity);
                if (Image >= 0)
                {
                    Part.SourceUV = new Vector2[Primitive.Indices.Length];
                    Part.UVOffset = Material.UvOffset;
                    Part.UVScale = Material.UvScale;
                    Part.UVRotation = Material.UvRotation;
                    Part.IsShadowDecal = Material.AlphaMode == VisualEffectAnimation.MaterialAlphaModes.OpaqueAndBlend && ShadowTextureIndices.Contains(Image);
                    if (Material.Playlist != null)
                    {
                        Part.TextureFrames = new Texture2D[Material.Playlist.Frames.Length];
                        for (int T = 0; T < Part.TextureFrames.Length; T++)
                        {
                            Part.TextureFrames[T] = ImageTextures[Material.Playlist.Frames[T]];
                        }
                        Part.TextureFramesPerSecond = Material.Playlist.FramesPerSecond;
                        Part.EffectDataTextureFrameIndices = Material.Playlist.SceneFrameIndices;
                        Part.EffectDataTextureFramesPerSecond = Material.Playlist.SceneFramesPerSecond;
                    }
                }
            }
            for (int I = 0; I < Part.Indices.Length; I++)
            {
                int Vertex = Part.Indices[I];
                Vector2 Uv = Vector2.Zero;
                if (Part.SourceUV != null)
                {
                    System.Numerics.Vector2 Coordinate = Decoder.GetTextureCoord(0, Vertex);
                    Uv = new Vector2(Coordinate.X, Coordinate.Y);
                    Part.SourceUV[I] = Uv;
                }
                Part.SourceColors[I] = Decoder.GetColor(0, Vertex);
                Part.Vertices[I] = new VertexPositionColorTexture(ToXna(Decoder.GetPosition(Vertex, Drawable.Transform)), Color.White, Uv);
            }
            bool HasTransparency = Image >= 0 && ListTexture[Image].HasTransparency;
            Part.IsTranslucent = Part.Emitter != null || Part.MaterialColor.W < 1 || IsBlended(Part.RenderMode, Part.MaterialOpacity, HasTransparency, Part.SourceColors);
            foreach (MaterialColorTrack Track in ListMaterialColorTrack)
            {
                if (Track.MaterialIndex == Part.MaterialIndex)
                {
                    Part.IsTranslucent = true;
                    break;
                }
            }

            Part.Part = new MeshPart { TriangleCount = Part.Indices.Length / 3, OwnsTexture = false };
            ListPart.Add(Part.Part);
            if (Image >= 0)
            {
                Part.Part.Texture = ImageTextures[Image];
            }
            Part.Buffer = new DynamicVertexBuffer(Device, typeof(VertexPositionColorTexture), Part.Vertices.Length, BufferUsage.WriteOnly);
            Part.Part.Vertices = Part.Buffer;
            ApplyLighting(Part, Drawable.Transform);
            if (Part.SourceUV != null)
            {
                ApplyUVTransform(Part);
            }
            if (Part.IsTranslucent || Part.MaterialAlphaMode != VisualEffectAnimation.MaterialAlphaModes.OpaqueAndBlend)
            {
                ComputeBounds(Part);
            }
            Part.Buffer.SetData(Part.Vertices);
            ListAnimatedPart.Add(Part);
        }

        private IGeometryTransform GetPartTransform(AnimatedPart Part)
        {
            if (Part.EffectDrawable != null)
            {
                return Part.EffectDrawable.Transform;
            }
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

        private void Init(GraphicsDevice GraphicsDevice, GltfSceneData ModelData)
        {
            ModelRoot GLTFModel = ModelData.Root;
            List<MeshPart> ListPartTemp = new List<MeshPart>();
            Vector3 MinimumPosition = new Vector3(float.MaxValue);
            Vector3 MaximumPosition = new Vector3(float.MinValue);

            try
            {
                WhiteTexture = new Texture2D(GraphicsDevice, 1, 1);
                WhiteTexture.SetData(new[] { Color.White });
                Definition = VisualEffectAnimation.FromModel(ModelData, Metadata);
                IsEffectAsset = Definition.IsEffect;

                // Particle playlists store one image slot per frame per card. Living Scroll repeats
                // ten pictures across 2257 slots; decoding every copy freezes the attack's first frame.
                PremultipliedTextures = !UsesStraightImages();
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
                        byte[] ArrayBytes = ActiveTexture.PrimaryImage.Content.Content.ToArray();
                        Texture2D LoadedTexture = LoadImage(GraphicsDevice, ArrayBytes, Definition.Images[ImageIndex].Name, PremultipliedTextures, out bool HasTransparency, out bool IsBlack);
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
                AnimatedScene = ModelData.CreateScene(EnableGpu);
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


                IncludeEffectAnimationBounds(GLTFModel, ref MinimumPosition, ref MaximumPosition);
                Center = MinimumPosition * 0.5f + MaximumPosition * 0.5f;
                float Radius = Vector3.Distance(Center, MaximumPosition);

                if (!FloatingPoint.IsFinite(Radius))
                {
                    throw new InvalidDataException("The model bounds exceed the preview's supported range.");
                }


                foreach (MeshPart ActivePart in ListPart)
                {
                    ActivePart.Dispose();
                }


                ListPart = ListPartTemp;
                this.Radius = Math.Max(Radius, 0.001f);
                Camera = new ModelPreviewCamera(Center, this.Radius);
                BuildGpuGeometry(GraphicsDevice);
                if (ListAnimationName.Count > 0)
                {
                    PlayAnimation(DefaultAnimationIndex);
                }
            }
            catch
            {
                ListPart = ListPartTemp;
                Dispose();
                throw;
            }
        }

        private void IncludeEffectAnimationBounds(ModelRoot Model, ref Vector3 Minimum, ref Vector3 Maximum)
        {
            System.Text.Json.Nodes.JsonObject Scene = Metadata.Effect(Model);
            if (Scene == null || Scene["particleCount"] == null)
            {
                return;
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
                return;
            }

            if (Scene["totalFrames"] is not System.Text.Json.Nodes.JsonValue FrameValue || !FrameValue.TryGetValue<int>(out int Frames) || Frames < 1
                || Scene["framesPerSecond"] is not System.Text.Json.Nodes.JsonValue RateValue || !RateValue.TryGetValue<float>(out float Rate) || !FloatingPoint.IsFinite(Rate) || Rate <= 0)
            {
                throw new InvalidDataException("effect particle metadata requires a valid frame count and rate.");
            }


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
                        System.Numerics.Vector3 Position = Part.Decoder.GetPosition(Index, Transform);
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

            ApplyAnimationFrame();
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

        public bool DrawsMaterial(int MaterialIndex)
        {
            foreach (AnimatedPart Part in ListAnimatedPart)
            {
                if (Part.MaterialIndex == MaterialIndex)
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

        public string DrawnTextureName(int MaterialIndex)
        {
            foreach (AnimatedPart Part in ListAnimatedPart)
            {
                if (Part.MaterialIndex == MaterialIndex && Part.Part != null && Part.Part.Texture != null)
                {
                    return Part.Part.Texture.Name;
                }
            }

            return null;
        }

        public Vector4 DrawnColor(int MaterialIndex)
        {
            foreach (AnimatedPart Part in ListAnimatedPart)
            {
                if (Part.MaterialIndex != MaterialIndex)
                {
                    continue;
                }

                System.Numerics.Vector4 Value = SampleMaterialColor(Part);
                return new Vector4(Value.X, Value.Y, Value.Z, Value.W);
            }

            return Vector4.One;
        }

        public Vector2 DrawnUv(int MaterialIndex)
        {
            if (TryGetAnimatedUVOffset(MaterialIndex, out Vector2 Offset))
            {
                return Offset;
            }

            foreach (AnimatedPart Part in ListAnimatedPart)
            {
                if (Part.MaterialIndex == MaterialIndex)
                {
                    return Part.UVOffset;
                }
            }

            return Vector2.Zero;
        }

        public float? DrawnRawOpacity(int MaterialIndex)
        {
            if (!RawOpacityTracks.TryGetValue(MaterialIndex, out RawOpacityTrack Track) || Track.AnimationIndex != SelectedAnimationIndex)
            {
                return null;
            }

            return Track.Sample((float)AnimationTime);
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

        public void SetAnimationSeconds(double Seconds, bool IncludeTextureClock = false)
        {
            if (!FloatingPoint.IsFinite(Seconds) || Seconds < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(Seconds));
            }

            if (IncludeTextureClock)
            {
                UVAnimationTime = Seconds;
                if (!IsEffectAsset)
                {
                    ApplyTextureFrames();
                }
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

            ApplyAnimationFrame();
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
            AnimationTime = 0;
            if (IsEffectAsset)
            {
                ApplyTextureFrames();
            }


            if (IsUVOnlyAnimation[Index])
            {
                UVAnimationTime = 0;
            }


            ApplyAnimationFrame();
        }

        public void RestartAnimation()
        {
            if (SelectedAnimationIndex >= 0)
            {
                AnimationTime = 0;
                UVAnimationTime = 0;
                ApplyTextureFrames();
                ApplyAnimationFrame();
            }
        }

        private void ApplyEffectTracks(GraphicsDevice Device)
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



        private System.Numerics.Vector4 SampleMaterialColor(AnimatedPart Part)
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

                return ApplyParticleOpacity(Part, Value);
            }

            System.Numerics.Vector4 Color = Part.MaterialColor;
            Color.W *= Part.MaterialOpacity;
            return ApplyParticleOpacity(Part, Color);
        }

        private System.Numerics.Vector4 ApplyParticleOpacity(AnimatedPart Part, System.Numerics.Vector4 Color)
        {
            if (Part.Emitter != null)
            {
                if (Part.Particle == null)
                {
                    Color.W = 0;
                }
                else
                {
                    Color.W *= Part.Emitter.GetOpacity(Part.Particle, (float)AnimationTime);
                }
            }

            return Color;
        }





        // Explicit continuous UV-only clips use their own timer. Ordinary material tracks follow the selected clip clock.
        private bool TryGetAnimatedUVOffset(int MaterialIndex, out Vector2 Offset)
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
                    return true;
                }
                if (AmbientOffset == null && IsUVOnly && Track.AccumulateLoops)
                {
                    AmbientOffset = Track.Sample(UVAnimationTime);
                }
            }
            Offset = AmbientOffset.GetValueOrDefault();
            return AmbientOffset.HasValue;
        }

        // Each completed loop adds the clip's end-start offset, so scrolling continues instead of
        // snapping back to the first key. The result is wrapped to [0, 1) to keep float precision.
        private void ApplyUVTransform(AnimatedPart Part)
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

        private void ApplyAnimationFrame(Matrix? BillboardView = null)
        {
            bool TimeChanged = AppliedAnimationIndex != SelectedAnimationIndex || AppliedAnimationTime != AnimationTime;
            bool FaceCamera = BillboardView.HasValue;
            TimeChanged |= !FaceCamera && AppliedBillboards;
            if (!TimeChanged && !FaceCamera)
            {
                return;
            }


            if (EffectPlayback != null)
            {
                System.Numerics.Quaternion Rotation = System.Numerics.Quaternion.Identity;
                if (FaceCamera && BillboardView.Value.Decompose(out _, out Quaternion ViewRotation, out _))
                {
                    Rotation = new System.Numerics.Quaternion(ViewRotation.X, ViewRotation.Y, ViewRotation.Z, ViewRotation.W);
                }

                EffectPlayback.SetFrame(SelectedAnimationIndex, (float)AnimationTime, FaceCamera, Rotation);
            }
            else
            {
                if (TimeChanged)
                {
                    AnimatedScene.Armature.SetAnimationFrame(SelectedAnimationIndex, (float)AnimationTime, false);
                }

                if (FaceCamera)
                {
                    ApplyBillboardPose(BillboardView.Value);
                }

                RefreshDrawableTransforms();
            }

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
            bool OnlyBillboards = !TimeChanged && BillboardView.HasValue;
            foreach (AnimatedPart Part in ListAnimatedPart)
            {
                if (OnlyBillboards && Part.BillboardRoot == null && (Part.EffectDrawable == null || !Part.EffectDrawable.HasBillboard))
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
                    System.Numerics.Vector3 Position = Part.Decoder.GetPosition(Part.Indices[V], Transform);
                    if (!FloatingPoint.IsFinite(Position.X) || !FloatingPoint.IsFinite(Position.Y) || !FloatingPoint.IsFinite(Position.Z))
                    {
                        throw new InvalidDataException("An animated vertex has a non-finite position.");
                    }

                    Part.Vertices[V].Position = new Vector3(Position.X, Position.Y, Position.Z);
                }

                ApplyLighting(Part, Transform);
                if (Part.IsTranslucent || Part.MaterialAlphaMode != VisualEffectAnimation.MaterialAlphaModes.OpaqueAndBlend)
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

                if (!MeshDecoders.TryGetValue(GltfMesh.LogicalIndex, out IMeshDecoder<Material> MeshDecoder))
                {
                    MeshDecoder = GltfMesh.Decode();
                    MeshDecoders.Add(GltfMesh.LogicalIndex, MeshDecoder);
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
                    IMeshPrimitiveDecoder<Material> Decoder = MeshDecoder.Primitives[PrimitiveIndex++];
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
                        AddVertex(VertexIndex, Decoder, Transform, ArrayVertexColor, System.Numerics.Vector4.One, ArrayUV, ArrayVertex, ArraySourceVertexColor, ref CurrentVertexID);
                    }

                    foreach (VertexPositionColorTexture ActiveVertex in ArrayVertex)
                    {
                        MinimumPosition = Vector3.Min(MinimumPosition, ActiveVertex.Position);
                        MaximumPosition = Vector3.Max(MaximumPosition, ActiveVertex.Position);
                    }


                    MeshPart NewMeshPart = new MeshPart { TriangleCount = ListVertexIndex.Count / 3, OwnsTexture = false };

                    ListPart.Add(NewMeshPart);
                    DynamicVertexBuffer VertexBuffer = new DynamicVertexBuffer(GraphicsDevice, typeof(VertexPositionColorTexture), ArrayVertex.Length, BufferUsage.WriteOnly);
                    NewMeshPart.Vertices = VertexBuffer;

                    NewMeshPart.Vertices.SetData(ArrayVertex);
                    int MaterialIndex = -1;
                    RawOpacityTrack MaterialRawOpacity = null;
                    bool HasAnimatedColor = false;
                    if (ActiveMeshPrimitive.Material != null)
                    {
                        MaterialIndex = ActiveMeshPrimitive.Material.LogicalIndex;
                        RawOpacityTracks.TryGetValue(MaterialIndex, out MaterialRawOpacity);
                        foreach (MaterialColorTrack ColorTrack in ListMaterialColorTrack)
                        {
                            if (ColorTrack.MaterialIndex == MaterialIndex)
                            {
                                HasAnimatedColor = true;
                                break;
                            }
                        }
                    }
                    System.Nullable<bool> TextureHasTransparency = null;
                    if (MaterialTexture != null)
                    {
                        TextureHasTransparency = ListTexture[MaterialTexture.LogicalIndex].HasTransparency;
                    }
                    AnimatedPart NewAnimatedPart = new AnimatedPart
                    {
                        Part = NewMeshPart,
                        Buffer = VertexBuffer,
                        Drawable = Drawable.Template,
                        BillboardRoot = BillboardRoot,
                        Decoder = Decoder,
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
                        IsTranslucent = HasAnimatedColor || ColorMultiplier.W < 1 || IsBlended(RenderMode, MaterialOpacity, TextureHasTransparency, ArraySourceVertexColor)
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
                    ApplyLighting(NewAnimatedPart, Transform);
                    VertexBuffer.SetData(ArrayVertex);
                    if (NewAnimatedPart.IsTranslucent || NewAnimatedPart.MaterialAlphaMode != VisualEffectAnimation.MaterialAlphaModes.OpaqueAndBlend)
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

                        ApplyUVTransform(NewAnimatedPart);
                        VertexBuffer.SetData(ArrayVertex);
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

        private static void AddVertex(int VertexIndex, IMeshPrimitiveDecoder Decoder, IGeometryTransform Transform, SharpGLTF.Memory.IAccessorArray<System.Numerics.Vector4> ArrayVertexColor,
            System.Numerics.Vector4 ColorMultiplier, SharpGLTF.Memory.IAccessorArray<System.Numerics.Vector2> ArrayUV, VertexPositionColorTexture[] ArrayVertex,
            System.Numerics.Vector4[] ArraySourceVertexColor, ref int CurrentVertexID)
        {
            System.Numerics.Vector3 VertexPosition = Decoder.GetPosition(VertexIndex, Transform);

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

        // Normals follow skinning and morphing, so this runs again for every animation frame.
        private void ApplyLighting(AnimatedPart Part, IGeometryTransform Transform)
        {
            System.Numerics.Vector4 MaterialColor = SampleMaterialColor(Part);
            if (Part.RawOpacity != null)
            {
                MaterialColor.W = 1;
            }

            for (int V = 0; V < Part.Vertices.Length; V++)
            {
                System.Numerics.Vector4 Source = Part.SourceColors[V] * MaterialColor;

                Vector3 VertexColor = new Vector3(Source.X, Source.Y, Source.Z);

                if (Part.HasNormals && CurrentLighting.Enabled && Part.SelfIllumination < 1)
                {
                    System.Numerics.Vector3 Normal = Part.Decoder.GetNormal(Part.Indices[V], Transform);

                    Vector3 WorldNormal;
                    if (FloatingPoint.IsFinite(Normal.X) && FloatingPoint.IsFinite(Normal.Y) && FloatingPoint.IsFinite(Normal.Z))
                    {
                        WorldNormal = new Vector3(Normal.X, Normal.Y, Normal.Z);
                    }
                    else
                    {
                        WorldNormal = Vector3.Zero;
                    }

                    bool TwoSidedLight = Part.IsTranslucent || Part.IsAdditive;
                    if (Part.MaterialAlphaMode != VisualEffectAnimation.MaterialAlphaModes.OpaqueAndBlend)
                    {
                        TwoSidedLight = Part.DoubleSided;
                    }
                    VertexColor = CurrentLighting.Apply(VertexColor, WorldNormal, Part.SelfIllumination, TwoSidedLight);
                }

                VertexColor = Vector3.Clamp(VertexColor, Vector3.Zero, Vector3.One);
                if (Part.RawOpacity != null || Part.MaterialAlphaMode != VisualEffectAnimation.MaterialAlphaModes.OpaqueAndBlend)
                {
                    Part.Vertices[V].Color = new Color(VertexColor.X, VertexColor.Y, VertexColor.Z, Source.W);
                    continue;
                }

                if (!Part.IsTranslucent)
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
        private static bool IsBlended(int Mode, float Opacity, bool? TextureHasTransparency, System.Numerics.Vector4[] VertexColors)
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

        private static void ComputeBounds(AnimatedPart Part)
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
            if (!FloatingPoint.IsFinite(Opacity) || Opacity < 0 || Opacity > 1)
            {
                throw new ArgumentOutOfRangeException(nameof(Opacity));
            }

            if (Opacity == 0)
            {
                return;
            }

            if (GraphicsDevice == null || ModelEffect == null || Disposed || ListPart.Count == 0)
            {
                return;
            }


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
            SamplerState PreviousVertexSampler1;
            if (GpuDraw)
            {
                PreviousVertexSampler1 = GraphicsDevice.VertexSamplerStates[1];
            }
            else
            {
                PreviousVertexSampler1 = null;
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
            Microsoft.Xna.Framework.Graphics.Texture PreviousVertexTexture1;
            if (GpuDraw)
            {
                PreviousVertexTexture1 = GraphicsDevice.VertexTextures[1];
            }
            else
            {
                PreviousVertexTexture1 = null;
            }
            try
            {
                Matrix ModelView = World * View;
                if (UsesGpuMesh)
                {
                    GpuWorldViewProjection = ModelView * Projection;
                    UpdateGpuLighting();
                }
                if (BillboardNodes.Count > 0 || EffectPlayback != null && EffectPlayback.HasBillboards)
                {
                    ApplyAnimationFrame(ModelView);
                }

                ModelEffect.World = World;
                ModelEffect.View = View;
                ModelEffect.Projection = Projection;
                ModelEffect.VertexColorEnabled = true;
                ModelEffect.DiffuseColor = Vector3.One;
                ModelEffect.Alpha = Opacity;
                ModelEffect.ReferenceAlpha = 255;

                GraphicsDevice.SamplerStates[0] = SamplerState.LinearWrap;

                GraphicsDevice.BlendState = BlendState.Opaque;
                GraphicsDevice.DepthStencilState = DepthStencilState.Default;
                ModelEffect.AlphaFunction = CompareFunction.Equal;
                ListTranslucentPart.Clear();
                ListAdditivePart.Clear();
                foreach (AnimatedPart Binding in ListAnimatedPart)
                {
                    IGeometryTransform Transform = GetPartTransform(Binding);
                    if (Transform == null || !Transform.Visible)
                    {
                        continue;
                    }

                    if (Binding.MaterialAlphaMode != VisualEffectAnimation.MaterialAlphaModes.OpaqueAndBlend)
                    {
                        if (Binding.MaterialAlphaMode == VisualEffectAnimation.MaterialAlphaModes.Blend || Opacity < 1)
                        {
                            ListTranslucentPart.Add(Binding);
                        }
                        else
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

                    if (Opacity == 1)
                    {
                        DrawPart(GraphicsDevice, ModelEffect, Binding);
                    }

                    if (Binding.IsTranslucent || Opacity < 1)
                    {
                        ListTranslucentPart.Add(Binding);
                    }
                }


                GraphicsDevice.DepthStencilState = DepthStencilState.DepthRead;
                if (ListTranslucentPart.Count > 0)
                {
                    SortTranslucentParts(ModelView);
                    GraphicsDevice.BlendState = BlendState.AlphaBlend;
                    if (Opacity < 1)
                    {
                        ModelEffect.AlphaFunction = CompareFunction.Always;
                    }
                    else
                    {
                        ModelEffect.AlphaFunction = CompareFunction.Less;
                    }
                    foreach (AnimatedPart Binding in ListTranslucentPart)
                    {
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


                if (ListAdditivePart.Count == 0)
                {
                    return;
                }

                // Addition is order independent, so no sorting is needed.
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

                GraphicsDevice.BlendState = AdditivePremultiplied;
                ModelEffect.AlphaFunction = CompareFunction.Always;
                foreach (AnimatedPart Binding in ListAdditivePart)
                {
                    DrawPart(GraphicsDevice, ModelEffect, Binding);
                }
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
                    GraphicsDevice.VertexSamplerStates[1] = PreviousVertexSampler1;
                    GraphicsDevice.VertexTextures[0] = PreviousVertexTexture0;
                    GraphicsDevice.VertexTextures[1] = PreviousVertexTexture1;
                }
            }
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

        private void DrawPart(GraphicsDevice GraphicsDevice, AlphaTestEffect ModelEffect, AnimatedPart Binding)
        {
            if (UsesGpuMesh)
            {
                DrawGpuPart(GraphicsDevice, ModelEffect, Binding, false);
                return;
            }
            SetCull(GraphicsDevice, Binding, ModelEffect);
            MeshPart ActivePart = Binding.Part;
            Texture2D PartTexture = ActivePart.Texture;
            if (PartTexture == null)
            {
                PartTexture = WhiteTexture;
            }
            ModelEffect.Texture = PartTexture;
            GraphicsDevice.SetVertexBuffer(ActivePart.Vertices);

            foreach (EffectPass ActivePass in PreparePartEffect(ModelEffect, Binding).CurrentTechnique.Passes)
            {
                ActivePass.Apply();
                GraphicsDevice.DrawPrimitives(Microsoft.Xna.Framework.Graphics.PrimitiveType.TriangleList, 0, ActivePart.TriangleCount);
            }
        }

        private Effect PreparePartEffect(AlphaTestEffect ModelEffect, AnimatedPart Binding)
        {
            if (Binding.RawOpacity == null && Binding.MaterialAlphaMode == VisualEffectAnimation.MaterialAlphaModes.OpaqueAndBlend && PremultipliedTextures)
            {
                return ModelEffect;
            }

            if (MaterialEffect == null)
            {
                MaterialEffect = Content.Load<Effect>("Shaders/RawOpacity").Clone();
            }
            MaterialEffect.Parameters["MaterialAlphaMode"].SetValue(Convert.ToInt32(Binding.MaterialAlphaMode));
            MaterialEffect.Parameters["AlphaCutoff"].SetValue(Binding.AlphaCutoff);
            MaterialEffect.Parameters["GlobalOpacity"].SetValue(ModelEffect.Alpha);
            MaterialEffect.Parameters["TexturePremultiplied"].SetValue(Convert.ToSingle(PremultipliedTextures));
            MaterialEffect.Parameters["VertexPremultiplied"].SetValue(Convert.ToSingle(Binding.RawOpacity == null && Binding.MaterialAlphaMode == VisualEffectAnimation.MaterialAlphaModes.OpaqueAndBlend));
            MaterialEffect.Parameters["WorldViewProjection"].SetValue(ModelEffect.World * ModelEffect.View * ModelEffect.Projection);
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
            Texture2D ModelTexture = Binding.Part.Texture;
            if (ModelTexture == null)
            {
                ModelTexture = WhiteTexture;
            }
            MaterialEffect.Parameters["ModelTexture"].SetValue(ModelTexture);
            return MaterialEffect;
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


            if (Binding.TriangleOrder == null)
            {
                Binding.TriangleOrder = new int[TriangleCount];
                Binding.ArrayTriangleSortKey = new long[TriangleCount];
                Binding.SortedIndices = new int[TriangleCount * 3];
            }

            VertexPositionColorTexture[] ArrayVertices = Binding.Vertices;
            for (int T = 0; T < TriangleCount; T++)
            {
                int First = T * 3;
                Vector3 Center = ArrayVertices[First].Position + ArrayVertices[First + 1].Position + ArrayVertices[First + 2].Position;
                Binding.TriangleOrder[T] = T;
                float Depth = Center.X * View.M13 + Center.Y * View.M23 + Center.Z * View.M33;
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
            Array.Sort(Binding.ArrayTriangleSortKey, Binding.TriangleOrder);
            for (int T = 0; T < TriangleCount; T++)
            {
                int First = Binding.TriangleOrder[T] * 3;
                Binding.SortedIndices[T * 3] = First;
                Binding.SortedIndices[T * 3 + 1] = First + 1;
                Binding.SortedIndices[T * 3 + 2] = First + 2;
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
                GraphicsDevice.Indices = null;
                return;
            }

            Texture2D PartTexture = ActivePart.Texture;
            if (PartTexture == null)
            {
                PartTexture = WhiteTexture;
            }
            ModelEffect.Texture = PartTexture;
            GraphicsDevice.SetVertexBuffer(ActivePart.Vertices);
            GraphicsDevice.Indices = ActivePart.Indices;
            foreach (EffectPass ActivePass in PreparePartEffect(ModelEffect, Binding).CurrentTechnique.Passes)
            {
                ActivePass.Apply();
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
            ShadowTextureIndices.Clear();
            ListAnimationName.Clear();
            ListAnimatedPart.Clear();
            DrawableTransforms.Clear();
            MeshDecoders.Clear();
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
            EffectPlayback = null;
            SelectedAnimationIndex = -1;
        }
    }
}
