using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Graphics.PackedVector;
using SharpGLTF.Animations;
#if !WINDOWS_UAP
using ProjectEternity.Core.Graphics.Importing;
#endif
using SharpGLTF.Runtime;
using SharpGLTF.Schema2;
using SharpGLTF.Transforms;

namespace ProjectEternity.Core.Graphics
{
    public struct ModelLight
    {
        public Vector3 Ambient;
        public Vector4 Direction;
        public Vector3 Color;
        public Vector3 FillDirection;
        public Vector3 FillColor;
        public Vector3 SecondFillDirection;
        public Vector3 SecondFillColor;
        public Vector3 Emissive;
        public bool UseWorldNormals;

        /// <summary>Neutral lighting for models that do not request an application lighting profile.</summary>
        public static ModelLight Unlit => new ModelLight { Ambient = Vector3.One };

        public void SetEffectLighting(BasicEffect Effect)
        {
            Effect.AmbientLightColor = Ambient;
            Effect.EmissiveColor = Emissive;
            Effect.DirectionalLight0.Enabled = Color != Vector3.Zero;
            Effect.DirectionalLight0.Direction = new Vector3(-Direction.X, -Direction.Y, -Direction.Z);
            Effect.DirectionalLight0.DiffuseColor = Color;
            Effect.DirectionalLight0.SpecularColor = Vector3.Zero;
            Effect.DirectionalLight1.Enabled = FillColor != Vector3.Zero;
            Effect.DirectionalLight1.Direction = -FillDirection;
            Effect.DirectionalLight1.DiffuseColor = FillColor;
            Effect.DirectionalLight1.SpecularColor = Vector3.Zero;
            Effect.DirectionalLight2.Enabled = SecondFillColor != Vector3.Zero;
            Effect.DirectionalLight2.Direction = -SecondFillDirection;
            Effect.DirectionalLight2.DiffuseColor = SecondFillColor;
            Effect.DirectionalLight2.SpecularColor = Vector3.Zero;
        }



    }

    /// <summary>
    /// Loads one glTF or GLB, including every animation clip in that file.
    /// Source-specific preparation is opt-in through GltfModelImportOptions.
    /// Coordinates and poses are preserved as authored unless an explicit import option requests conversion.
    /// A UVScroll clip offsets base-color UVs while a body clip plays.
    /// </summary>
    public class GltfModel : IDisposable
    {

        public const int AutomaticLod = -2;
        // An animated prop is bounded by its poses at this many points of each clip, then grown by AnimatedBoundsMargin of its size on
        // each side for what moves between two points.
        private const int AnimatedBoundsSamples = 16;
        private const float AnimatedBoundsMargin = 0.25f;

        protected readonly bool UndoReflectZ;
        private readonly bool Lamp;
        private readonly bool KeepMeshVertices;
        private readonly GltfImage.ColorProcessings ColorProcessing;
        private readonly float AlphaCoverageReference;
        private readonly bool LoadNormalMaps;
        protected readonly Matrix ReflectZ;
        protected readonly SceneInstance Scene;
        private readonly float[] Durations;
        protected readonly List<DrawableGroup> Groups;
        private int LightmapTriangleCount;
        private readonly List<DrawableGroup> ListLowerDetails;
        public readonly ContentManager ModelContent;
        public readonly GraphicsDevice GraphicsDevice;
        private readonly List<Texture2D> OwnedTextures;
        private readonly GltfImageCache SharedImages;
        private readonly Dictionary<Texture2D, bool> TextureHasHoles;
        private readonly Dictionary<Texture2D, bool> DicTextureIsBlack;
        private readonly BlendState MaterialBlend;
        protected Texture2D WhiteTexture;
        // One copy of the bone shader for all the parts that draw with it. Each draw sets the part's texture and emission.
        private SkinnedBoneEffect SharedBoneEffect;
        private bool HasSkin;
        private bool CheckedPlacedBounds;
        private bool HasPlacedBounds;
        private Vector3 PlacedCenter;
        private Vector3 PlacedExtent;
        protected bool HasMorphs;
        private bool MorphsDirty;
        private bool HasPoseCorrectives;
        private readonly List<GltfUvAnimation> UvTracks;
        private readonly List<GltfColorAnimation> ListMaterialColorAnimation;
        private readonly bool[] IsUvOnly;
        private int ActiveAnimationIndex = -1;
        private double AnimationTime;
        private double UvAnimationTime;
        protected bool IsDisposed;

        readonly string LightingEffectAsset;

        public bool ReverseCulling;

        // Opaque texels write depth. Softer texels blend afterwards. The lamp matches the character screen.
        public bool CharacterDraw;

        public bool BothSides;

        public ModelLight Light;

        // A color the next draws multiply the surface by, such as a paint chosen for one placed piece. White leaves the model as
        // authored. Models are shared, so the caller sets it before its draw and sets it back after.
        public Vector3 Tint;

        public GltfModel(GraphicsDevice Device, ContentManager Content, string FilePath)
            : this(Device, Content, FilePath, new GltfModelImportOptions())
        {
        }

        // Retains the explicit coordinate-conversion overload; it performs no rig heuristics.
        public GltfModel(GraphicsDevice Device, ContentManager Content, string FilePath, bool UndoReflectZ)
            : this(Device, Content, FilePath, new GltfModelImportOptions { ReflectZ = UndoReflectZ })
        {
        }

        public GltfModel(GraphicsDevice Device, ContentManager Content, string FilePath, GltfModelImportOptions Options)
        {
            ModelContent = Content;
            Light = ModelLight.Unlit;
            Tint = Vector3.One;
            GraphicsDevice = Device;
            Groups = new List<DrawableGroup>();
            ListLowerDetails = new List<DrawableGroup>();
            OwnedTextures = new List<Texture2D>();
            TextureHasHoles = new Dictionary<Texture2D, bool>();
            DicTextureIsBlack = new Dictionary<Texture2D, bool>();
            MaterialBlend = new BlendState
            {
                ColorSourceBlend = Microsoft.Xna.Framework.Graphics.Blend.SourceAlpha,
                ColorDestinationBlend = Microsoft.Xna.Framework.Graphics.Blend.InverseSourceAlpha,
                AlphaSourceBlend = Microsoft.Xna.Framework.Graphics.Blend.One,
                AlphaDestinationBlend = Microsoft.Xna.Framework.Graphics.Blend.InverseSourceAlpha,
            };
            UvTracks = new List<GltfUvAnimation>();
            ListMaterialColorAnimation = new List<GltfColorAnimation>();
            IsUvOnly = Array.Empty<bool>();
            if (Device == null)
            {
                throw new ArgumentNullException(nameof(Device));
            }

            if (string.IsNullOrWhiteSpace(FilePath))
            {
                throw new ArgumentNullException(nameof(FilePath));
            }

            if (Options == null)
            {
                Options = new GltfModelImportOptions();
            }
            UndoReflectZ = Options.ReflectZ;
            Lamp = Options.UseRigidLighting;
            KeepMeshVertices = Options.KeepMeshVertices;
            ColorProcessing = Options.ColorProcessing;
            AlphaCoverageReference = Options.AlphaCoverageReference;
            LoadNormalMaps = Options.LoadNormalMaps;
            SharedImages = Options.SharedImages;
            LightingEffectAsset = Options.SkinnedEffectAsset;
            if (LightingEffectAsset == null)
            {
                LightingEffectAsset = "Shaders/SkinnedBones";
            }
            ReflectZ = Options.ReflectZ ? Matrix.CreateScale(1f, 1f, -1f) : Matrix.Identity;

            GltfSceneData ModelData;
            if (Options.PreparedModel == null)
            {
                ModelData = new GltfSceneData(FilePath, Options);
            }
            else
            {
                ModelData = Options.PreparedModel.Scene;
            }
            ModelRoot Root = ModelData.Root;
            Durations = ModelData.ArrayAnimationDuration;
            AnimationNames = ModelData.ListAnimationName;
            IsUvOnly = ModelData.ArrayUvOnlyAnimation;
            LoadGltfMaterialAnimations(ModelData);
            if (Options.PreparedModel == null)
            {
                Scene = ModelData.CreateScene(true);
            }
            else
            {
                Scene = Options.PreparedModel.IsolatedSceneTemplate.CreateInstance();
            }
#if !WINDOWS_UAP
            if (Options.DeferredMixamoClips != null && Options.DeferredMixamoClips.Count > 0)
            {
                List<string> Names = new List<string>(AnimationNames);
                MixamoPlayback.Attach(Scene.Armature, FilePath, Root, Options.DeferredMixamoClips, Names);
                AnimationNames = Names;
            }
#endif
            try
            {
                WhiteTexture = new Texture2D(Device, 1, 1);
                OwnedTextures.Add(WhiteTexture);
                WhiteTexture.SetData(new[] { Color.White });

                Dictionary<int, Texture2D> DicTextures = new Dictionary<int, Texture2D>();
                foreach (DrawableInstance Drawable in Scene)
                {
                    if (Drawable.Transform is SkinnedTransform)
                    {
                        HasSkin = true;
                        break;
                    }
                }

                foreach (DrawableInstance Drawable in Scene)
                {
                    if (Drawable.InstanceCount != 1)
                    {
                        throw new NotSupportedException("Instanced glTF meshes are not loaded.");
                    }

                    bool Skinned = Drawable.Transform is SkinnedTransform;
                    if (!Skinned && !(Drawable.Transform is RigidTransform))
                    {
                        throw new NotSupportedException("The glTF transform " + Drawable.Transform.GetType().Name + " is not loaded.");
                    }

                    DrawableGroup Group = new DrawableGroup();
                    Group.Skinned = Skinned;

                    Mesh SourceMesh = Root.LogicalMeshes[Drawable.Template.LogicalMeshIndex];
                    if (SourceMesh.Extras != null && SourceMesh.Extras["poseCorrectives"] != null)
                    {
                        Group.Correctives = new JointPoseCorrectives(SourceMesh, Scene.Armature, SourceMesh.Primitives[0].MorphTargetsCount);
                        HasPoseCorrectives = true;
                    }
                    Groups.Add(Group);
                    foreach (MeshPrimitive Primitive in SourceMesh.Primitives)
                    {
                        CreatePart(Device, Primitive, Skinned, DicTextures, Group, ModelData.GetMesh(Primitive), ModelData.GetMaterial(Primitive.Material), Options.PreparedModel);
                    }

                    GltfAuthoredLod Detail = null;
                    if (!Skinned && ModelData.DicAuthoredLods.Count > 0)
                    {
                        Detail = GetAuthoredDetail(ModelData, Drawable);
                    }
                    if (Detail != null)
                    {
                        AddAuthoredDetails(Device, ModelData, DicTextures, Group, Detail, Options.PreparedModel);
                    }
                }
                NumberLightmapTriangles();
                if (Durations.Length > 0)
                {
                    int DefaultClip = 0;
                    for (int I = 0; I < IsUvOnly.Length; I++)
                    {
                        if (!IsUvOnly[I])
                        {
                            DefaultClip = I;
                            break;
                        }
                    }

                    PlayAnimation(AnimationNames[DefaultClip]);
                }
                else if (HasMorphs)
                {
                    MorphsDirty = true;
                    PoseCorrectives();
                }
            }
            catch
            {
                Dispose();
                throw;
            }
        }



        public IReadOnlyList<string> AnimationNames { get; }

        public string ActiveAnimationName
        {
            get
            {
                if (ActiveAnimationIndex < 0)
                {
                    return null;
                }

                return AnimationNames[ActiveAnimationIndex];
            }
        }

        public double AnimationSeconds
        {
            get
            {
                return AnimationTime;
            }
        }

        public ArmatureInstance Armature
        {
            get
            {
                if (IsDisposed)
                {
                    return null;
                }

                return Scene.Armature;
            }
        }

        public void CopySurfaceTriangles(List<Vector3> ListTriangles, Matrix World, BoundingBox Bounds)
        {
            ListTriangles.Clear();
            PoseCorrectives();
            int G = 0;
            foreach (DrawableInstance Drawable in Scene)
            {
                DrawableGroup Group = Groups[G];
                G++;
                if (!Drawable.Transform.Visible)
                {
                    continue;
                }
                foreach (MeshPart Part in Group.Parts)
                {
                    CopyPartSurfaceTriangles(ListTriangles, Part, Drawable.Transform, World, Bounds);
                }
            }
        }

