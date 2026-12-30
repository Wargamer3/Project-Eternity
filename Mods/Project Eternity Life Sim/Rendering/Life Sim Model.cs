using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using SharpGLTF.Runtime;
using SharpGLTF.Schema2;
using SharpGLTF.Transforms;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class LifeSimModel : GltfModel
    {
        // The share of the light the ground gets that a body can show, for grass and earth.
        private const float GroundShine = 0.35f;

        private readonly LifeSimRenderResources RenderResources;
        // Turns a point of the mesh into its place on the body at rest, upright above its feet.
        private readonly Matrix RestPlace;
        private readonly bool HasSkeleton;
        private readonly bool ShowsMaterials;
        // Its water, as Wet Body.fxh reads it, and the size the body is drawn at.
        private Vector4 Wetness;
        private float WetScale;
        // The share of the model drawn, in a screen pattern: 1 draws all of it.
        private float BodyOpacity = 1f;
        // The texture each part has of its own, once another one was shown on some of them.
        private readonly Dictionary<MeshPart, Texture2D> DicOwnTextureByPart;
        // The effect the techniques under it belong to. The bones chose one of the first two: the one that fits the part takes its place.
        private Effect KnownEffect;
        private TechniquePair OpenPair;
        private TechniquePair SolidPair;
        private TechniquePair BodyPair;
        private TechniquePair SolidBodyPair;
        // The solid parts that are sent with all the copies of the model. Null until the first copy.
        private List<SolidGroup> ListSolidGroup;
        private List<SolidPart> ListSolidPart;
        private bool IsCopied;
        private bool OwnsOpenPart;
        // Null until the body holds something.
        private HandleHand LeftHandleHand;
        private HandleHand RightHandleHand;
        private int CopyTotal;
        // Its place among the models drawn together, given by the first copy. 0 until then.
        public int CopyOrder;

        public LifeSimModel(GraphicsDevice Device, Microsoft.Xna.Framework.Content.ContentManager Content, string FilePath, bool ReflectZ)
            : this(Device, Content, FilePath, new GltfModelImportOptions { ReflectZ = ReflectZ, UseRigidLighting = true, SkinnedEffectAsset = LifeSimModelLighting.ShaderAsset })
        {
        }

        public LifeSimModel(GraphicsDevice Device, Microsoft.Xna.Framework.Content.ContentManager Content, string FilePath, GltfModelImportOptions Options)
            : base(Device, Content, FilePath, CopyImportOptions(Options))
        {
            RenderResources = LifeSimRenderResources.Get(Device, Content);
            RestPlace = GetRestPlace();
            HasSkeleton = HasSkinned();
            ShowsMaterials = Options.LoadMaterialMaps && !HasSkeleton;
            DicOwnTextureByPart = new Dictionary<MeshPart, Texture2D>();
            bool UsesLifeSimShader = Options.SkinnedEffectAsset == null || Options.SkinnedEffectAsset == LifeSimModelLighting.ShaderAsset;
            foreach (DrawableGroup Group in RenderDetailGroups())
            {
                foreach (MeshPart Part in Group.Parts)
                {
                    // The alpha of a window that shines at night holds its number.
                    if (WindowPanes.HasNumbers(Part.Material, Part.VertexHasTransparency))
                    {
                        Part.VertexHasTransparency = false;
                    }

                    // The blended character pass clips every fully opaque texel in this shader.
                    Part.SkipOpaqueMaterialInBlendPass = UsesLifeSimShader && !Part.TextureHasTransparency && !Part.VertexHasTransparency
                        && Part.MaterialColor.W == 1f && !Part.HasColorAnimation;
                    if (Part.TextureHasTransparency || Part.VertexHasTransparency)
                    {
                        if (Group.Skinned && !(Part.TextureHasTransparency && Part.TextureIsBlack))
                        {
                            Part.SplitAlphaPasses = true;
                        }
                        else
                        {
                            Part.AlphaMode = AlphaMode.BLEND;
                            Part.Translucent = true;
                        }
                    }
                    if (Part.Translucent)
                    {
                        Part.DoubleSided = true;
                    }
                    if (Part.BasicEffect != null && Part.Translucent)
                    {
                        Part.BasicEffect.LightingEnabled = false;
                    }
                }
            }
        }

        // The bones of a body all give the same place at rest.
        private Matrix GetRestPlace()
        {
            Scene.Armature.SetPoseTransforms();
            foreach (DrawableInstance Drawable in Scene)
            {
                if (Drawable.Transform is SkinnedTransform)
                {
                    return ToXna(((SkinnedTransform)Drawable.Transform).SkinMatrices[0]) * GetStandingTurn();
                }
            }

            return Matrix.Identity;
        }

        // A few bodies lie on their back in their file and only stand once they move.
        private Matrix GetStandingTurn()
        {
            int Hips = SeatMotion.Find(Scene.Armature.LogicalNodes, "Hips");
            int Head = SeatMotion.Find(Scene.Armature.LogicalNodes, "Head");
            if (Hips < 0 || Head < 0)
            {
                return Matrix.Identity;
            }

            System.Numerics.Vector3 Up = Scene.Armature.LogicalNodes[Head].ModelMatrix.Translation - Scene.Armature.LogicalNodes[Hips].ModelMatrix.Translation;
            if (Math.Abs(Up.Z) <= Math.Abs(Up.Y))
            {
                return Matrix.Identity;
            }

            return Matrix.CreateRotationX(-MathHelper.PiOver2 * Math.Sign(Up.Z));
        }

        internal void UseMaterialSidedness()
        {
            foreach (DrawableGroup Group in RenderDetailGroups())
            {
                foreach (MeshPart Part in Group.Parts)
                {
                    Part.DoubleSided = Part.Material.DoubleSided;
                }
            }
        }

        // A placed model repeats its own motion: the turning sails of a mill, or the flames of a candle, which also glow. The motion starts where
        // the clock of the placed models has it, like its copy drawn from afar.
        internal void PlayPlacedMotion(double Seconds)
        {
            foreach (string PlacedMotion in AnimationNames)
            {
                if (PlacedMotion == TurningSurface.MotionName)
                {
                    PlayAnimation(PlacedMotion);
                    SetAnimationSeconds(Seconds % AnimationDuration(PlacedMotion));
                    return;
                }

                if (PlacedMotion != "Candle Flicker")
                {
                    continue;
                }

                PlayAnimation(PlacedMotion);
                foreach (DrawableGroup Group in Groups)
                {
                    foreach (MeshPart Part in Group.Parts)
                    {
                        if (Part.Translucent)
                        {
                            Part.SelfIllumination = 1f;
                        }
                    }
                }
                return;
            }
        }

        private static GltfModelImportOptions CopyImportOptions(GltfModelImportOptions SourceOptions)
        {
            string ShaderAsset = SourceOptions.SkinnedEffectAsset;
            if (ShaderAsset == null)
            {
                ShaderAsset = LifeSimModelLighting.ShaderAsset;
            }
            return new GltfModelImportOptions
            {
                ReflectZ = SourceOptions.ReflectZ,
                UseRigidLighting = SourceOptions.UseRigidLighting,
                KeepMeshVertices = SourceOptions.KeepMeshVertices,
                UseAuthoredLods = SourceOptions.UseAuthoredLods,
                SharedImages = SourceOptions.SharedImages,
                PreparedModel = SourceOptions.PreparedModel,
                DeferredMixamoClips = SourceOptions.DeferredMixamoClips,
                SkinnedEffectAsset = ShaderAsset,
                BoneEffect = SourceOptions.BoneEffect,
                PrepareModel = SourceOptions.PrepareModel,
                ColorProcessing = GltfImage.ColorProcessings.ClearTransparent,
                AlphaCoverageReference = SourceOptions.AlphaCoverageReference,
                LoadNormalMaps = SourceOptions.LoadNormalMaps,
                LoadMaterialMaps = SourceOptions.LoadMaterialMaps,
            };
        }

        public void CopyBodyContactTriangles(List<Vector3> ListTriangles, Matrix World, BoundingBox Bounds)
        {
            ListTriangles.Clear();
            PoseCorrectives();
            int G = 0;
            foreach (DrawableInstance SurfaceInstance in Scene)
            {
                DrawableGroup Group = Groups[G];
                G++;
                if (!SurfaceInstance.Transform.Visible)
                {
                    continue;
                }
                foreach (MeshPart Part in Group.Parts)
                {
                    if (Part.TextureHasTransparency || Part.VertexHasTransparency || Part.MaterialColor.W < .999f)
                    {
                        continue;
                    }
                    CopyPartSurfaceTriangles(ListTriangles, Part, SurfaceInstance.Transform, World, Bounds);
                }
            }
        }

        // The hand of a body as it holds a weapon.
        public HandleHand GetHandleHand(bool IsLeft)
        {
            if (LeftHandleHand == null)
            {
                LeftHandleHand = new HandleHand(Armature, true);
                RightHandleHand = new HandleHand(Armature, false);
            }

            if (IsLeft)
            {
                return LeftHandleHand;
            }

            return RightHandleHand;
        }

        public LifeSimRenderResources GetRenderResources()
        {
            return RenderResources;
        }

        public void SetWet(BodyWetness Water, float BodyScale)
        {
            Wetness = new Vector4(Water.Line, Water.Amount, Water.DampLine, Water.Dampness);
            WetScale = BodyScale;
        }

        public void SetOpacity(float Opacity)
        {
            BodyOpacity = Opacity;
        }

        // The name of each material by its index in the file; empty for one without a name or that no part shows.
        public List<string> GetMaterialNames()
        {
            List<string> ListMaterialName = new List<string>();
            foreach (DrawableGroup Group in RenderDetailGroups())
            {
                foreach (MeshPart Part in Group.Parts)
                {
                    while (ListMaterialName.Count <= Part.MaterialIndex)
                    {
                        ListMaterialName.Add(string.Empty);
                    }

                    if (Part.MaterialIndex >= 0)
                    {
                        ListMaterialName[Part.MaterialIndex] = Part.Material.Name;
                    }
                }
            }

            return ListMaterialName;
        }

        // Shows other textures on the materials with those indexes, and their own on the others; null gives every material its own.
        public void ShowMaterialTextures(IReadOnlyDictionary<int, Texture2D> DicTextureByMaterial)
        {
            foreach (DrawableGroup Group in RenderDetailGroups())
            {
                foreach (MeshPart Part in Group.Parts)
                {
                    if (!DicOwnTextureByPart.ContainsKey(Part))
                    {
                        DicOwnTextureByPart.Add(Part, Part.ColorMap);
                    }

                    if (DicTextureByMaterial != null && DicTextureByMaterial.TryGetValue(Part.MaterialIndex, out Texture2D ReplacementTexture))
                    {
                        Part.ColorMap = ReplacementTexture;
                    }
                    else
                    {
                        Part.ColorMap = DicOwnTextureByPart[Part];
                    }
                }
            }
        }

        protected override void ApplyMaterialParameters(Effect MaterialEffect)
        {
            if (!RenderResources.IsLit(MaterialEffect))
            {
                RenderResources.NoteLit(MaterialEffect);
                RenderResources.Shadows.Apply(MaterialEffect);
                LampGlow.Apply(MaterialEffect);
                MaterialEffect.Parameters["FogEnabled"].SetValue(1f);
                MaterialEffect.Parameters["GroundShare"].SetValue(SkyDraw.GroundShare);
                MaterialEffect.Parameters["Daylight"].SetValue(MathHelper.Clamp(SkyDraw.SunDirection.Y * 1.6f + 0.05f, 0f, 1f));
                MaterialEffect.Parameters["SkyZenith"].SetValue(SkyDraw.ZenithColor);
                MaterialEffect.Parameters["SkyHorizon"].SetValue(SkyDraw.FogColor);
                MaterialEffect.Parameters["SkyGround"].SetValue((SkyDraw.SkyAmbient + SkyDraw.FillColor) * SkyDraw.GroundShare * GroundShine);
                RenderResources.HouseLight.Apply(MaterialEffect);
                if (RenderResources.SceneLight.IsShown)
                {
                    RenderResources.SceneLight.Apply(MaterialEffect);
                }
            }
            else
            {
                RenderResources.Shadows.ApplySamplers(MaterialEffect.GraphicsDevice);
            }

            MaterialEffect.Parameters["Wetness"].SetValue(Wetness);
            if (Wetness.Y > 0f || Wetness.W > 0f)
            {
                MaterialEffect.Parameters["WetPlace"].SetValue(RestPlace * Matrix.CreateScale(WetScale));
            }

            MaterialEffect.Parameters["BodyOpacity"].SetValue(BodyOpacity);
        }

        protected override void ApplyPartLightmap(Effect MaterialEffect, int TriangleStart)
        {
            RenderResources.HouseLight.ApplyLightmap(MaterialEffect, TriangleStart);
            if (RenderResources.SceneLight.HidesHouseLight())
            {
                BakedLightParameters.Select(MaterialEffect, 0, 0);
            }
        }

        // A part without a normal map keeps the normals of its mesh and has no shine.
        protected override void ApplyPartMaterial(Effect MaterialEffect, MeshPart Part)
        {
            // What a body holds shows its materials the same way.
            bool IsBody = HasSkeleton || ShowsMaterials;
            UseTechnique(MaterialEffect, Part.SkipOpaqueMaterialInBlendPass && BodyOpacity >= 1f, IsBody);
            if (IsBody)
            {
                MaterialEffect.Parameters["SurfaceRoughness"].SetValue(Part.Material.Roughness);
                // The file of a body without a map often leaves this out, which would make it all metal.
                float Metalness = 0f;
                if (ShowsMaterials)
                {
                    Metalness = Part.Material.Metalness;
                }

                MaterialEffect.Parameters["SurfaceMetalness"].SetValue(Metalness);
                MaterialEffect.Parameters["HasMaterialMap"].SetValue(Part.MaterialMap != null);
                MaterialEffect.Parameters["MaterialMap"].SetValue(Part.MaterialMap);
            }

            if (Part.NormalMap == null)
            {
                MaterialEffect.Parameters["NormalStrength"].SetValue(0f);
                return;
            }

            MaterialEffect.Parameters["NormalStrength"].SetValue(1f);
            MaterialEffect.Parameters["NormalMap"].SetValue(Part.NormalMap);
            MaterialEffect.Parameters["SurfaceRoughness"].SetValue(Part.Material.Roughness);
        }

        protected override EffectPassCollection GetRigidPasses(MeshPart Part, Matrix World, Matrix View, Matrix Projection)
        {
            EffectPassCollection Passes = base.GetRigidPasses(Part, World, View, Projection);
            if (Part.BasicEffect != null)
            {
                LifeSimModelLighting.ShownWorld.SetEffectLighting(Part.BasicEffect);
            }
            return Passes;
        }

        private void UseTechnique(Effect MaterialEffect, bool IsSolid, bool IsBody)
        {
            if (MaterialEffect != KnownEffect)
            {
                KnownEffect = MaterialEffect;
                OpenPair = new TechniquePair(MaterialEffect, "Skinned");
                SolidPair = new TechniquePair(MaterialEffect, "Solid");
                BodyPair = new TechniquePair(MaterialEffect, "Body");
                SolidBodyPair = new TechniquePair(MaterialEffect, "SolidBody");
            }

            // Another shader only has the first pair.
            if (SolidPair.Whole == null)
            {
                return;
            }

            bool HasFewBones = MaterialEffect.CurrentTechnique == OpenPair.Few;
            if (IsBody)
            {
                if (IsSolid)
                {
                    MaterialEffect.CurrentTechnique = SolidBodyPair.Get(HasFewBones);
                }
                else
                {
                    MaterialEffect.CurrentTechnique = BodyPair.Get(HasFewBones);
                }
            }
            else if (IsSolid)
            {
                MaterialEffect.CurrentTechnique = SolidPair.Get(HasFewBones);
            }
        }

        // The same drawing with the large palette of bones and with the small one.
        private sealed class TechniquePair
        {
            public readonly EffectTechnique Whole;
            public readonly EffectTechnique Few;

            public TechniquePair(Effect MaterialEffect, string Name)
            {
                Whole = MaterialEffect.Techniques[Name + "Bones"];
                Few = MaterialEffect.Techniques[Name + "FewBones"];
            }

            public EffectTechnique Get(bool HasFewBones)
            {
                if (HasFewBones)
                {
                    return Few;
                }

                return Whole;
            }
        }

        // The solid parts of one level of detail of a group, and where its copies stand in the picture being drawn.
        private sealed class SolidLevel
        {
            public readonly Matrix Node;
            public readonly bool HasSolidPart;
            public readonly List<PlacedCopy> ListCopy;
            public int FirstCopy;
            public int CopyCount;

            public SolidLevel(Matrix Node, DrawableGroup Group)
            {
                this.Node = Node;
                ListCopy = new List<PlacedCopy>();
                foreach (MeshPart Part in Group.Parts)
                {
                    if (IsSolid(Part))
                    {
                        HasSolidPart = true;
                    }
                }
            }
        }

        private sealed class SolidPart
        {
            public readonly SolidLevel Level;
            public readonly MeshPart Part;

            public SolidPart(SolidLevel Level, MeshPart Part)
            {
                this.Level = Level;
                this.Part = Part;
            }
        }

        // One group of the model with its levels, the full one first.
        private sealed class SolidGroup
        {
            public readonly GltfAuthoredLod Detail;
            public readonly List<SolidLevel> ListLevel;

            public SolidGroup(GltfAuthoredLod Detail)
            {
                this.Detail = Detail;
                ListLevel = new List<SolidLevel>();
            }
        }

        // A model that never moves by itself can be sent with all its copies.
        public bool CanBeCopied()
        {
            if (ListSolidGroup == null)
            {
                ListSolidGroup = new List<SolidGroup>();
                ListSolidPart = new List<SolidPart>();
                IsCopied = CharacterDraw && !HasMorphs && AnimationNames.Count == 0 && Scene != null && !HasSkeleton;
                if (IsCopied)
                {
                    GatherSolidGroups();
                }
            }

            return IsCopied;
        }

        private static Matrix CopyRigidWorldMatrix(DrawableInstance Drawable)
        {
            RigidTransform Transform = (RigidTransform)Drawable.Transform;
            return ToXna(Transform.WorldMatrix);
        }

        private void GatherSolidGroups()
        {
            int GroupIndex = 0;
            foreach (DrawableInstance PlacedInstance in Scene)
            {
                DrawableGroup Group = Groups[GroupIndex];
                GroupIndex++;
                Matrix Node = CopyRigidWorldMatrix(PlacedInstance) * ReflectZ;
                SolidGroup Solid = new SolidGroup(Group.Detail);
                AddLevel(Solid, Node, Group);
                if (Group.Detail != null)
                {
                    foreach (DrawableGroup DetailGroup in Group.ListDetails)
                    {
                        AddLevel(Solid, DetailGroup.RelativePose * Node, DetailGroup);
                    }
                }

                ListSolidGroup.Add(Solid);
            }
        }

        private void AddLevel(SolidGroup Solid, Matrix Node, DrawableGroup Group)
        {
            SolidLevel Level = new SolidLevel(Node, Group);
            Solid.ListLevel.Add(Level);
            foreach (MeshPart Part in Group.Parts)
            {
                if (IsSolid(Part))
                {
                    AddSolidPart(new SolidPart(Level, Part));
                }
                else
                {
                    OwnsOpenPart = true;
                }
            }
        }

        // The parts with the same surface follow each other, so that it is given to the shader once.
        private void AddSolidPart(SolidPart Added)
        {
            for (int P = ListSolidPart.Count - 1; P >= 0; P--)
            {
                if (HasSameSurface(ListSolidPart[P].Part, Added.Part))
                {
                    ListSolidPart.Insert(P + 1, Added);
                    return;
                }
            }

            ListSolidPart.Add(Added);
        }

        private static bool HasSameSurface(MeshPart FirstPart, MeshPart SecondPart)
        {
            bool HasSameMaps = FirstPart.ColorMap == SecondPart.ColorMap && FirstPart.NormalMap == SecondPart.NormalMap && FirstPart.EmissiveMap == SecondPart.EmissiveMap;
            bool ShinesTheSame = FirstPart.EmissiveRadiance == SecondPart.EmissiveRadiance && FirstPart.SelfIllumination == SecondPart.SelfIllumination
                && FirstPart.Material.Unlit == SecondPart.Material.Unlit && FirstPart.Material.Roughness == SecondPart.Material.Roughness;
            return HasSameMaps && ShinesTheSame && FirstPart.TextureSampler == SecondPart.TextureSampler && FirstPart.DoubleSided == SecondPart.DoubleSided;
        }

        // Some of its parts have holes or glass, and are drawn after the solid ones.
        public bool HasOpenParts()
        {
            return OwnsOpenPart;
        }

        public bool HasCopies()
        {
            return CopyTotal > 0;
        }

        public int GetCopyCount()
        {
            return CopyTotal;
        }

        public void AddCopy(Matrix World, Matrix View, Matrix Projection, int AuthoredLod, Vector3 LightShare, float Volume, float HouseNumber)
        {
            foreach (SolidGroup Group in ListSolidGroup)
            {
                SolidLevel Level = Group.ListLevel[0];
                if (Group.Detail != null)
                {
                    int Shown = AuthoredLod;
                    if (Shown == AutomaticLod)
                    {
                        Shown = Group.Detail.Level(Level.Node * World, View, Projection);
                    }

                    if (Shown < 0)
                    {
                        continue;
                    }

                    Level = Group.ListLevel[System.Math.Min(Shown, Group.ListLevel.Count - 1)];
                }

                if (Level.HasSolidPart)
                {
                    Level.ListCopy.Add(new PlacedCopy(Level.Node * World, LightShare, Volume, HouseNumber));
                    CopyTotal++;
                }
            }
        }

        // Moves the copies to the list that goes to the graphics card, from First on. Returns the place after the last one.
        public int TakeCopies(PlacedCopy[] ArrayCopy, int First)
        {
            foreach (SolidGroup Group in ListSolidGroup)
            {
                foreach (SolidLevel Level in Group.ListLevel)
                {
                    Level.FirstCopy = First;
                    Level.CopyCount = Level.ListCopy.Count;
                    Level.ListCopy.CopyTo(ArrayCopy, First);
                    Level.ListCopy.Clear();
                    First += Level.CopyCount;
                }
            }

            CopyTotal = 0;
            return First;
        }

        // The depth of the model without its glass, or anything else to see through.
        public void DrawSolidDepth(Effect Depth, Matrix ViewProjection, Matrix World)
        {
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
                    if (!Part.Translucent)
                    {
                        DrawPartDepth(Depth.GraphicsDevice, Depth, Part, Drawable.Transform, World, ViewProjection, Matrix.Identity);
                    }
                }
            }
        }

        // The depth of the copies alone. The pass that does it is applied before.
        public void DrawCopyDepths(GraphicsDevice Device, VertexBuffer Copies)
        {
            Device.BlendState = FarGround.DepthOnly;
            Device.DepthStencilState = DepthStencilState.Default;
            foreach (SolidPart Solid in ListSolidPart)
            {
                SolidLevel Level = Solid.Level;
                if (Level.CopyCount == 0)
                {
                    continue;
                }

                SetSides(Device, Solid.Part);
                SendCopies(Device, Solid.Part, Level, Copies);
            }
        }

        private void SetSides(GraphicsDevice Device, MeshPart Part)
        {
            if (BothSides || Part.DoubleSided)
            {
                Device.RasterizerState = RasterizerState.CullNone;
            }
            else
            {
                Device.RasterizerState = RasterizerState.CullClockwise;
            }
        }

        private static void SendCopies(GraphicsDevice Device, MeshPart Part, SolidLevel Level, VertexBuffer Copies)
        {
            Device.SetVertexBuffers(new VertexBufferBinding(Part.LitVertices), new VertexBufferBinding(Copies, Level.FirstCopy, 1));
            Device.Indices = Part.Indices;
            Device.DrawInstancedPrimitives(Microsoft.Xna.Framework.Graphics.PrimitiveType.TriangleList, 0, 0, Part.PrimitiveCount, Level.CopyCount);
        }

        public void DrawCopies(GraphicsDevice Device, Effect Shade, EffectPass CopiesPass, VertexBuffer Copies)
        {
            Device.BlendState = BlendState.Opaque;
            Device.DepthStencilState = DepthStencilState.Default;
            MeshPart PreviousPart = null;
            foreach (SolidPart Solid in ListSolidPart)
            {
                SolidLevel Level = Solid.Level;
                if (Level.CopyCount == 0)
                {
                    continue;
                }

                MeshPart Part = Solid.Part;
                if (PreviousPart == null || !HasSameSurface(PreviousPart, Part))
                {
                    ApplyCopiedPart(Shade, Part);
                    CopiesPass.Apply();
                    Device.SamplerStates[0] = Part.TextureSampler;
                    SetSides(Device, Part);
                    PreviousPart = Part;
                }

                SendCopies(Device, Part, Level, Copies);
            }
        }

        private static void ApplyCopiedPart(Effect Shade, MeshPart Part)
        {
            float Illumination = Part.SelfIllumination;
            if (Part.Material.Unlit)
            {
                Illumination = 1f;
            }

            Shade.Parameters["SelfIllumination"].SetValue(Illumination);
            Shade.Parameters["DiffuseTexture"].SetValue(Part.ColorMap);
            Shade.Parameters["EmissiveMap"].SetValue(Part.EmissiveMap);
            Shade.Parameters["MaterialEmissive"].SetValue(Part.EmissiveRadiance);
            if (Part.NormalMap == null)
            {
                Shade.Parameters["NormalStrength"].SetValue(0f);
                return;
            }

            Shade.Parameters["NormalStrength"].SetValue(1f);
            Shade.Parameters["NormalMap"].SetValue(Part.NormalMap);
            Shade.Parameters["SurfaceRoughness"].SetValue(Part.Material.Roughness);
        }
    }
}
