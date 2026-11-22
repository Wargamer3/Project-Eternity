using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Graphics.PackedVector;
using SharpGLTF.Animations;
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
        public Vector3 Emissive;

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
            Effect.DirectionalLight2.Enabled = false;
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

        protected readonly bool UndoReflectZ;
        private readonly bool Lamp;
        private readonly bool KeepMeshVertices;
        private readonly GltfImage.ColorProcessings ColorProcessing;
        protected readonly Matrix ReflectZ;
        protected readonly SceneInstance Scene;
        private readonly float[] Durations;
        protected readonly List<DrawableGroup> Groups;
        public readonly ContentManager ModelContent;
        public readonly GraphicsDevice GraphicsDevice;
        private readonly List<Texture2D> OwnedTextures;
        private readonly Dictionary<Texture2D, bool> TextureHasHoles;
        private readonly Dictionary<Texture2D, bool> DicTextureIsBlack;
        private readonly BlendState MaterialBlend;
        protected Texture2D WhiteTexture;
        private bool HasSkin;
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
            GraphicsDevice = Device;
            Groups = new List<DrawableGroup>();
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
            LightingEffectAsset = Options.SkinnedEffectAsset;
            if (LightingEffectAsset == null)
            {
                LightingEffectAsset = "Shaders/SkinnedBones";
            }
            ReflectZ = Options.ReflectZ ? Matrix.CreateScale(1f, 1f, -1f) : Matrix.Identity;

            GltfSceneData ModelData = new GltfSceneData(FilePath, Options);
            ModelRoot Root = ModelData.Root;
            Durations = ModelData.ArrayAnimationDuration;
            AnimationNames = ModelData.ListAnimationName;
            IsUvOnly = ModelData.ArrayUvOnlyAnimation;
            LoadGltfMaterialAnimations(ModelData);
            Scene = ModelData.CreateScene(true);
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
                        CreatePart(Device, Primitive, Skinned, DicTextures, Group, ModelData.GetMesh(Primitive), ModelData.GetMaterial(Primitive.Material));
                    }

                }
                if (AnimationNames.Count > 0)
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
                    return Durations[A];
                }
            }

            throw new ArgumentException("The glTF file has no animation named \"" + Name + "\".", nameof(Name));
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

            float Duration = Durations[ActiveAnimationIndex];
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

            AnimationTime = Math.Min(Seconds, Durations[ActiveAnimationIndex]);
            UvAnimationTime = AnimationTime;
            ApplyFrame();
        }

        public void Draw(Matrix View, Matrix Projection, Matrix World)
        {
            if (IsDisposed || Groups.Count == 0)
            {
                return;
            }

            GraphicsDevice Device = WhiteTexture.GraphicsDevice;
            Device.SamplerStates[0] = SamplerState.LinearWrap;
            bool ViewReflects = View.Determinant() < 0f;
            DrawParts(Device, View, Projection, World, ViewReflects, false);
            DrawParts(Device, View, Projection, World, ViewReflects, true);
        }

        public void DrawPass(Matrix View, Matrix Projection, Matrix World, bool Translucent)
        {
            if (IsDisposed || Groups.Count == 0)
            {
                return;
            }

            GraphicsDevice Device = WhiteTexture.GraphicsDevice;
            Device.SamplerStates[0] = SamplerState.LinearWrap;
            DrawParts(Device, View, Projection, World, View.Determinant() < 0f, Translucent);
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

            foreach (EffectTechnique ActiveTechnique in Effect.Techniques)
            {
                if (ActiveTechnique.Name == Name)
                {
                    return ActiveTechnique;
                }
            }

            return null;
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

        private void DrawParts(GraphicsDevice Device, Matrix View, Matrix Projection, Matrix World, bool ViewReflects, bool TranslucentPass)
        {
            PoseCorrectives();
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
                bool InverseCull = Drawable.Transform.FlipFaces ^ UndoReflectZ ^ ViewReflects ^ ReverseCulling;
                Matrix SkinnedWorld = ReflectZ * World;
                Matrix RigidWorld = Matrix.Identity;
                SkinnedTransform Skin = null;
                if (Group.Skinned)
                {
                    Skin = (SkinnedTransform)Drawable.Transform;
                }
                else
                {
                    RigidWorld = ToXna(((RigidTransform)Drawable.Transform).WorldMatrix) * SkinnedWorld;
                }

                foreach (MeshPart Part in Group.Parts)
                {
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
                        if (BothSides)
                        {
                            Cull = RasterizerState.CullNone;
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
                    bool LitRigid = CharacterDraw && !Group.Skinned || StrictRigidAlpha;
                    if (Group.Skinned || LitRigid)
                    {
                        Matrix[] ArrayPalette;
                        if (Group.Skinned)
                        {
                            ArrayPalette = BonePalette(Part, Skin.SkinMatrices);
                        }
                        else
                        {
                            Part.Bones[0] = ToXna(((RigidTransform)Drawable.Transform).WorldMatrix);
                            ArrayPalette = Part.Bones;
                        }

                        Part.BoneEffect.Prepare(SkinnedWorld, View, Projection, ArrayPalette);
                        Part.BoneEffect.SetMaterialAlpha(0, Part.AlphaCutoff, Vector4.One);
                        float AlphaTest = 1f;
                        if (TranslucentPass)
                        {
                            AlphaTest = 2f;
                        }
                        if (CharacterDraw)
                        {
                            Part.BoneEffect.SetCharacterLight(Light.Ambient, Light.Direction, Light.Color, Part.LitFromBothSides, AlphaTest, Part.SelfIllumination);
                        }
                        else if (Part.SplitAlphaPasses)
                        {
                            // Fully lit pixels stay in the first pass. The faded texels are the smoke and the shell edge.
                            Part.BoneEffect.SetCharacterLight(Vector3.One, Vector4.UnitY, Vector3.One, true, AlphaTest, 1f);
                        }
                        else
                        {
                            Part.BoneEffect.SetModelLight(Light);
                            int MaterialAlphaMode = 1;
                            if (Part.AlphaMode == AlphaMode.MASK)
                            {
                                MaterialAlphaMode = 2;
                            }
                            else if (Part.AlphaMode == AlphaMode.BLEND)
                            {
                                MaterialAlphaMode = 3;
                            }
                            Part.BoneEffect.SetMaterialAlpha(MaterialAlphaMode, Part.AlphaCutoff, Vector4.One);
                        }

                        ApplyMaterialParameters(Part.BoneEffect.MaterialEffect);
                        Part.BoneEffect.SetUvOffset(UvOffset);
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
            foreach (DrawableGroup Group in Groups)
            {
                foreach (MeshPart Part in Group.Parts)
                {
                    Part.Dispose();
                }
            }

            Groups.Clear();
            foreach (Texture2D Texture in OwnedTextures)
            {
                Texture.Dispose();
            }

            MaterialBlend.Dispose();
            OwnedTextures.Clear();
            WhiteTexture = null;
        }

        private void ApplyFrame()
        {
            Scene.Armature.SetAnimationFrame(ActiveAnimationIndex, (float)AnimationTime, false);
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
            for (int V = 0; V < ArrayVertices.Length; V++)
            {
                SkinnedVertex Vertex = ArrayVertices[V];
                Vertex.Position = MorphPoint(Part.MorphBasePosition[V], Part.MorphPositionDelta, V, Weights, Absolute);
                Vertex.Normal = MorphPoint(Part.MorphBaseNormal[V], Part.MorphNormalDelta, V, Weights, Absolute);
                if (Correctives != null)
                {
                    for (int W = 0; W < Correctives.ArrayWeights.Length; W++)
                    {
                        float Weight = Correctives.ArrayWeights[W];
                        if (Weight == 0f)
                        {
                            continue;
                        }
                        if (Part.MorphPositionDelta[W] != null)
                        {
                            Vertex.Position += Part.MorphPositionDelta[W][V] * Weight;
                        }
                        if (Part.MorphNormalDelta[W] != null)
                        {
                            Vertex.Normal += Part.MorphNormalDelta[W][V] * Weight;
                        }
                    }
                }
                float Length = Vertex.Normal.Length();
                if (Length > 0.0001f)
                {
                    Vertex.Normal /= Length;
                }

                ArrayVertices[V] = Vertex;
            }

            Part.Vertices.SetData(ArrayVertices);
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

        protected virtual EffectPassCollection GetRigidPasses(MeshPart Part, Matrix World, Matrix View, Matrix Projection)
        {
            if (Part.BasicEffect != null)
            {
                Light.SetEffectLighting(Part.BasicEffect);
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

        private MeshPart CreatePart(GraphicsDevice Device, MeshPrimitive Primitive, bool Skinned, Dictionary<int, Texture2D> Textures, DrawableGroup Group, GltfMeshData MeshData, GltfMaterialData MaterialData)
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
                Texture = GetTexture(Device, MaterialData.Texture, Textures);
            }

            bool VertexFade = false;
            if (Colors != null)
            {
                for (int C = 0; C < Colors.Count; C++)
                {
                    if (Colors[C].W < 0.999f)
                    {
                        VertexFade = true;
                        break;
                    }
                }
            }


            SharpGLTF.Memory.IAccessorArray<System.Numerics.Vector2> Uvs = MeshData.GetTextureCoordinates(MaterialData.TextureCoordinate);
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
                if (Part.MorphPositionDelta != null || Part.HasColorAnimation)
                {
                    Part.Vertices = new DynamicVertexBuffer(Device, SkinnedVertex.Declaration, ArrayVertices.Length, BufferUsage.WriteOnly);
                }
                else
                {
                    Part.Vertices = new VertexBuffer(Device, SkinnedVertex.Declaration, ArrayVertices.Length, BufferUsage.WriteOnly);
                }
                Part.Vertices.SetData(ArrayVertices);
                Part.ShadowVertices = ArrayVertices;
                Part.ColorMap = Texture;
                Part.BoneEffect = new SkinnedBoneEffect(ModelContent, Device, Texture, new Vector3(BaseColor.X, BaseColor.Y, BaseColor.Z), BaseColor.W, LightingEffectAsset);
            }
            else if (Mode == AlphaMode.MASK)
            {
                RigidVertex[] ArrayVertices = new RigidVertex[VertexCount];
                FillRigidVertices(ArrayVertices, Positions, Normals, Uvs, Colors, BaseColor, UvScale, UvRotation, StaticOffset);
                Part.BindPositions = new Vector3[ArrayVertices.Length];
                for (int V = 0; V < ArrayVertices.Length; V++)
                {
                    Part.BindPositions[V] = ArrayVertices[V].Position;
                }


                CaptureMorphs(Primitive, Part, ArrayVertices.Length);
                RememberMorphBase(Part, ArrayVertices.Length, Index => ArrayVertices[Index].Position, Index => ArrayVertices[Index].Normal);
                if (KeepMeshVertices)
                {
                    Part.ArrayBindVertex = ArrayVertices;
                }
                Part.Vertices = CreateRigidBuffer(Device, ArrayVertices, Scrolls || Part.MorphPositionDelta != null || Part.HasColorAnimation, Part);
                Part.AlphaEffect = new AlphaTestEffect(Device);
                Part.AlphaEffect.VertexColorEnabled = true;
                Part.AlphaEffect.Texture = Texture;
                Part.AlphaEffect.AlphaFunction = CompareFunction.GreaterEqual;
                Part.AlphaEffect.ReferenceAlpha = (int)Math.Clamp(AlphaCutoff * 255f, 0f, 255f);
                CreateLitRigidVertices(Device, Part, ArrayVertices, Texture, BaseColor);
            }
            else
            {
                RigidVertex[] ArrayVertices = new RigidVertex[VertexCount];
                FillRigidVertices(ArrayVertices, Positions, Normals, Uvs, Colors, BaseColor, UvScale, UvRotation, StaticOffset);

                Part.BindPositions = new Vector3[ArrayVertices.Length];
                for (int V = 0; V < ArrayVertices.Length; V++)
                {
                    Part.BindPositions[V] = ArrayVertices[V].Position;
                }


                Part.ColorMap = Texture;

                CaptureMorphs(Primitive, Part, ArrayVertices.Length);
                RememberMorphBase(Part, ArrayVertices.Length, Index => ArrayVertices[Index].Position, Index => ArrayVertices[Index].Normal);


                if (KeepMeshVertices)
                {
                    Part.ArrayBindVertex = ArrayVertices;
                }
                Part.Vertices = CreateRigidBuffer(Device, ArrayVertices, Scrolls || Part.MorphPositionDelta != null || Part.HasColorAnimation, Part);
                Part.BasicEffect = new BasicEffect(Device);
                Part.BasicEffect.LightingEnabled = true;
                Part.BasicEffect.VertexColorEnabled = true;
                Part.BasicEffect.TextureEnabled = true;
                Part.BasicEffect.PreferPerPixelLighting = true;
                Part.BasicEffect.EnableDefaultLighting();
                Part.BasicEffect.Texture = Texture;
                Part.BasicEffect.DiffuseColor = Vector3.One;


                CreateLitRigidVertices(Device, Part, ArrayVertices, Texture, BaseColor);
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
        private void CreateLitRigidVertices(GraphicsDevice Device, MeshPart Part, RigidVertex[] Source, Texture2D Texture, System.Numerics.Vector4 BaseColor)
        {
            if (!HasSkin && !Lamp && !RequiresMaterialAlphaShader(Part))
            {
                return;
            }

            SkinnedVertex[] ArrayLit = new SkinnedVertex[Source.Length];
            for (int S = 0; S < Source.Length; S++)
            {
                ArrayLit[S] = new SkinnedVertex
                {
                    Position = Source[S].Position,
                    Normal = Source[S].Normal,
                    TextureCoordinate = Source[S].TextureCoordinate,
                    BlendIndices = new Byte4(0, 0, 0, 0),
                    BlendWeights = new Vector4(1f, 0f, 0f, 0f),
                    Color = Source[S].Color
                };
            }

            Part.LitVertices = new VertexBuffer(Device, SkinnedVertex.Declaration, ArrayLit.Length, BufferUsage.WriteOnly);
            Part.LitVertices.SetData(ArrayLit);
            Part.ShadowVertices = ArrayLit;
            Part.ColorMap = Texture;
            Part.Bones = new Matrix[1];
            Part.Bones[0] = Matrix.Identity;
            Part.BoneEffect = new SkinnedBoneEffect(ModelContent, Device, Texture, new Vector3(BaseColor.X, BaseColor.Y, BaseColor.Z), BaseColor.W, LightingEffectAsset);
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

        private Texture2D GetTexture(GraphicsDevice Device, SharpGLTF.Schema2.Texture Source, Dictionary<int, Texture2D> Textures)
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
            GltfImage Image = new GltfImage(Device, Source.PrimaryImage.Content.Content.ToArray(), Name, ColorProcessing);
            Loaded = Image.Texture;
            TextureHasHoles[Loaded] = Image.HasTransparency;
            DicTextureIsBlack[Loaded] = Image.IsBlack;
            Textures.Add(Source.LogicalIndex, Loaded);
            OwnedTextures.Add(Loaded);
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
            internal SkinnedBoneEffect BoneEffect;
            public AlphaTestEffect AlphaEffect;
            public int MaterialIndex = -1;
            public int PrimitiveCount;
            public bool Translucent;
            public bool HasColorAnimation;
            public System.Numerics.Vector4[] ArraySourceVertexColor;
            public AlphaMode AlphaMode;
            public float AlphaCutoff;
            public Vector4 MaterialColor;
            public bool TextureHasTransparency;
            public bool TextureIsBlack;
            public bool VertexHasTransparency;
            public bool SplitAlphaPasses;
            public bool DoubleSided;
            public bool LitFromBothSides;
            public float SelfIllumination;
            public readonly GltfMaterialData Material;
            public bool WriteTranslucentDepth;
            public Vector3[] BindPositions;
            public int[] BoneSource;
            public Matrix[] Bones;
            public Texture2D ColorMap;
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

            public MeshPart(GltfMaterialData Material)
            {
                this.Material = Material;
            }

            public void Dispose()
            {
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
                if (BoneEffect != null)
                {
                    BoneEffect.Dispose();
                }
                if (AlphaEffect != null)
                {
                    AlphaEffect.Dispose();
                }
            }

        }

        protected struct RigidVertex : IVertexType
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

        protected struct SkinnedVertex : IVertexType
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