        protected void CopyPartSurfaceTriangles(List<Vector3> ListTriangles, MeshPart Part, IGeometryTransform Transform, Matrix World, BoundingBox Bounds)
        {
            Matrix SurfaceWorld = ReflectZ * World;
            if (Transform is SkinnedTransform && Part.ShadowVertices != null)
            {
                Matrix[] ArrayPalette = BonePalette(Part, ((SkinnedTransform)Transform).SkinMatrices);
                PoseShadow(Part, ArrayPalette);
                for (int S = 0; S + 2 < Part.ShadowIndices.Length; S += 3)
                {
                    Vector3 First = Vector3.Transform(Part.ShadowScratch[Part.ShadowIndices[S]].Position, SurfaceWorld);
                    Vector3 Second = Vector3.Transform(Part.ShadowScratch[Part.ShadowIndices[S + 1]].Position, SurfaceWorld);
                    Vector3 Third = Vector3.Transform(Part.ShadowScratch[Part.ShadowIndices[S + 2]].Position, SurfaceWorld);
                    BoundingBox TriangleBounds = new BoundingBox(Vector3.Min(First, Vector3.Min(Second, Third)), Vector3.Max(First, Vector3.Max(Second, Third)));
                    if (Bounds.Intersects(TriangleBounds))
                    {
                        ListTriangles.Add(First);
                        ListTriangles.Add(Second);
                        ListTriangles.Add(Third);
                    }
                }
            }
            else if (Part.BindPositions != null && Transform is RigidTransform)
            {
                Matrix MeshWorld = ToXna(((RigidTransform)Transform).WorldMatrix) * SurfaceWorld;
                for (int S = 0; S + 2 < Part.ShadowIndices.Length; S += 3)
                {
                    Vector3 First = Vector3.Transform(Part.BindPositions[Part.ShadowIndices[S]], MeshWorld);
                    Vector3 Second = Vector3.Transform(Part.BindPositions[Part.ShadowIndices[S + 1]], MeshWorld);
                    Vector3 Third = Vector3.Transform(Part.BindPositions[Part.ShadowIndices[S + 2]], MeshWorld);
                    BoundingBox TriangleBounds = new BoundingBox(Vector3.Min(First, Vector3.Min(Second, Third)), Vector3.Max(First, Vector3.Max(Second, Third)));
                    if (Bounds.Intersects(TriangleBounds))
                    {
                        ListTriangles.Add(First);
                        ListTriangles.Add(Second);
                        ListTriangles.Add(Third);
                    }
                }
            }
        }

        public bool IsLooping { get; set; } = true;

        public double AnimationDuration(string Name)
        {
            for (int A = 0; A < AnimationNames.Count; A++)
            {
                if (AnimationNames[A] == Name)
                {
                    return TrackDuration(A);
                }
            }

            throw new ArgumentException("The glTF file has no animation named \"" + Name + "\".", nameof(Name));
        }

#if !WINDOWS_UAP
        // Starts reading the named clip in the background, for a use known before its first pose. A name the body lacks is left alone.
        public void PrepareAnimation(string Name)
        {
            for (int A = 0; A < AnimationNames.Count; A++)
            {
                if (AnimationNames[A] == Name)
                {
                    MixamoPlayback.Prepare(Scene.Armature, A);
                    return;
                }
            }
        }

        // True when the named clip poses without waiting for a worker. A name the body lacks has nothing to wait for.
        public bool HasReadAnimation(string Name)
        {
            for (int A = 0; A < AnimationNames.Count; A++)
            {
                if (AnimationNames[A] == Name)
                {
                    return MixamoPlayback.HasRead(Scene.Armature, A);
                }
            }
            return true;
        }
#endif

        private float TrackDuration(int Track)
        {
#if WINDOWS_UAP
            return Durations[Track];
#else
            if (Track < Durations.Length)
            {
                return Durations[Track];
            }
            return MixamoPlayback.Duration(Scene.Armature, Track);
#endif
        }

        public void LightBothFaces()
        {
            foreach (DrawableGroup Group in Groups)
            {
                foreach (MeshPart Part in Group.Parts)
                {
                    Part.LitFromBothSides = true;
                }
            }
        }

        public void Glow(float Amount)
        {
            foreach (DrawableGroup Group in Groups)
            {
                foreach (MeshPart Part in Group.Parts)
                {
                    Part.SelfIllumination = Amount;
                }
            }
        }

        public void PlayAnimation(int Index)
        {
            if (Index < 0 || Index >= AnimationNames.Count || Index == ActiveAnimationIndex)
            {
                return;
            }

            PlayAnimation(AnimationNames[Index]);
        }

        public void PlayAnimation(string Name)
        {
            if (Name == null)
            {
                throw new ArgumentNullException(nameof(Name));
            }

            for (int A = 0; A < AnimationNames.Count; A++)
            {
                if (AnimationNames[A] == Name)
                {
                    ActiveAnimationIndex = A;
                    AnimationTime = 0;
                    if (A < IsUvOnly.Length && IsUvOnly[A])
                    {
                        UvAnimationTime = 0;
                    }

                    ApplyFrame();
                    return;
                }
            }

            throw new ArgumentException("The glTF file has no animation named \"" + Name + "\".", nameof(Name));
        }

        public void Update(GameTime GameTime)
        {
            if (IsDisposed)
            {
                return;
            }

            // Explicit continuous UV tracks have an independent clock; ordinary tracks use AnimationTime.
            UvAnimationTime += GameTime.ElapsedGameTime.TotalSeconds;
            if (ActiveAnimationIndex < 0)
            {
                return;
            }

            float Duration = TrackDuration(ActiveAnimationIndex);
            if (Duration > 0f)
            {
                AnimationTime += GameTime.ElapsedGameTime.TotalSeconds;
                if (AnimationTime >= Duration)
                {
                    if (IsLooping)
                    {
                        AnimationTime %= Duration;
                    }
                    else
                    {
                        AnimationTime = Duration;
                    }
                }
            }

            ApplyFrame();
        }

        public void SetAnimationSeconds(double Seconds)
        {
            if (double.IsNaN(Seconds) || double.IsInfinity(Seconds) || Seconds < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(Seconds));
            }

            if (IsDisposed || ActiveAnimationIndex < 0)
            {
                throw new InvalidOperationException("An active animation is required.");
            }

            AnimationTime = Math.Min(Seconds, TrackDuration(ActiveAnimationIndex));
            UvAnimationTime = AnimationTime;
            ApplyFrame(true);
        }

        // Placed props are bounded by their authored node pose, or by every pose their clips reach when they animate. Skinned and morphing
        // props have no bounds and always draw.
        public bool IsPlacedModelVisible(BoundingFrustum Frustum, Matrix World)
        {
            if (!CheckedPlacedBounds)
            {
                CheckedPlacedBounds = true;
                if (!HasSkin && !HasMorphs)
                {
                    CopyPlacedBounds();
                }
            }
            if (!HasPlacedBounds)
            {
                return true;
            }

            Vector3 Center = Vector3.Transform(PlacedCenter, World);
            Vector3 Extent = new Vector3(
                Math.Abs(World.M11) * PlacedExtent.X + Math.Abs(World.M21) * PlacedExtent.Y + Math.Abs(World.M31) * PlacedExtent.Z,
                Math.Abs(World.M12) * PlacedExtent.X + Math.Abs(World.M22) * PlacedExtent.Y + Math.Abs(World.M32) * PlacedExtent.Z,
                Math.Abs(World.M13) * PlacedExtent.X + Math.Abs(World.M23) * PlacedExtent.Y + Math.Abs(World.M33) * PlacedExtent.Z);
            return Frustum.Intersects(new BoundingBox(Center - Extent, Center + Extent));
        }

        private void CopyPlacedBounds()
        {
            Vector3 Minimum;
            Vector3 Maximum;
            if (!GetBindBounds(out Minimum, out Maximum))
            {
                return;
            }

            if (Durations.Length > 0)
            {
                for (int A = 0; A < Durations.Length; A++)
                {
                    for (int S = 0; S <= AnimatedBoundsSamples; S++)
                    {
                        Scene.Armature.SetAnimationFrame(A, Durations[A] * S / AnimatedBoundsSamples, false);
                        Vector3 PoseMinimum;
                        Vector3 PoseMaximum;
                        if (GetBindBounds(out PoseMinimum, out PoseMaximum))
                        {
                            Minimum = Vector3.Min(Minimum, PoseMinimum);
                            Maximum = Vector3.Max(Maximum, PoseMaximum);
                        }
                    }
                }

                // The clip playing goes back to its own pose.
                if (ActiveAnimationIndex >= 0)
                {
                    ApplyFrame();
                }

                Vector3 Margin = (Maximum - Minimum) * AnimatedBoundsMargin;
                Minimum -= Margin;
                Maximum += Margin;
            }

            PlacedCenter = (Maximum + Minimum) * 0.5f;
            PlacedExtent = (Maximum - Minimum) * 0.5f;
            HasPlacedBounds = true;
        }

        // The height of a model without a skin or morphs in its authored node pose, or 0 for a skinned or morphing model, whose pose changes it.
        public float GetUnskinnedHeight()
        {
            Vector3 Minimum;
            Vector3 Maximum;
            if (HasSkin || HasMorphs || !GetBindBounds(out Minimum, out Maximum))
            {
                return 0f;
            }

            return Maximum.Y - Minimum.Y;
        }

        // The bounds of every rigid part in its authored node pose; false when a part kept no bind positions.
        private bool GetBindBounds(out Vector3 Minimum, out Vector3 Maximum)
        {
            Minimum = new Vector3(float.MaxValue);
            Maximum = new Vector3(float.MinValue);
            int G = 0;
            foreach (DrawableInstance PlacedInstance in Scene)
            {
                RigidTransform Node = (RigidTransform)PlacedInstance.Transform;
                Matrix Transform = ToXna(Node.WorldMatrix) * ReflectZ;
                foreach (MeshPart PlacedPart in Groups[G].Parts)
                {
                    if (PlacedPart.BindPositions == null)
                    {
                        return false;
                    }
                    foreach (Vector3 BindPosition in PlacedPart.BindPositions)
                    {
                        Vector3 Position = Vector3.Transform(BindPosition, Transform);
                        Minimum = Vector3.Min(Minimum, Position);
                        Maximum = Vector3.Max(Maximum, Position);
                    }
                }
                G++;
            }

            return Minimum.X <= Maximum.X;
        }

        public int AuthoredLodForView(Matrix View, Matrix Projection, Matrix World)
        {
            if (IsDisposed || Scene == null)
            {
                return AutomaticLod;
            }

            int BestLevel = AutomaticLod;
            int G = 0;
            Matrix ReflectedWorld = ReflectZ * World;
            foreach (DrawableInstance Drawable in Scene)
            {
                DrawableGroup Group = Groups[G];
                G++;
                if (Group.Detail == null || !Drawable.Transform.Visible)
                {
                    continue;
                }

                Matrix RigidWorld = CopyRigidNodeMatrix(Drawable.Transform) * ReflectedWorld;
                int Level = Group.Detail.Level(RigidWorld, View, Projection);
                if (BestLevel < 0 || (Level >= 0 && Level < BestLevel))
                {
                    BestLevel = Level;
                }
            }
            return BestLevel;
        }

        public void Draw(Matrix View, Matrix Projection, Matrix World)
        {
            Draw(View, Projection, World, AutomaticLod);
        }

        public void Draw(Matrix View, Matrix Projection, Matrix World, int AuthoredLod)
        {
            if (IsDisposed || Groups.Count == 0)
            {
                return;
            }

            GraphicsDevice Device = WhiteTexture.GraphicsDevice;
            SamplerState PreviousSampler = Device.SamplerStates[0];
            try
            {
                bool ViewReflects = View.Determinant() < 0f;
                DrawParts(Device, View, Projection, World, ViewReflects, false, AuthoredLod);
                DrawParts(Device, View, Projection, World, ViewReflects, true, AuthoredLod);
            }
            finally
            {
                Device.SamplerStates[0] = PreviousSampler;
            }
        }

