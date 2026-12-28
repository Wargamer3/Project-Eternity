using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using Microsoft.Xna.Framework;
using System.Collections.Generic;
using SharpGLTF.Runtime;
using SharpGLTF.Schema2;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class LifeSimModel : GltfModel
    {
        private readonly LifeSimRenderResources RenderResources;
        private float WetLine;
        private float WetAmount;
        // The share of the model drawn, in a screen pattern: 1 draws all of it.
        private float BodyOpacity = 1f;
        // The texture each part has of its own, once another one was shown on some of them.
        private readonly Dictionary<MeshPart, Texture2D> DicOwnTextureByPart;
        // The lighting span and effect that last took the frame lighting: the model's other parts in that span keep it.
        private int AppliedLightingSpan;
        private Effect AppliedLightingEffect;

        public LifeSimModel(GraphicsDevice Device, Microsoft.Xna.Framework.Content.ContentManager Content, string FilePath, bool ReflectZ)
            : this(Device, Content, FilePath, new GltfModelImportOptions { ReflectZ = ReflectZ, UseRigidLighting = true, SkinnedEffectAsset = LifeSimModelLighting.ShaderAsset })
        {
        }

        public LifeSimModel(GraphicsDevice Device, Microsoft.Xna.Framework.Content.ContentManager Content, string FilePath, GltfModelImportOptions Options)
            : base(Device, Content, FilePath, CopyImportOptions(Options))
        {
            RenderResources = LifeSimRenderResources.Get(Device, Content);
            DicOwnTextureByPart = new Dictionary<MeshPart, Texture2D>();
            bool UsesLifeSimShader = Options.SkinnedEffectAsset == null || Options.SkinnedEffectAsset == LifeSimModelLighting.ShaderAsset;
            foreach (DrawableGroup Group in RenderDetailGroups())
            {
                foreach (MeshPart Part in Group.Parts)
                {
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
                PrepareModel = SourceOptions.PrepareModel,
                ColorProcessing = GltfImage.ColorProcessings.ClearTransparent,
                AlphaCoverageReference = SourceOptions.AlphaCoverageReference,
                LoadNormalMaps = SourceOptions.LoadNormalMaps,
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

        public void SetWet(float Line, float Amount)
        {
            WetLine = Line;
            WetAmount = Amount;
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
            int LightingSpan = RenderResources.GetSharedLightingSpan();
            if (LightingSpan == 0 || LightingSpan != AppliedLightingSpan || MaterialEffect != AppliedLightingEffect)
            {
                AppliedLightingSpan = LightingSpan;
                AppliedLightingEffect = MaterialEffect;
                RenderResources.Shadows.Apply(MaterialEffect);
                LampGlow.Apply(MaterialEffect);
                MaterialEffect.Parameters["FogEnabled"].SetValue(1f);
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

            MaterialEffect.Parameters["WetLine"].SetValue(WetLine);
            MaterialEffect.Parameters["WetAmount"].SetValue(WetAmount);
            MaterialEffect.Parameters["BodyOpacity"].SetValue(BodyOpacity);
        }

        protected override void ApplyPartLightmap(Effect MaterialEffect, int TriangleStart)
        {
            RenderResources.HouseLight.ApplyLightmap(MaterialEffect, TriangleStart);
        }

        // A part without a normal map keeps the normals of its mesh and has no shine.
        protected override void ApplyPartMaterial(Effect MaterialEffect, MeshPart Part)
        {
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
                LifeSimModelLighting.World.SetEffectLighting(Part.BasicEffect);
            }
            return Passes;
        }
    }
}
