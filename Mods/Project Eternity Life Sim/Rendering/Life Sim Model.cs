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

        public LifeSimModel(GraphicsDevice Device, Microsoft.Xna.Framework.Content.ContentManager Content, string FilePath, bool ReflectZ)
            : this(Device, Content, FilePath, new GltfModelImportOptions { ReflectZ = ReflectZ, UseRigidLighting = true, SkinnedEffectAsset = LifeSimModelLighting.ShaderAsset })
        {
        }

        public LifeSimModel(GraphicsDevice Device, Microsoft.Xna.Framework.Content.ContentManager Content, string FilePath, GltfModelImportOptions Options)
            : base(Device, Content, FilePath, CopyImportOptions(Options))
        {
            RenderResources = LifeSimRenderResources.Get(Device, Content);
            foreach (DrawableGroup Group in Groups)
            {
                foreach (MeshPart Part in Group.Parts)
                {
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
                SkinnedEffectAsset = ShaderAsset,
                PrepareModel = SourceOptions.PrepareModel,
                ColorProcessing = GltfImage.ColorProcessings.ClearTransparent,
            };
        }

        public void CopyBodyContactTriangles(List<Vector3> ListTriangles, Matrix World, BoundingBox Bounds)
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
                    if (Part.TextureHasTransparency || Part.VertexHasTransparency || Part.MaterialColor.W < .999f)
                    {
                        continue;
                    }
                    CopyPartSurfaceTriangles(ListTriangles, Part, Drawable.Transform, World, Bounds);
                }
            }
        }

        public void SetWet(float Line, float Amount)
        {
            WetLine = Line;
            WetAmount = Amount;
        }

        protected override void ApplyMaterialParameters(Effect MaterialEffect)
        {
            RenderResources.Shadows.ApplyBody(MaterialEffect);
            MaterialEffect.Parameters["WetLine"].SetValue(WetLine);
            MaterialEffect.Parameters["WetAmount"].SetValue(WetAmount);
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