        public void DrawPass(Matrix View, Matrix Projection, Matrix World, bool Translucent)
        {
            if (IsDisposed || Groups.Count == 0)
            {
                return;
            }

            GraphicsDevice Device = WhiteTexture.GraphicsDevice;
            SamplerState PreviousSampler = Device.SamplerStates[0];
            try
            {
                DrawParts(Device, View, Projection, World, View.Determinant() < 0f, Translucent, AutomaticLod);
            }
            finally
            {
                Device.SamplerStates[0] = PreviousSampler;
            }
        }

        public void DrawDepth(Effect Depth, Matrix View, Matrix Projection, Matrix World)
        {
            if (IsDisposed || Depth == null || Groups.Count == 0 || Scene == null)
            {
                return;
            }
            PoseCorrectives();
            GraphicsDevice Device = Depth.GraphicsDevice;
            int G = 0;
            foreach (DrawableInstance Drawable in Scene)
            {
                DrawableGroup Group = Groups[G];
                G++;
                if (!Drawable.Transform.Visible)
                {
                    continue;
                }
                foreach (MeshPart Part in Group.Parts)
                {
                    DrawPartDepth(Device, Depth, Part, Drawable.Transform, World, View, Projection);
                }
            }
        }

        protected void DrawPartDepth(GraphicsDevice Device, Effect Depth, MeshPart Part, IGeometryTransform Transform, Matrix World, Matrix View, Matrix Projection)
        {
            if (Part.ShadowIndices == null || Part.ShadowIndices.Length < 3)
            {
                return;
            }
            Matrix SkinnedWorld = ReflectZ * World;
            if (Part.BindPositions != null && Transform is RigidTransform)
            {
                DrawRigidDepth(Device, Depth, Part, CopyRigidNodeMatrix(Transform), SkinnedWorld, View, Projection);
                return;
            }
            if (Part.ShadowVertices == null)
            {
                return;
            }
            Matrix[] ArrayPalette = CopyDepthBonePalette(Part, Transform);
            if (ArrayPalette == null)
            {
                return;
            }
            Matrix WorldViewProj = SkinnedWorld * View * Projection;
            if (DrawSkinnedDepth(Device, Depth, Part, ArrayPalette, WorldViewProj))
            {
                return;
            }
            PoseShadow(Part, ArrayPalette);
            Depth.Parameters["WorldViewProj"].SetValue(WorldViewProj);
            foreach (EffectPass Pass in Depth.CurrentTechnique.Passes)
            {
                Pass.Apply();
                Device.RasterizerState = RasterizerState.CullNone;
                Device.BlendState = BlendState.Opaque;
                Device.DepthStencilState = DepthStencilState.Default;
                Device.DrawUserIndexedPrimitives(Microsoft.Xna.Framework.Graphics.PrimitiveType.TriangleList, Part.ShadowScratch, 0, Part.ShadowScratch.Length, Part.ShadowIndices, 0, Part.ShadowIndices.Length / 3, VertexPosition.VertexDeclaration);
            }
        }

        private static Matrix CopyRigidNodeMatrix(IGeometryTransform Transform)
        {
            return ToXna(((RigidTransform)Transform).WorldMatrix);
        }

        private static Matrix[] CopyDepthBonePalette(MeshPart Part, IGeometryTransform Transform)
        {
            if (Transform is SkinnedTransform)
            {
                return BonePalette(Part, ((SkinnedTransform)Transform).SkinMatrices);
            }
            if (Part.Bones != null && Transform is RigidTransform)
            {
                Part.Bones[0] = CopyRigidNodeMatrix(Transform);
                return Part.Bones;
            }
            return null;
        }

        protected virtual void DrawRigidDepth(GraphicsDevice Device, Effect Depth, MeshPart Part, Matrix Node, Matrix Instance, Matrix View, Matrix Projection)
        {
            if (Part.Vertices != null && Part.Indices != null && DrawRigidBuffer(Device, Depth, Part, Node * Instance, View, Projection))
            {
                return;
            }

            Matrix WorldViewProj = Instance * View * Projection;
            if (Part.ShadowScratch == null || Part.ShadowScratch.Length != Part.BindPositions.Length)
            {
                Part.ShadowScratch = new VertexPosition[Part.BindPositions.Length];
            }

            for (int B = 0; B < Part.BindPositions.Length; B++)
            {
                Part.ShadowScratch[B].Position = Vector3.Transform(Part.BindPositions[B], Node);
            }

            Depth.Parameters["WorldViewProj"].SetValue(WorldViewProj);
            foreach (EffectPass Pass in Depth.CurrentTechnique.Passes)
            {
                Pass.Apply();
                Device.RasterizerState = RasterizerState.CullNone;
                Device.BlendState = BlendState.Opaque;
                Device.DepthStencilState = DepthStencilState.Default;
                Device.DrawUserIndexedPrimitives(Microsoft.Xna.Framework.Graphics.PrimitiveType.TriangleList, Part.ShadowScratch, 0, Part.ShadowScratch.Length, Part.ShadowIndices, 0, Part.ShadowIndices.Length / 3, VertexPosition.VertexDeclaration);
            }
        }

        protected static bool DrawRigidBuffer(GraphicsDevice Device, Effect Depth, MeshPart Part, Matrix World, Matrix View, Matrix Projection)
        {
            EffectTechnique Technique = FindTechnique(Depth, "Rigid");
            if (Technique == null || Part.PrimitiveCount < 1)
            {
                return false;
            }

            EffectParameter WorldParameter = Depth.Parameters["World"];
            EffectParameter ViewParameter = Depth.Parameters["ViewProj"];
            if (WorldParameter == null || ViewParameter == null)
            {
                return false;
            }

            WorldParameter.SetValue(World);
            ViewParameter.SetValue(View * Projection);
            // A depth effect that bakes light may read the part's material.
            EffectParameter TintParameter = Depth.Parameters["PartTint"];
            if (TintParameter != null)
            {
                TintParameter.SetValue(new Vector3(Part.MaterialColor.X, Part.MaterialColor.Y, Part.MaterialColor.Z));
                Depth.Parameters["PartTextured"].SetValue(Convert.ToSingle(Part.ColorMap != null));
                Depth.Parameters["PartColorMap"].SetValue(Part.ColorMap);
            }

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

        protected static EffectTechnique FindTechnique(Effect Effect, string Name)
        {
            if (Effect == null)
            {
                return null;
            }

            // The name indexer scans the techniques without the boxed enumerator foreach would allocate on every draw.
            return Effect.Techniques[Name];
        }

        protected bool HasSkinned()
        {
            for (int G = 0; G < Groups.Count; G++)
            {
                if (Groups[G].Skinned)
                {
                    return true;
                }
            }

            return false;
        }

        protected static bool DrawSkinnedDepth(GraphicsDevice Device, Effect Depth, MeshPart Part, Matrix[] Palette, Matrix WorldViewProj)
        {
            if (Palette == null || Palette.Length == 0 || Part.ShadowVertices == null || Part.Indices == null || Part.PrimitiveCount < 1)
            {
                return false;
            }

            VertexBuffer Buffer = Part.LitVertices;
            if (Buffer == null)
            {
                Buffer = Part.Vertices;
            }
            EffectTechnique Technique = FindTechnique(Depth, "Skin");
            EffectParameter Bones = Depth.Parameters["Bones"];
            if (Buffer == null || Technique == null || Bones == null)
            {
                return false;
            }

            Bones.SetValue(Palette);
            Depth.Parameters["WorldViewProj"].SetValue(WorldViewProj);
            EffectTechnique Previous = Depth.CurrentTechnique;
            Depth.CurrentTechnique = Technique;
            Device.SetVertexBuffer(Buffer);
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

        static void PoseShadow(MeshPart Part, Matrix[] Palette)
        {
            SkinnedVertex[] ArraySource = Part.ShadowVertices;
            if (Part.ShadowScratch == null || Part.ShadowScratch.Length != ArraySource.Length)
            {
                Part.ShadowScratch = new VertexPosition[ArraySource.Length];
            }

            for (int S = 0; S < ArraySource.Length; S++)
            {
                Vector3 Position = ArraySource[S].Position;
                Vector4 Weight = ArraySource[S].BlendWeights;
                Vector4 Joint = ArraySource[S].BlendIndices.ToVector4();
                Vector3 Skinned = Vector3.Zero;
                Skinned += SkinPoint(Position, Palette, (int)Joint.X, Weight.X);
                Skinned += SkinPoint(Position, Palette, (int)Joint.Y, Weight.Y);
                Skinned += SkinPoint(Position, Palette, (int)Joint.Z, Weight.Z);
                Skinned += SkinPoint(Position, Palette, (int)Joint.W, Weight.W);
                if (Weight.X + Weight.Y + Weight.Z + Weight.W <= 0f)
                {
                    Skinned = Position;
                }

                Part.ShadowScratch[S].Position = Skinned;
            }
        }

        static Vector3 SkinPoint(Vector3 Position, Matrix[] Palette, int Joint, float Weight)
        {
            if (Weight <= 0f || Palette == null || (uint)Joint >= (uint)Palette.Length)
            {
                return Vector3.Zero;
            }

            return Vector3.Transform(Position, Palette[Joint]) * Weight;
        }

        protected void UpdateMaterialVertices(MeshPart Part, out Vector2 UvOffset)
        {
            if (Part.HasColorAnimation)
            {
                ApplyMaterialColor(Part);
            }
            UvOffset = Vector2.Zero;
            if (Part.MaterialIndex >= 0)
            {
                if (!TryGetAnimatedUvOffset(Part.MaterialIndex, out UvOffset) && MaterialScrolls(Part.MaterialIndex))
                {
                    UvOffset = Part.Material.UvOffset;
                }
            }

            if (Part.RigidSource != null)
            {
                ApplyRigidUv(Part, UvOffset);
            }
        }

        static GltfAuthoredLod GetAuthoredDetail(GltfSceneData ModelData, DrawableInstance Drawable)
        {
            string NodeName = Drawable.Template.NodeName;
            if (NodeName == null)
            {
                NodeName = string.Empty;
            }
            List<GltfAuthoredLod> ListSameName;
            if (!ModelData.DicAuthoredLodsByNodeName.TryGetValue(NodeName, out ListSameName))
            {
                return null;
            }

            // Several nodes can share this name and mesh: the drawable's is the one at its pose.
            Matrix BoundPose = CopyRigidNodeMatrix(Drawable.Transform);
            float Closest = float.PositiveInfinity;
            GltfAuthoredLod Selected = null;
            foreach (GltfAuthoredLod Detail in ListSameName)
            {
                if (ModelData.Root.LogicalNodes[Detail.ArrayNodes[0]].Mesh.LogicalIndex != Drawable.Template.LogicalMeshIndex)
                {
                    continue;
                }

                Matrix Pose = ToXna(ModelData.DicWorldMatrixByAuthoredLodNode[Detail.ArrayNodes[0]]);
                float Difference = Vector3.DistanceSquared(Pose.Translation, BoundPose.Translation) + Vector3.DistanceSquared(Pose.Right, BoundPose.Right)
                    + Vector3.DistanceSquared(Pose.Up, BoundPose.Up) + Vector3.DistanceSquared(Pose.Backward, BoundPose.Backward);
                if (Difference < Closest)
                {
                    Closest = Difference;
                    Selected = Detail;
                }
            }
            return Selected;
        }
        void AddAuthoredDetails(GraphicsDevice Device, GltfSceneData ModelData, Dictionary<int, Texture2D> DicTextures, DrawableGroup Group, GltfAuthoredLod Detail, GltfPreparedModel PreparedModel)
        {
            Matrix BasePose = ToXna(ModelData.Root.LogicalNodes[Detail.ArrayNodes[0]].LocalMatrix);
            if (Math.Abs(BasePose.Determinant()) < 1e-15f)
            {
                return;
            }

            Matrix InverseBase = Matrix.Invert(BasePose);
            Group.Detail = Detail;
            Group.ListDetails = new List<DrawableGroup>(Detail.ArrayNodes.Length - 1);
            for (int L = 1; L < Detail.ArrayNodes.Length; L++)
            {
                Node Source = ModelData.Root.LogicalNodes[Detail.ArrayNodes[L]];
                DrawableGroup Lower = new DrawableGroup();
                Lower.RelativePose = ToXna(Source.LocalMatrix) * InverseBase;
                Group.ListDetails.Add(Lower);
                ListLowerDetails.Add(Lower);
                foreach (MeshPrimitive Primitive in Source.Mesh.Primitives)
                {
                    CreatePart(Device, Primitive, false, DicTextures, Lower, ModelData.GetMesh(Primitive), ModelData.GetMaterial(Primitive.Material), PreparedModel);
                }
            }
        }

        protected IEnumerable<DrawableGroup> RenderDetailGroups()
        {
            foreach (DrawableGroup Group in Groups)
            {
                yield return Group;
            }
            foreach (DrawableGroup Group in ListLowerDetails)
            {
                yield return Group;
            }
        }

        private void DrawParts(GraphicsDevice Device, Matrix View, Matrix Projection, Matrix World, bool ViewReflects, bool TranslucentPass, int AuthoredLod)
        {
            PoseCorrectives();
            bool WorldReflects = World.Determinant() < 0f;
            int GroupIndex = 0;
            foreach (DrawableInstance Drawable in Scene)
            {
                DrawableGroup Group = Groups[GroupIndex];
                GroupIndex++;
                if (!Drawable.Transform.Visible || Group.Parts.Count == 0)
                {
                    continue;
                }

                // FlipFaces is a negative scale already in the file. UndoReflectZ mirrors Z again.
                // A reflected view does too. Cull follows that combination. Triangle indices are not reordered.
                bool InverseCull = Drawable.Transform.FlipFaces ^ UndoReflectZ ^ WorldReflects ^ ViewReflects ^ ReverseCulling;
                Matrix SkinnedWorld = ReflectZ * World;
                Matrix RigidWorld = Matrix.Identity;
                Matrix RigidNode = Matrix.Identity;
                SkinnedTransform Skin = null;
                if (Group.Skinned)
                {
                    Skin = (SkinnedTransform)Drawable.Transform;
                }
                else
                {
                    RigidNode = CopyRigidNodeMatrix(Drawable.Transform);
                    RigidWorld = RigidNode * SkinnedWorld;
                    if (Group.Detail != null)
                    {
                        int Level = AuthoredLod;
                        if (Level == AutomaticLod)
                        {
                            Level = Group.Detail.Level(RigidWorld, View, Projection);
                        }
                        if (Level < 0)
                        {
                            continue;
                        }
                        if (Level > 0)
                        {
                            Group = Group.ListDetails[Math.Min(Level, Group.ListDetails.Count) - 1];
                            RigidNode = Group.RelativePose * RigidNode;
                            RigidWorld = RigidNode * SkinnedWorld;
                            InverseCull ^= Group.RelativePose.Determinant() < 0f;
                        }
                    }
                }

                foreach (MeshPart Part in Group.Parts)
                {
                    if (CharacterDraw && TranslucentPass && Part.SkipOpaqueMaterialInBlendPass)
                    {
                        continue;
                    }
                    if (!CharacterDraw && !Part.SplitAlphaPasses && Part.Translucent != TranslucentPass)
                    {
                        continue;
                    }

                    UpdateMaterialVertices(Part, out Vector2 UvOffset);

                    RasterizerState Cull;
                    BlendState Blend;
                    DepthStencilState Depth;
                    if (CharacterDraw)
                    {
                        if (BothSides || !Group.Skinned && Part.DoubleSided)
                        {
                            Cull = RasterizerState.CullNone;
                        }
                        else if (WorldReflects)
                        {
                            Cull = RasterizerState.CullCounterClockwise;
                        }
                        else
                        {
                            Cull = RasterizerState.CullClockwise;
                        }
                        if (TranslucentPass)
                        {
                            Blend = MaterialBlend;
                        }
                        else
                        {
                            Blend = BlendState.Opaque;
                        }
                        if (TranslucentPass)
                        {
                            Depth = DepthStencilState.DepthRead;
                        }
                        else
                        {
                            Depth = DepthStencilState.Default;
                        }
                    }
                    else
                    {
                        if (Part.DoubleSided || Part.SplitAlphaPasses)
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
                        Blend = BlendState.Opaque;
                        Depth = DepthStencilState.Default;
                        if (Part.Translucent || Part.SplitAlphaPasses && TranslucentPass)
                        {
                            Blend = MaterialBlend;
                            if (!Part.WriteTranslucentDepth)
                            {
                                Depth = DepthStencilState.DepthRead;
                            }
                        }
                    }

                    EffectPassCollection Passes;
                    bool StrictRigidAlpha = !Group.Skinned && !CharacterDraw && !Part.SplitAlphaPasses && RequiresMaterialAlphaShader(Part);
                    // A model without a skin, such as a static creature mesh, builds no lit vertices; its rigid parts then draw with their own effect.
                    bool LitRigid = CharacterDraw && !Group.Skinned && Part.LitVertices != null || StrictRigidAlpha;
                    if (Group.Skinned || LitRigid)
                    {
                        Matrix[] ArrayPalette;
                        Matrix MeshWorld = SkinnedWorld;
                        if (Group.Skinned)
                        {
                            ArrayPalette = BonePalette(Part, Skin.SkinMatrices);
                        }
                        else
                        {
                            if (Light.UseWorldNormals)
                            {
                                MeshWorld = RigidWorld;
                                Part.Bones[0] = Matrix.Identity;
                            }
                            else
                            {
                                Part.Bones[0] = RigidNode;
                            }
                            ArrayPalette = Part.Bones;
                        }

                        Part.BoneEffect.Prepare(MeshWorld, View, Projection, ArrayPalette);
                        Part.BoneEffect.SetMaterialAlpha(0, Part.AlphaCutoff, Vector4.One);
                        float AlphaTest = 1f;
                        if (TranslucentPass)
                        {
                            AlphaTest = 2f;
                        }
                        float MaterialIllumination = 0f;
                        if (Part.Material.Unlit)
                        {
                            MaterialIllumination = 1f;
                        }
                        float SelfIllumination = Math.Max(Part.SelfIllumination, MaterialIllumination);
                        if (CharacterDraw && Light.UseWorldNormals)
                        {
                            Part.BoneEffect.SetModelLight(Light, AlphaTest, SelfIllumination);
                        }
                        else if (CharacterDraw)
                        {
                            Part.BoneEffect.SetCharacterLight(Light.Ambient, Light.Direction, Light.Color, Part.LitFromBothSides, AlphaTest, SelfIllumination);
                        }
                        else if (Part.SplitAlphaPasses)
                        {
                            // Fully lit pixels stay in the first pass. The faded texels are the smoke and the shell edge.
                            Part.BoneEffect.SetCharacterLight(Vector3.One, Vector4.UnitY, Vector3.One, true, AlphaTest, 1f);
                        }
                        else
                        {
                            Part.BoneEffect.SetModelLight(Light, 0f, MaterialIllumination);
                            int MaterialAlphaMode = 1;
                            if (Part.AlphaMode == AlphaMode.MASK)
                            {
                                MaterialAlphaMode = 2;
                            }
                            else if (Part.AlphaMode == AlphaMode.BLEND)
                            {
                                MaterialAlphaMode = 3;
                            }
                            Part.BoneEffect.SetMaterialAlpha(MaterialAlphaMode, Part.AlphaCutoff, new Vector4(Tint, 1f));
                        }

                        ApplyMaterialParameters(Part.BoneEffect.MaterialEffect);
                        ApplyPartLightmap(Part.BoneEffect.MaterialEffect, Part.LightmapTriangleStart);
                        Part.BoneEffect.SetUvOffset(UvOffset);
                        Part.BoneEffect.SetDiffuseTexture(Part.ColorMap);
                        Part.BoneEffect.SetEmission(Part.EmissiveMap, Part.EmissiveRadiance);
                        Passes = Part.BoneEffect.Passes;
                        if (LitRigid)
                        {
                            Device.SetVertexBuffer(Part.LitVertices);
                        }
                    }
                    else
                    {
                        Passes = GetRigidPasses(Part, RigidWorld, View, Projection);
                    }

                    if (!LitRigid)
                    {
                        Device.SetVertexBuffer(Part.Vertices);
                    }

                    Device.Indices = Part.Indices;
                    foreach (EffectPass Pass in Passes)
                    {
                        Pass.Apply();
                        Device.SamplerStates[0] = Part.TextureSampler;
                        Device.RasterizerState = Cull;
                        Device.BlendState = Blend;
                        Device.DepthStencilState = Depth;
                        Device.DrawIndexedPrimitives(Microsoft.Xna.Framework.Graphics.PrimitiveType.TriangleList, 0, 0, Part.PrimitiveCount);
                    }
                }
            }
        }

        public virtual void Dispose()
        {
            if (IsDisposed)
            {
                return;
            }

            IsDisposed = true;
            foreach (DrawableGroup Group in RenderDetailGroups())
            {
                foreach (MeshPart Part in Group.Parts)
                {
                    Part.Dispose();
                }
            }

            Groups.Clear();
            ListLowerDetails.Clear();
            foreach (Texture2D Texture in OwnedTextures)
            {
                Texture.Dispose();
            }

            if (SharedBoneEffect != null)
            {
                SharedBoneEffect.Dispose();
                SharedBoneEffect = null;
            }

            MaterialBlend.Dispose();
            OwnedTextures.Clear();
            WhiteTexture = null;
        }

        // Gives the skeleton the pose of an animation without playing it, for an owner that builds a pose from several of them. -1 is the pose of the file.
        // The morphs follow at the next draw.
        public void PoseAnimation(int Index, double Seconds)
        {
            if (Index < 0)
            {
                Scene.Armature.SetPoseTransforms();
            }
            else
            {
                SampleTrack(Index, Convert.ToSingle(Seconds), true);
            }

            MorphsDirty |= HasMorphs;
        }

        private void SampleTrack(int Track, float Seconds, bool RequirePose)
        {
#if WINDOWS_UAP
            Scene.Armature.SetAnimationFrame(Track, Seconds, false);
#else
            if (Track < Durations.Length)
            {
                Scene.Armature.SetAnimationFrame(Track, Seconds, false);
            }
            else
            {
                MixamoPlayback.Sample(Scene.Armature, Track, Seconds, false, RequirePose);
            }
#endif
        }

        private void ApplyFrame(bool RequirePose = false)
        {
            SampleTrack(ActiveAnimationIndex, (float)AnimationTime, RequirePose);
            if (HasMorphs)
            {
                MorphsDirty = true;
                if (!HasPoseCorrectives)
                {
                    PoseMorphs();
                }
            }
        }

        // Called after animation/IK, before either the visible or shadow pass.
        // Repeated passes reuse the vertex buffer until the pose changes.
        public void PoseCorrectives()
        {
            if (HasPoseCorrectives)
            {
                foreach (DrawableGroup Group in Groups)
                {
                    if (Group.Correctives != null && Group.Correctives.Update(Scene.Armature))
                    {
                        MorphsDirty = true;
                    }
                }
            }
            if (MorphsDirty)
            {
                PoseMorphs();
            }
        }

        // Creature clips are mostly morph weights. The rest weights are zeros, so the bind mesh is not the shape on screen.
        // Deltas stay in bind space. Skinning and the node matrix still run on the GPU afterwards.
        private void PoseMorphs()
        {
            MorphsDirty = false;
            int GroupIndex = 0;
            foreach (DrawableInstance Drawable in Scene)
            {
                if (GroupIndex >= Groups.Count)
                {
                    break;
                }

                DrawableGroup Group = Groups[GroupIndex++];
                MorphTransform Morph = Drawable.Transform as MorphTransform;
                if (Morph == null)
                {
                    continue;
                }

                SparseWeight8 Weights = Morph.MorphWeights;
                bool Absolute = Morph.AbsoluteMorphTargets;
                foreach (MeshPart Part in Group.Parts)
                {
                    if (Part.MorphPositionDelta == null || Part.MorphBasePosition == null)
                    {
                        continue;
                    }

                    if (Group.Skinned && Part.ShadowVertices != null)
                    {
                        PoseSkinnedMorph(Part, Weights, Absolute, Group.Correctives);
                    }
                    else if (Part.RigidSource != null)
                    {
                        PoseRigidMorph(Part, Weights, Absolute);
                    }
                }
            }
        }

        private static void PoseSkinnedMorph(MeshPart Part, SparseWeight8 Weights, bool Absolute, JointPoseCorrectives Correctives)
        {
            SkinnedVertex[] ArrayVertices = Part.ShadowVertices;
            bool BindPose = Weights.IsWeightless || Weights.Index0 == MorphTransform.COMPLEMENT_INDEX && Weights.Weight0 == 1f && Weights.Weight1 == 0f && Weights.Weight2 == 0f
                && Weights.Weight3 == 0f && Weights.Weight4 == 0f && Weights.Weight5 == 0f && Weights.Weight6 == 0f && Weights.Weight7 == 0f;
            if (BindPose)
            {
                Array.Copy(Part.MorphBasePosition, Part.ArrayPosedPosition, ArrayVertices.Length);
                Array.Copy(Part.MorphBaseNormal, Part.ArrayPosedNormal, ArrayVertices.Length);
            }
            else
            {
                for (int V = 0; V < ArrayVertices.Length; V++)
                {
                    Part.ArrayPosedPosition[V] = MorphPoint(Part.MorphBasePosition[V], Part.MorphPositionDelta, V, Weights, Absolute);
                    Part.ArrayPosedNormal[V] = MorphPoint(Part.MorphBaseNormal[V], Part.MorphNormalDelta, V, Weights, Absolute);
                }
            }
            if (Correctives != null)
            {
                for (int W = 0; W < Correctives.ArrayWeights.Length; W++)
                {
                    float Weight = Correctives.ArrayWeights[W];
                    if (Weight != 0f)
                    {
                        AddCorrectiveDelta(Part.ArrayPosedPosition, Part.MorphPositionDelta[W], Weight);
                        AddCorrectiveDelta(Part.ArrayPosedNormal, Part.MorphNormalDelta[W], Weight);
                    }
                }
            }
            for (int V = 0; V < ArrayVertices.Length; V++)
            {
                ArrayVertices[V].Position = Part.ArrayPosedPosition[V];
                Vector3 Normal = Part.ArrayPosedNormal[V];
                float Length = MathF.Sqrt(Normal.X * Normal.X + Normal.Y * Normal.Y + Normal.Z * Normal.Z);
                if (Length > 0.0001f)
                {
                    float InverseLength = 1f / Length;
                    Normal.X *= InverseLength;
                    Normal.Y *= InverseLength;
                    Normal.Z *= InverseLength;
                }
                ArrayVertices[V].Normal = Normal;
            }
            Part.Vertices.SetData(ArrayVertices);
        }

        private static void AddCorrectiveDelta(Vector3[] ArrayPose, Vector3[] ArrayDelta, float Weight)
        {
            if (ArrayDelta == null)
            {
                return;
            }
            Span<float> Components = MemoryMarshal.Cast<Vector3, float>(ArrayPose.AsSpan());
            ReadOnlySpan<float> Deltas = MemoryMarshal.Cast<Vector3, float>(ArrayDelta.AsSpan());
            int Width = System.Numerics.Vector<float>.Count;
            Span<System.Numerics.Vector<float>> Blocks = MemoryMarshal.Cast<float, System.Numerics.Vector<float>>(Components);
            ReadOnlySpan<System.Numerics.Vector<float>> DeltaBlocks = MemoryMarshal.Cast<float, System.Numerics.Vector<float>>(Deltas);
            for (int B = 0; B < Blocks.Length; B++)
            {
                Blocks[B] += DeltaBlocks[B] * Weight;
            }
            for (int C = Blocks.Length * Width; C < Components.Length; C++)
            {
                Components[C] += Deltas[C] * Weight;
            }
        }

        private static void PoseRigidMorph(MeshPart Part, SparseWeight8 Weights, bool Absolute)
        {
            for (int R = 0; R < Part.RigidSource.Length; R++)
            {
                RigidVertex Vertex = Part.RigidSource[R];
                Vertex.Position = MorphPoint(Part.MorphBasePosition[R], Part.MorphPositionDelta, R, Weights, Absolute);
                Vertex.Normal = MorphPoint(Part.MorphBaseNormal[R], Part.MorphNormalDelta, R, Weights, Absolute);
                float Length = Vertex.Normal.Length();
                if (Length > 0.0001f)
                {
                    Vertex.Normal /= Length;
                }

                Part.RigidSource[R] = Vertex;
                if (Part.BindPositions != null && R < Part.BindPositions.Length)
                {
                    Part.BindPositions[R] = Vertex.Position;
                }
            }

            Part.Vertices.SetData(Part.RigidSource);
            if (Part.LitVertices != null)
            {
                for (int R = 0; R < Part.RigidSource.Length; R++)
                {
                    Part.ShadowVertices[R].Position = Part.RigidSource[R].Position;
                    Part.ShadowVertices[R].Normal = Part.RigidSource[R].Normal;
                }
                Part.LitVertices.SetData(Part.ShadowVertices);
            }
        }

        private static Vector3 MorphPoint(Vector3 Base, Vector3[][] Deltas, int Vertex, SparseWeight8 Weights, bool Absolute)
        {
            if (Weights.IsWeightless)
            {
                return Base;
            }

            Vector3 Sum = Vector3.Zero;
            AddMorph(ref Sum, Base, Deltas, Vertex, Weights.Index0, Weights.Weight0, Absolute);
            AddMorph(ref Sum, Base, Deltas, Vertex, Weights.Index1, Weights.Weight1, Absolute);
            AddMorph(ref Sum, Base, Deltas, Vertex, Weights.Index2, Weights.Weight2, Absolute);
            AddMorph(ref Sum, Base, Deltas, Vertex, Weights.Index3, Weights.Weight3, Absolute);
            AddMorph(ref Sum, Base, Deltas, Vertex, Weights.Index4, Weights.Weight4, Absolute);
            AddMorph(ref Sum, Base, Deltas, Vertex, Weights.Index5, Weights.Weight5, Absolute);
            AddMorph(ref Sum, Base, Deltas, Vertex, Weights.Index6, Weights.Weight6, Absolute);
            AddMorph(ref Sum, Base, Deltas, Vertex, Weights.Index7, Weights.Weight7, Absolute);
            return Sum;
        }

        private static void AddMorph(ref Vector3 Sum, Vector3 Base, Vector3[][] Deltas, int Vertex, int Index, float Weight, bool Absolute)
        {
            if (Weight == 0f)
            {
                return;
            }

            Vector3 Value = Base;
            if (Index != MorphTransform.COMPLEMENT_INDEX)
            {
                Vector3 Delta = Vector3.Zero;
                if (Deltas != null && Index >= 0 && Index < Deltas.Length && Deltas[Index] != null && Vertex < Deltas[Index].Length)
                {
                    Delta = Deltas[Index][Vertex];
                }

                if (Absolute)
                {
                    Value = Delta;
                }
                else
                {
                    Value = Base + Delta;
                }
            }

            Sum += Value * Weight;
        }

        private void CaptureMorphs(MeshPrimitive Primitive, MeshPart Part, int VertexCount)
        {
            int Targets = Primitive.MorphTargetsCount;
            if (Targets <= 0)
            {
                return;
            }

            Vector3[][] ArrayPositions = new Vector3[Targets][];
            Vector3[][] ArrayNormals = new Vector3[Targets][];
            bool Any = false;
            for (int P = 0; P < Targets; P++)
            {
                IReadOnlyDictionary<string, Accessor> DicAccessors = Primitive.GetMorphTargetAccessors(P);
                Accessor Position;
                if (DicAccessors.TryGetValue("POSITION", out Position))
                {
                    ArrayPositions[P] = CopyMorph(Position.AsVector3Array(), VertexCount);
                    Any = true;
                }

                Accessor Normal;
                if (DicAccessors.TryGetValue("NORMAL", out Normal))
                {
                    ArrayNormals[P] = CopyMorph(Normal.AsVector3Array(), VertexCount);
                }
            }

            if (!Any)
            {
                return;
            }

            Part.MorphPositionDelta = ArrayPositions;
            Part.MorphNormalDelta = ArrayNormals;
            HasMorphs = true;
        }

        private static Vector3[] CopyMorph(IList<System.Numerics.Vector3> Source, int Count)
        {
            Vector3[] ArrayCopy = new Vector3[Count];
            int Limit = Math.Min(Count, Source.Count);
            for (int C = 0; C < Limit; C++)
            {
                ArrayCopy[C] = ToXna(Source[C]);
            }

            return ArrayCopy;
        }

        private static void RememberMorphBase(MeshPart Part, int Count, Func<int, Vector3> Position, Func<int, Vector3> Normal)
        {
            if (Part.MorphPositionDelta == null)
            {
                return;
            }

            Part.MorphBasePosition = new Vector3[Count];
            Part.MorphBaseNormal = new Vector3[Count];
            for (int M = 0; M < Count; M++)
            {
                Part.MorphBasePosition[M] = Position(M);
                Part.MorphBaseNormal[M] = Normal(M);
            }
        }


        protected virtual void ApplyMaterialParameters(Effect MaterialEffect)
        {
        }

        // TriangleStart is the part's first triangle in CopyLightmapMesh's order, or -1 for a part without a lightmap,
        // such as a lower level of detail or a skinned part.
        protected virtual void ApplyPartLightmap(Effect MaterialEffect, int TriangleStart)
        {
        }

        // Numbers the triangles of the rigid parts at full detail, in drawing order, for lightmaps made in memory.
        private void NumberLightmapTriangles()
        {
            LightmapTriangleCount = 0;
            foreach (DrawableGroup Group in Groups)
            {
                if (Group.Skinned)
                {
                    continue;
                }

                foreach (MeshPart Part in Group.Parts)
                {
                    Part.LightmapTriangleStart = LightmapTriangleCount;
                    LightmapTriangleCount += Part.ShadowIndices.Length / 3;
                }
            }
        }

        public int LightmapTriangles()
        {
            return LightmapTriangleCount;
        }

        // The rigid triangles at full detail in the model's frame, in the order NumberLightmapTriangles gives them.
        // Only a model loaded with KeepMeshVertices keeps the texture coordinates and colors this needs.
        public LightmapMesh CopyLightmapMesh()
        {
            LightmapMesh Mesh = new LightmapMesh();
            int G = 0;
            foreach (DrawableInstance PlacedInstance in Scene)
            {
                DrawableGroup Group = Groups[G];
                G++;
                if (Group.Skinned)
                {
                    continue;
                }

                Matrix Transform = CopyRigidNodeMatrix(PlacedInstance.Transform) * ReflectZ;
                Matrix NormalTransform = Matrix.Transpose(Matrix.Invert(Transform));
                foreach (MeshPart Part in Group.Parts)
                {
                    int First = Mesh.ListPosition.Count;
                    foreach (RigidVertex BindVertex in Part.ArrayBindVertex)
                    {
                        Mesh.ListPosition.Add(Vector3.Transform(BindVertex.Position, Transform));
                        Mesh.ListNormal.Add(Vector3.Normalize(Vector3.TransformNormal(BindVertex.Normal, NormalTransform)));
                        Mesh.ListTextureUv.Add(BindVertex.TextureCoordinate);
                        Mesh.ListColor.Add(BindVertex.Color);
                    }

                    foreach (int Corner in Part.ShadowIndices)
                    {
                        Mesh.ListIndex.Add(First + Corner);
                    }

                    int PartIndex = Mesh.ListPartMap.Count;
                    for (int T = 0; T < Part.ShadowIndices.Length / 3; T++)
                    {
                        Mesh.ListTrianglePart.Add(PartIndex);
                    }

                    Mesh.ListPartMap.Add(Part.ColorMap);
                    Mesh.ListPartOpaque.Add(!Part.Translucent && Part.AlphaMode != AlphaMode.BLEND);
                }
            }

            return Mesh;
        }

        protected virtual EffectPassCollection GetRigidPasses(MeshPart Part, Matrix World, Matrix View, Matrix Projection)
        {
            if (Part.BasicEffect != null)
            {
                Light.SetEffectLighting(Part.BasicEffect);
                Part.BasicEffect.DiffuseColor = Tint;
                Part.BasicEffect.World = World;
                Part.BasicEffect.View = View;
                Part.BasicEffect.Projection = Projection;
                return Part.BasicEffect.CurrentTechnique.Passes;
            }
            Part.AlphaEffect.World = World;
            Part.AlphaEffect.View = View;
            Part.AlphaEffect.Projection = Projection;
            return Part.AlphaEffect.CurrentTechnique.Passes;
        }

        private MeshPart CreatePart(GraphicsDevice Device, MeshPrimitive Primitive, bool Skinned, Dictionary<int, Texture2D> Textures, DrawableGroup Group, GltfMeshData MeshData, GltfMaterialData MaterialData, GltfPreparedModel PreparedModel)
        {
            SharpGLTF.Memory.IAccessorArray<System.Numerics.Vector3> Positions = MeshData.Positions;
            if (Positions == null || MeshData.ListVertexIndex.Count == 0)
            {
                return null;
            }
            SharpGLTF.Memory.IAccessorArray<System.Numerics.Vector3> Normals = MeshData.Normals;
            SharpGLTF.Memory.IAccessorArray<System.Numerics.Vector4> Colors = MeshData.Colors;
            SharpGLTF.Memory.IAccessorArray<System.Numerics.Vector4> Joints = MeshData.Joints;
            SharpGLTF.Memory.IAccessorArray<System.Numerics.Vector4> Weights = MeshData.Weights;
            SharpGLTF.Memory.IAccessorArray<System.Numerics.Vector4> JointsExtra = MeshData.ExtraJoints;
            SharpGLTF.Memory.IAccessorArray<System.Numerics.Vector4> WeightsExtra = MeshData.ExtraWeights;
            System.Numerics.Vector4 BaseColor = MaterialData.Color;
            Texture2D Texture = WhiteTexture;
            AlphaMode Mode = MaterialData.Alpha;
            float AlphaCutoff = MaterialData.AlphaCutoff;
            int MaterialIndex = MaterialData.Index;
            Vector2 UvScale = MaterialData.UvScale;
            float UvRotation = MaterialData.UvRotation;
            Vector2 StaticOffset = MaterialData.UvOffset;
            if (MaterialScrolls(MaterialIndex))
            {
                StaticOffset = Vector2.Zero;
            }
            if (MaterialData.Texture != null)
            {
                Texture = GetTexture(Device, MaterialData.Texture, Textures, PreparedModel);
            }

            bool VertexFade = false;
            if (Colors != null)
            {
                for (int C = 0; C < Colors.Count; C++)
                {
                    if (Colors[C].W < 1f)
                    {
                        VertexFade = true;
                        break;
                    }
                }
            }



            bool Translucent = Mode == AlphaMode.BLEND;
            bool Scrolls = MaterialScrolls(MaterialIndex);
            int VertexCount = Positions.Count;
            bool Holes = false;
            TextureHasHoles.TryGetValue(Texture, out Holes);
            MeshPart Part = new MeshPart(MaterialData);
            Group.Parts.Add(Part);
            Part.Translucent = Translucent;
            Part.DoubleSided = MaterialData.DoubleSided;
            Part.LitFromBothSides = Translucent || Holes;
            Part.MaterialIndex = MaterialIndex;
            Part.HasColorAnimation = HasMaterialColorAnimation(MaterialIndex);
            Part.AlphaMode = Mode;
            Part.AlphaCutoff = AlphaCutoff;
            Part.MaterialColor = new Vector4(BaseColor.X, BaseColor.Y, BaseColor.Z, BaseColor.W);
            Part.TextureHasTransparency = Holes;
            Part.TextureIsBlack = DicTextureIsBlack.ContainsKey(Texture) && DicTextureIsBlack[Texture];
            Part.VertexHasTransparency = VertexFade;
            Part.PrimitiveCount = MeshData.ListVertexIndex.Count / 3;

            if (Skinned)
            {
                IList<System.Numerics.Vector2> Uvs = MeshData.GetTextureCoordinates(MaterialData.TextureCoordinate);
                Dictionary<int, int> DicPalette = new Dictionary<int, int>();
                List<int> ListSources = new List<int>();
                SkinnedVertex[] ArrayVertices = new SkinnedVertex[VertexCount];
                for (int V = 0; V < VertexCount; V++)
                {
                    int Index0;
                    int Index1;
                    int Index2;
                    int Index3;
                    float Weight0;
                    float Weight1;
                    float Weight2;
                    float Weight3;
                    SelectInfluences(Joints, JointsExtra, Weights, WeightsExtra, V, out Index0, out Index1, out Index2, out Index3, out Weight0, out Weight1, out Weight2, out Weight3);
                    ArrayVertices[V] = new SkinnedVertex
                    {
                        Position = ToXna(Positions[V]),
                        Normal = NormalAt(Normals, V),
                        TextureCoordinate = GltfTextureCoordinates.Transform(UvAt(Uvs, V), UvScale, UvRotation, StaticOffset),
                        BlendIndices = new Byte4(PaletteSlot(DicPalette, ListSources, Index0), PaletteSlot(DicPalette, ListSources, Index1), PaletteSlot(DicPalette, ListSources, Index2), PaletteSlot(DicPalette, ListSources, Index3)),
                        BlendWeights = new Vector4(Weight0, Weight1, Weight2, Weight3),
                        Color = VertexTint(Colors, V, BaseColor)
                    };
                }


                Part.BoneSource = ListSources.ToArray();
                Part.Bones = new Matrix[Math.Max(Part.BoneSource.Length, 1)];
                if (Part.BoneSource.Length == 0)
                {
                    Part.Bones[0] = Matrix.Identity;
                }


                CaptureMorphs(Primitive, Part, VertexCount);
                RememberMorphBase(Part, VertexCount, Index => ArrayVertices[Index].Position, Index => ArrayVertices[Index].Normal);
                // Upload the complete pose with UpdateSubresource so the animation thread never maps an in-flight vertex buffer.
                Part.Vertices = new VertexBuffer(Device, SkinnedVertex.Declaration, ArrayVertices.Length, BufferUsage.WriteOnly);
                Part.Vertices.SetData(ArrayVertices);
                Part.ShadowVertices = ArrayVertices;
                if (Part.MorphPositionDelta != null)
                {
                    Part.ArrayPosedPosition = new Vector3[VertexCount];
                    Part.ArrayPosedNormal = new Vector3[VertexCount];
                }
                Part.ColorMap = Texture;
                Part.BoneEffect = GetSharedBoneEffect();
            }
            else
            {
                bool Lit = HasSkin || Lamp || RequiresMaterialAlphaShader(Part);
                RigidGeometry Geometry = MeshData.PreparedRigid;
                if (Geometry == null || Scrolls || Part.HasColorAnimation || KeepMeshVertices)
                {
                    Geometry = new RigidGeometry(Primitive, MeshData, MaterialData, StaticOffset, Lit);
                }
                RigidVertex[] ArrayVertices = Geometry.ArrayVertices;
                Part.HasBakedOcclusion = Geometry.HasBakedOcclusion;
                Part.ArrayTreeWind = Geometry.ArrayTreeWind;
                Part.BindPositions = Geometry.ArrayPositions;
                CaptureMorphs(Primitive, Part, VertexCount);
                RememberMorphBase(Part, VertexCount, Index => ArrayVertices[Index].Position, Index => ArrayVertices[Index].Normal);
                if (KeepMeshVertices)
                {
                    Part.ArrayBindVertex = ArrayVertices;
                }
                Part.Vertices = CreateRigidBuffer(Device, ArrayVertices, Scrolls || Part.MorphPositionDelta != null || Part.HasColorAnimation, Part);
                if (Mode == AlphaMode.MASK)
                {
                    Part.AlphaEffect = new AlphaTestEffect(Device);
                    Part.AlphaEffect.VertexColorEnabled = true;
                    Part.AlphaEffect.Texture = Texture;
                    Part.AlphaEffect.AlphaFunction = CompareFunction.GreaterEqual;
                    Part.AlphaEffect.ReferenceAlpha = (int)Math.Clamp(AlphaCutoff * 255f, 0f, 255f);
                }
                else
                {
                    Part.ColorMap = Texture;
                    Part.BasicEffect = new BasicEffect(Device);
                    Part.BasicEffect.VertexColorEnabled = true;
                    Part.BasicEffect.TextureEnabled = true;
                    Part.BasicEffect.PreferPerPixelLighting = true;
                    if (!MaterialData.Unlit)
                    {
                        Part.BasicEffect.EnableDefaultLighting();
                    }
                    Part.BasicEffect.Texture = Texture;
                    Part.BasicEffect.DiffuseColor = Vector3.One;
                }
                if (Lit)
                {
                    CreateLitRigidVertices(Device, Part, Geometry.ArrayLitVertices, Texture);
                }
            }

            if (Part.BoneEffect != null && Primitive.Material != null && !MaterialData.Unlit)
            {
                ApplyEmissiveMaterial(Device, Part, Primitive.Material, MaterialData, Textures, PreparedModel);
            }

            if (LoadNormalMaps && Primitive.Material != null)
            {
                Part.NormalMap = GetNormalMap(Device, Primitive.Material, MaterialData, Textures, PreparedModel);
            }

            int[] ArrayIndexData = MeshData.ListVertexIndex.ToArray();

            Part.Indices = new IndexBuffer(Device, IndexElementSize.ThirtyTwoBits, ArrayIndexData.Length, BufferUsage.WriteOnly);
            Part.Indices.SetData(ArrayIndexData);
            Part.ShadowIndices = ArrayIndexData;
            if (Part.HasColorAnimation)
            {
                Part.ArraySourceVertexColor = new System.Numerics.Vector4[Part.Vertices.VertexCount];
                for (int V = 0; V < Part.ArraySourceVertexColor.Length; V++)
                {
                    Part.ArraySourceVertexColor[V] = System.Numerics.Vector4.One;
                    if (Colors != null)
                    {
                        Part.ArraySourceVertexColor[V] = Colors[V % VertexCount];
                    }
                }
            }
            return Part;
        }

        private void ApplyEmissiveMaterial(GraphicsDevice Device, MeshPart Part, Material Material, GltfMaterialData MaterialData, Dictionary<int, Texture2D> Textures,
            GltfPreparedModel PreparedModel)
        {
            if (!Part.BoneEffect.HasEmission())
            {
                return;
            }

            System.Nullable<MaterialChannel> Channel = Material.FindChannel("Emissive");
            if (!Channel.HasValue || Channel.Value.HasDefaultContent)
            {
                return;
            }

            MaterialChannel Emissive = Channel.Value;
            System.Numerics.Vector4 Color = Emissive.Color;
            Vector3 Radiance = new Vector3(Color.X, Color.Y, Color.Z) * Emissive.GetFactor("EmissiveStrength");
            if (Radiance == Vector3.Zero)
            {
                return;
            }

            Texture2D Texture = WhiteTexture;
            if (Emissive.Texture != null)
            {
                // This effect samples the emission map with the same vertex UVs as the base color.
                if (Emissive.TextureCoordinate != MaterialData.TextureCoordinate || Emissive.TextureTransform != null || MaterialData.UvScale != Vector2.One
                    || MaterialData.UvOffset != Vector2.Zero || MaterialData.UvRotation != 0f)
                {
                    return;
                }

                Texture = GetTexture(Device, Emissive.Texture, Textures, PreparedModel);
            }
            Part.EmissiveMap = Texture;
            Part.EmissiveRadiance = Radiance;
        }

        // The material's normal map, or null when it has none or reads other UVs than the base color without its transform.
        private Texture2D GetNormalMap(GraphicsDevice Device, Material Material, GltfMaterialData MaterialData, Dictionary<int, Texture2D> Textures, GltfPreparedModel PreparedModel)
        {
            System.Nullable<MaterialChannel> Channel = Material.FindChannel("Normal");
            if (!Channel.HasValue || Channel.Value.Texture == null)
            {
                return null;
            }

            MaterialChannel NormalChannel = Channel.Value;
            if (NormalChannel.TextureCoordinate != MaterialData.TextureCoordinate || NormalChannel.TextureTransform != null || MaterialData.UvScale != Vector2.One
                || MaterialData.UvOffset != Vector2.Zero || MaterialData.UvRotation != 0f)
            {
                return null;
            }

            return GetTexture(Device, NormalChannel.Texture, Textures, PreparedModel);
        }

        private static bool RequiresMaterialAlphaShader(MeshPart Part)
        {
            if (Part.AlphaMode == AlphaMode.MASK)
            {
                return true;
            }
            return Part.AlphaMode == AlphaMode.OPAQUE && (Part.TextureHasTransparency || Part.VertexHasTransparency || Part.MaterialColor.W < 1f || Part.HasColorAnimation);
        }

        // Rigid meshes use one identity bone for the shared lighting and material-alpha shader.
        // Ordinary opaque meshes without alpha can use BasicEffect directly.
        private void CreateLitRigidVertices(GraphicsDevice Device, MeshPart Part, SkinnedVertex[] ArrayLit, Texture2D Texture)
        {
            Part.LitVertices = new VertexBuffer(Device, SkinnedVertex.Declaration, ArrayLit.Length, BufferUsage.WriteOnly);
            Part.LitVertices.SetData(ArrayLit);
            Part.ShadowVertices = ArrayLit;
            Part.ColorMap = Texture;
            Part.Bones = new Matrix[1];
            Part.Bones[0] = Matrix.Identity;
            Part.BoneEffect = GetSharedBoneEffect();
        }

        // Cloning the shader copies all its parameters, a fraction of a millisecond that a model of a few thousand parts used to pay for each one.
        private SkinnedBoneEffect GetSharedBoneEffect()
        {
            if (SharedBoneEffect == null)
            {
                SharedBoneEffect = new SkinnedBoneEffect(ModelContent, GraphicsDevice, WhiteTexture, Vector3.One, 1f, LightingEffectAsset);
            }
            return SharedBoneEffect;
        }

        private static Color VertexTint(IList<System.Numerics.Vector4> Colors, int Vertex, System.Numerics.Vector4 BaseColor)
        {
            System.Numerics.Vector4 Tint = BaseColor;
            if (Colors != null && Vertex < Colors.Count)
            {
                System.Numerics.Vector4 VertexColor = Colors[Vertex];
                Tint = new System.Numerics.Vector4(VertexColor.X * BaseColor.X, VertexColor.Y * BaseColor.Y, VertexColor.Z * BaseColor.Z, VertexColor.W * BaseColor.W);
            }

            return new Color(Tint.X, Tint.Y, Tint.Z, Tint.W);
        }

        private static void FillRigidVertices(RigidVertex[] Vertices, IList<System.Numerics.Vector3> Positions, IList<System.Numerics.Vector3> Normals, IList<System.Numerics.Vector2> Uvs,
            IList<System.Numerics.Vector4> Colors, System.Numerics.Vector4 BaseColor, Vector2 UvScale, float UvRotation, Vector2 StaticOffset)
        {
            for (int V = 0; V < Vertices.Length; V++)
            {
                System.Numerics.Vector4 Tint = BaseColor;
                if (Colors != null && V < Colors.Count)
                {
                    System.Numerics.Vector4 VertexColor = Colors[V];
                    Tint = new System.Numerics.Vector4(VertexColor.X * BaseColor.X, VertexColor.Y * BaseColor.Y, VertexColor.Z * BaseColor.Z, VertexColor.W * BaseColor.W);
                }

                Vertices[V] = new RigidVertex
                {
                    Position = ToXna(Positions[V]),
                    Normal = NormalAt(Normals, V),
                    TextureCoordinate = GltfTextureCoordinates.Transform(UvAt(Uvs, V), UvScale, UvRotation, StaticOffset),
                    Color = new Color(Tint.X, Tint.Y, Tint.Z, Tint.W)
                };
            }
        }

        private static bool ReadBakedOcclusion(MeshPrimitive Primitive, RigidVertex[] ArrayVertices)
        {
            Accessor Occlusion = Primitive.GetVertexAccessor("_FOLIAGE_OCCLUSION");
            if (Occlusion == null || Occlusion.Count != ArrayVertices.Length)
            {
                return false;
            }

            IList<float> ArrayOcclusion = Occlusion.AsScalarArray();
            for (int V = 0; V < ArrayVertices.Length; V++)
            {
                ArrayVertices[V].Occlusion = ArrayOcclusion[V];
            }

            return true;
        }

        // The tree wind a generated tree writes for each vertex, or null when the primitive has none.
        private static Vector4[] ReadTreeWind(MeshPrimitive Primitive, int VertexCount)
        {
            Accessor Wind = Primitive.GetVertexAccessor(TreeWind.AttributeName);
            if (Wind == null || Wind.Count != VertexCount)
            {
                return null;
            }

            IList<System.Numerics.Vector4> ArraySourceWind = Wind.AsVector4Array();
            Vector4[] ArrayTreeWind = new Vector4[VertexCount];
            for (int V = 0; V < VertexCount; V++)
            {
                System.Numerics.Vector4 SourceWind = ArraySourceWind[V];
                ArrayTreeWind[V] = new Vector4(SourceWind.X, SourceWind.Y, SourceWind.Z, SourceWind.W);
            }

            return ArrayTreeWind;
        }

        private void LoadGltfMaterialAnimations(GltfSceneData ModelData)
        {
            UvTracks.Clear();
            ListMaterialColorAnimation.Clear();
            foreach (GltfMaterialAnimation MaterialAnimation in ModelData.ListMaterialAnimation)
            {
                if (MaterialAnimation.UvSampler != null)
                {
                    UvTracks.Add(MaterialAnimation.CreateUvAnimation());
                }
                if (MaterialAnimation.ColorSampler != null)
                {
                    ListMaterialColorAnimation.Add(MaterialAnimation.CreateColorAnimation());
                }
            }
        }

        private bool HasMaterialColorAnimation(int MaterialIndex)
        {
            foreach (GltfColorAnimation ColorAnimation in ListMaterialColorAnimation)
            {
                if (ColorAnimation.MaterialIndex == MaterialIndex)
                {
                    return true;
                }
            }
            return false;
        }

        private void ApplyMaterialColor(MeshPart Part)
        {
            Vector4 MaterialColor = Part.MaterialColor;
            foreach (GltfColorAnimation ColorAnimation in ListMaterialColorAnimation)
            {
                if (ColorAnimation.MaterialIndex == Part.MaterialIndex && ColorAnimation.AnimationIndex == ActiveAnimationIndex)
                {
                    MaterialColor = ColorAnimation.Sample(AnimationTime);
                    break;
                }
            }
            for (int V = 0; V < Part.ArraySourceVertexColor.Length; V++)
            {
                System.Numerics.Vector4 SourceColor = Part.ArraySourceVertexColor[V];
                Color VertexColor = new Color(SourceColor.X * MaterialColor.X, SourceColor.Y * MaterialColor.Y, SourceColor.Z * MaterialColor.Z, SourceColor.W * MaterialColor.W);
                if (Part.RigidSource != null)
                {
                    Part.RigidSource[V].Color = VertexColor;
                }
                if (Part.ShadowVertices != null)
                {
                    Part.ShadowVertices[V].Color = VertexColor;
                }
            }
            if (Part.RigidSource == null)
            {
                Part.Vertices.SetData(Part.ShadowVertices);
            }
            if (Part.LitVertices != null)
            {
                Part.LitVertices.SetData(Part.ShadowVertices);
            }
        }

        private bool MaterialScrolls(int MaterialIndex)
        {
            if (MaterialIndex < 0)
            {
                return false;
            }

            for (int U = 0; U < UvTracks.Count; U++)
            {
                if (UvTracks[U].MaterialIndex == MaterialIndex)
                {
                    return true;
                }
            }

            return false;
        }

        private bool TryGetAnimatedUvOffset(int MaterialIndex, out Vector2 Offset)
        {
            bool FoundAmbient = false;
            Vector2 Ambient = Vector2.Zero;
            for (int U = 0; U < UvTracks.Count; U++)
            {
                GltfUvAnimation Track = UvTracks[U];
                if (Track.MaterialIndex != MaterialIndex)
                {
                    continue;
                }

                bool UvOnly = Track.AnimationIndex >= 0 && Track.AnimationIndex < IsUvOnly.Length && IsUvOnly[Track.AnimationIndex];
                if (Track.AnimationIndex == ActiveAnimationIndex)
                {
                    double SampleTime = AnimationTime;
                    if (UvOnly && Track.AccumulateLoops)
                    {
                        SampleTime = UvAnimationTime;
                    }
                    Offset = Track.Sample(SampleTime);
                    return true;
                }

                if (!FoundAmbient && UvOnly && Track.AccumulateLoops)
                {
                    Ambient = Track.Sample(UvAnimationTime);
                    FoundAmbient = true;
                }
            }

            if (FoundAmbient)
            {
                Offset = Ambient;
                return true;
            }

            Offset = Vector2.Zero;
            return false;
        }

        private static VertexBuffer CreateRigidBuffer(GraphicsDevice Device, RigidVertex[] Vertices, bool Scrolls, MeshPart Part)
        {
            if (!Scrolls)
            {
                Part.Vertices = new VertexBuffer(Device, RigidVertex.Declaration, Vertices.Length, BufferUsage.WriteOnly);
                Part.Vertices.SetData(Vertices);
                return Part.Vertices;
            }

            Part.RigidSource = Vertices;
            Part.RigidScratch = new RigidVertex[Vertices.Length];
            Array.Copy(Vertices, Part.RigidScratch, Vertices.Length);
            Part.Vertices = new DynamicVertexBuffer(Device, RigidVertex.Declaration, Vertices.Length, BufferUsage.WriteOnly);
            Part.Vertices.SetData(Part.RigidScratch);
            return Part.Vertices;
        }

        private static void ApplyRigidUv(MeshPart Part, Vector2 Offset)
        {
            for (int R = 0; R < Part.RigidSource.Length; R++)
            {
                RigidVertex Vertex = Part.RigidSource[R];
                Vertex.TextureCoordinate += Offset;
                Part.RigidScratch[R] = Vertex;
            }

            Part.Vertices.SetData(Part.RigidScratch);
        }

        private Texture2D GetTexture(GraphicsDevice Device, SharpGLTF.Schema2.Texture Source, Dictionary<int, Texture2D> Textures, GltfPreparedModel PreparedModel)
        {
            if (Textures.TryGetValue(Source.LogicalIndex, out Texture2D Loaded))
            {
                return Loaded;
            }

            if (Source.PrimaryImage == null)
            {
                throw new InvalidDataException("Texture " + Source.LogicalIndex.ToString() + " has no image.");
            }

            string Name = string.IsNullOrWhiteSpace(Source.Name) ? "Texture " + Source.LogicalIndex.ToString() : Source.Name;
            GltfImage Image;
            if (SharedImages == null)
            {
                Image = new GltfImage(Device, Source.PrimaryImage.Content.Content.ToArray(), Name, ColorProcessing, AlphaCoverageReference);
                OwnedTextures.Add(Image.Texture);
            }
            else if (PreparedModel != null && PreparedModel.DicImages.TryGetValue(Source.LogicalIndex, out GltfPreparedImage PreparedImage))
            {
                Image = SharedImages.GetImage(PreparedImage, Name);
            }
            else
            {
                Image = SharedImages.GetImage(Source.PrimaryImage.Content.Content, Name, ColorProcessing, AlphaCoverageReference);
            }
            Loaded = Image.Texture;
            TextureHasHoles[Loaded] = Image.HasTransparency;
            DicTextureIsBlack[Loaded] = Image.IsBlack;
            Textures.Add(Source.LogicalIndex, Loaded);
            return Loaded;
        }

        private static Vector3 NormalAt(IList<System.Numerics.Vector3> Normals, int Vertex)
        {
            if (Normals == null || Vertex >= Normals.Count)
            {
                return Vector3.Up;
            }

            return ToXna(Normals[Vertex]);
        }

        private static Vector2 UvAt(IList<System.Numerics.Vector2> Uvs, int Vertex)
        {
            if (Uvs == null || Vertex >= Uvs.Count)
            {
                return Vector2.Zero;
            }

            return new Vector2(Uvs[Vertex].X, Uvs[Vertex].Y);
        }

        private static void SelectInfluences(IList<System.Numerics.Vector4> Joints, IList<System.Numerics.Vector4> JointsExtra, IList<System.Numerics.Vector4> Weights,
            IList<System.Numerics.Vector4> WeightsExtra, int Vertex, out int Index0, out int Index1, out int Index2, out int Index3, out float Weight0, out float Weight1, out float Weight2,
            out float Weight3)
        {
            int[] ArrayIndices = new int[8];
            float[] ArrayInfluence = new float[8];
            int Count = 0;
            if (Weights != null && Vertex < Weights.Count)
            {
                System.Numerics.Vector4 Weight = Weights[Vertex];
                System.Numerics.Vector4 Joint = Joints != null && Vertex < Joints.Count ? Joints[Vertex] : System.Numerics.Vector4.Zero;
                Count = AddInfluence(ArrayIndices, ArrayInfluence, Count, Joint.X, Weight.X);
                Count = AddInfluence(ArrayIndices, ArrayInfluence, Count, Joint.Y, Weight.Y);
                Count = AddInfluence(ArrayIndices, ArrayInfluence, Count, Joint.Z, Weight.Z);
                Count = AddInfluence(ArrayIndices, ArrayInfluence, Count, Joint.W, Weight.W);
            }

            if (WeightsExtra != null && Vertex < WeightsExtra.Count)
            {
                System.Numerics.Vector4 Weight = WeightsExtra[Vertex];
                System.Numerics.Vector4 Joint = JointsExtra != null && Vertex < JointsExtra.Count ? JointsExtra[Vertex] : System.Numerics.Vector4.Zero;
                Count = AddInfluence(ArrayIndices, ArrayInfluence, Count, Joint.X, Weight.X);
                Count = AddInfluence(ArrayIndices, ArrayInfluence, Count, Joint.Y, Weight.Y);
                Count = AddInfluence(ArrayIndices, ArrayInfluence, Count, Joint.Z, Weight.Z);
                Count = AddInfluence(ArrayIndices, ArrayInfluence, Count, Joint.W, Weight.W);
            }

            for (int I = 0; I < Count; I++)
            {
                int Best = I;
                for (int O = I + 1; O < Count; O++)
                {
                    if (ArrayInfluence[O] > ArrayInfluence[Best])
                    {
                        Best = O;
                    }
                }

                if (Best != I)
                {
                    float SwapWeight = ArrayInfluence[I];
                    ArrayInfluence[I] = ArrayInfluence[Best];
                    ArrayInfluence[Best] = SwapWeight;
                    int SwapIndex = ArrayIndices[I];
                    ArrayIndices[I] = ArrayIndices[Best];
                    ArrayIndices[Best] = SwapIndex;
                }
            }

            Index0 = Count > 0 ? ArrayIndices[0] : 0;
            Index1 = Count > 1 ? ArrayIndices[1] : 0;
            Index2 = Count > 2 ? ArrayIndices[2] : 0;
            Index3 = Count > 3 ? ArrayIndices[3] : 0;
            Weight0 = Count > 0 ? ArrayInfluence[0] : 1f;
            Weight1 = Count > 1 ? ArrayInfluence[1] : 0f;
            Weight2 = Count > 2 ? ArrayInfluence[2] : 0f;
            Weight3 = Count > 3 ? ArrayInfluence[3] : 0f;
            float Sum = Weight0 + Weight1 + Weight2 + Weight3;
            if (Sum > 0f)
            {
                Weight0 /= Sum;
                Weight1 /= Sum;
                Weight2 /= Sum;
                Weight3 /= Sum;
            }
        }

        private static int AddInfluence(int[] Indices, float[] Influence, int Count, float Joint, float Weight)
        {
            if (Count >= 8 || Weight <= 0f)
            {
                return Count;
            }

            Indices[Count] = (int)MathF.Round(Joint);
            Influence[Count] = Weight;
            return Count + 1;
        }

        protected static Matrix ToXna(System.Numerics.Matrix4x4 Source)
        {
            return new Matrix(Source.M11, Source.M12, Source.M13, Source.M14, Source.M21, Source.M22, Source.M23, Source.M24, Source.M31, Source.M32, Source.M33, Source.M34, Source.M41, Source.M42, Source.M43, Source.M44);
        }

        private static Vector3 ToXna(System.Numerics.Vector3 Source)
        {
            return new Vector3(Source.X, Source.Y, Source.Z);
        }

        // A skin can list more joints than the shader palette holds. Each primitive keeps the joints it actually uses.
        private static Matrix[] BonePalette(MeshPart Part, IReadOnlyList<System.Numerics.Matrix4x4> SkinMatrices)
        {
            if (Part.Bones == null || Part.BoneSource == null || Part.BoneSource.Length == 0)
            {
                return Part.Bones;
            }

            for (int B = 0; B < Part.BoneSource.Length; B++)
            {
                int Source = Part.BoneSource[B];
                if ((uint)Source < (uint)SkinMatrices.Count)
                {
                    Part.Bones[B] = ToXna(SkinMatrices[Source]);
                }
                else
                {
                    Part.Bones[B] = Matrix.Identity;
                }
            }

            return Part.Bones;
        }

        private static int PaletteSlot(Dictionary<int, int> Palette, List<int> Sources, int Joint)
        {
            int Slot;
            if (Palette.TryGetValue(Joint, out Slot))
            {
                return Slot;
            }

            if (Sources.Count >= SkinnedBoneEffect.MaxBones)
            {
                throw new InvalidDataException("A skinned primitive uses more than " + SkinnedBoneEffect.MaxBones.ToString() + " bones.");
            }

            Slot = Sources.Count;
            Palette.Add(Joint, Slot);
            Sources.Add(Joint);
            return Slot;
        }

        protected sealed class DrawableGroup
        {
            internal JointPoseCorrectives Correctives;
            public GltfAuthoredLod Detail;
            // The authored lower levels, from LOD1, each placed by RelativePose from the group's own node.
            public List<DrawableGroup> ListDetails;
            public Matrix RelativePose;
            public bool Skinned;
            public readonly List<MeshPart> Parts;

            public DrawableGroup()
            {
                Parts = new List<MeshPart>();
            }

        }

        protected sealed class MeshPart
        {
            public VertexBuffer Vertices;
            public VertexBuffer LitVertices;
            public IndexBuffer Indices;
            public BasicEffect BasicEffect;
            // The model's shared effect, which the model disposes.
            internal SkinnedBoneEffect BoneEffect;
            public AlphaTestEffect AlphaEffect;
            public int MaterialIndex = -1;
            public int LightmapTriangleStart = -1;
            public int PrimitiveCount;
            public bool Translucent;
            public bool HasColorAnimation;
            public bool HasBakedOcclusion;
            // The TreeWind values of each vertex, or null when the file has none.
            public Vector4[] ArrayTreeWind;
            public System.Numerics.Vector4[] ArraySourceVertexColor;
            public AlphaMode AlphaMode;
            public float AlphaCutoff;
            public Vector4 MaterialColor;
            public bool TextureHasTransparency;
            public bool TextureIsBlack;
            public bool VertexHasTransparency;
            public bool SplitAlphaPasses;
            public bool SkipOpaqueMaterialInBlendPass;
            public bool DoubleSided;
            public bool LitFromBothSides;
            public float SelfIllumination;
            public readonly GltfMaterialData Material;
            public readonly SamplerState TextureSampler;
            public bool WriteTranslucentDepth;
            public Vector3[] BindPositions;
            public int[] BoneSource;
            public Matrix[] Bones;
            public Texture2D ColorMap;
            public Texture2D EmissiveMap;
            public Vector3 EmissiveRadiance;
            // The material's tangent-space normal map, when the model loads normal maps and the material has one. Null otherwise.
            public Texture2D NormalMap;
            public SkinnedVertex[] ShadowVertices;
            public int[] ShadowIndices;
            public VertexPosition[] ShadowScratch;
            public RigidVertex[] RigidSource;
            public RigidVertex[] ArrayBindVertex;
            public RigidVertex[] RigidScratch;
            public Vector3[] MorphBasePosition;
            public Vector3[] MorphBaseNormal;
            public Vector3[][] MorphPositionDelta;
            public Vector3[][] MorphNormalDelta;
            public Vector3[] ArrayPosedPosition;
            public Vector3[] ArrayPosedNormal;

            public MeshPart(GltfMaterialData Material)
            {
                this.Material = Material;
                TextureSampler = Material.CreateTextureSampler();
            }

            public void Dispose()
            {
                if (TextureSampler != SamplerState.LinearWrap)
                {
                    TextureSampler.Dispose();
                }
                if (Vertices != null)
                {
                    Vertices.Dispose();
                }
                if (LitVertices != null)
                {
                    LitVertices.Dispose();
                }
                if (Indices != null)
                {
                    Indices.Dispose();
                }
                if (BasicEffect != null)
                {
                    BasicEffect.Dispose();
                }
                if (AlphaEffect != null)
                {
                    AlphaEffect.Dispose();
                }
            }

        }

        internal sealed class RigidGeometry
        {
            internal readonly RigidVertex[] ArrayVertices;
            internal readonly Vector3[] ArrayPositions;
            internal readonly SkinnedVertex[] ArrayLitVertices;
            internal readonly bool HasBakedOcclusion;
            internal readonly Vector4[] ArrayTreeWind;

            internal RigidGeometry(MeshPrimitive Primitive, GltfMeshData Geometry, GltfMaterialData Material, Vector2 Offset, bool Lit)
            {
                ArrayVertices = new RigidVertex[Geometry.Positions.Count];
                FillRigidVertices(ArrayVertices, Geometry.Positions, Geometry.Normals, Geometry.GetTextureCoordinates(Material.TextureCoordinate), Geometry.Colors, Material.Color, Material.UvScale, Material.UvRotation, Offset);
                HasBakedOcclusion = ReadBakedOcclusion(Primitive, ArrayVertices);
                ArrayTreeWind = ReadTreeWind(Primitive, ArrayVertices.Length);
                ArrayPositions = new Vector3[ArrayVertices.Length];
                if (Lit)
                {
                    ArrayLitVertices = new SkinnedVertex[ArrayVertices.Length];
                }
                for (int V = 0; V < ArrayVertices.Length; V++)
                {
                    RigidVertex Source = ArrayVertices[V];
                    ArrayPositions[V] = Source.Position;
                    if (Lit)
                    {
                        ArrayLitVertices[V] = new SkinnedVertex
                        {
                            Position = Source.Position,
                            Normal = Source.Normal,
                            TextureCoordinate = Source.TextureCoordinate,
                            BlendWeights = Vector4.UnitX,
                            Color = Source.Color
                        };
                    }
                }
            }
        }

        protected internal struct RigidVertex : IVertexType
        {
            public Vector3 Position;
            public Vector3 Normal;
            public Vector2 TextureCoordinate;
            public Color Color;
            public float Occlusion;

            public static readonly VertexDeclaration Declaration;

            VertexDeclaration IVertexType.VertexDeclaration => Declaration;

            static RigidVertex()
            {
                Declaration = new VertexDeclaration(new VertexElement(0, VertexElementFormat.Vector3, VertexElementUsage.Position, 0), new VertexElement(12, VertexElementFormat.Vector3, VertexElementUsage.Normal, 0), new VertexElement(24, VertexElementFormat.Vector2,
                    VertexElementUsage.TextureCoordinate, 0), new VertexElement(32, VertexElementFormat.Color, VertexElementUsage.Color, 0), new VertexElement(36, VertexElementFormat.Single, VertexElementUsage.Color, 1));
            }

        }

        protected internal struct SkinnedVertex : IVertexType
        {
            public Vector3 Position;
            public Vector3 Normal;
            public Vector2 TextureCoordinate;
            public Byte4 BlendIndices;
            public Vector4 BlendWeights;
            public Color Color;

            public static readonly VertexDeclaration Declaration;

            VertexDeclaration IVertexType.VertexDeclaration => Declaration;

            static SkinnedVertex()
            {
                Declaration = new VertexDeclaration(new VertexElement(0, VertexElementFormat.Vector3, VertexElementUsage.Position, 0), new VertexElement(12, VertexElementFormat.Vector3, VertexElementUsage.Normal, 0), new VertexElement(24, VertexElementFormat.Vector2,
                    VertexElementUsage.TextureCoordinate, 0), new VertexElement(32, VertexElementFormat.Byte4, VertexElementUsage.BlendIndices, 0), new VertexElement(36, VertexElementFormat.Vector4, VertexElementUsage.BlendWeight, 0), new VertexElement(52, VertexElementFormat.Color,
                    VertexElementUsage.Color, 0));
            }

        }
    }
}
