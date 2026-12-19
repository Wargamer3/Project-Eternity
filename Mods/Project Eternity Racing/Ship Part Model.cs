using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// One model part of a ship, such as its wings. The part's ShipPaint material, white in the file, takes the ship's paint color;
    /// every material is multiplied by the tint, which darkens the hull with its burn.
    /// With a paint effect, the paint material is drawn with it instead, for the metallic look, the decal and the environment reflection; the decal only goes on the part that takes it.
    /// A metal material with its maps, the original's Generic_Mat, is drawn with the generic effect, for its normal map and highlight.
    /// A material with its own paint, such as a canopy's glass, is drawn with the paint effect in its own color.
    /// Both take the paint effect's wear. An unlit material, such as a lamp or a nozzle, is drawn with the glow effect, which the burn does not darken.
    /// A vampire's paint material is drawn with the vampire paint effect instead, as the original gives vampires VampirePaint_Mat.
    /// </summary>
    public class ShipPartModel : GltfModel
    {
        /// <summary>
        /// -1 when the part has no paint slot.
        /// </summary>
        private readonly int PaintMaterialIndex;
        /// <summary>
        /// The front, as the original's decal is laid on the front's paint.
        /// </summary>
        private readonly bool HasDecal;
        public Vector3 PaintColor;
        /// <summary>
        /// Null to draw the paint material with its basic effect.
        /// </summary>
        public ShipPartPaintEffect PaintEffect;
        /// <summary>
        /// Set on a vampire, whose paint material it draws; null otherwise.
        /// </summary>
        public ShipPartVampirePaintEffect VampirePaintEffect;
        /// <summary>
        /// The maps of the metal materials, by material index.
        /// </summary>
        private readonly Dictionary<int, ShipPartSurface> DicSurfaceByMaterial;
        private readonly ShipPartGenericEffect GenericEffect;
        /// <summary>
        /// The materials with their own paint, by material index.
        /// </summary>
        private readonly Dictionary<int, ShipPartFixedPaint> DicFixedPaintByMaterial;
        /// <summary>
        /// The unlit materials, by material index.
        /// </summary>
        private readonly Dictionary<int, ShipPartGlow> DicGlowByMaterial;
        private readonly ShipPartGlowEffect GlowEffect;

        public ShipPartModel(GraphicsDevice Device, ContentManager Content, string FilePath, int PaintMaterialIndex, bool HasDecal,
            Dictionary<int, ShipPartSurface> DicSurfaceByMaterial, ShipPartGenericEffect GenericEffect, Dictionary<int, ShipPartFixedPaint> DicFixedPaintByMaterial,
            Dictionary<int, ShipPartGlow> DicGlowByMaterial, ShipPartGlowEffect GlowEffect)
            : base(Device, Content, FilePath)
        {
            this.PaintMaterialIndex = PaintMaterialIndex;
            this.HasDecal = HasDecal;
            this.DicSurfaceByMaterial = DicSurfaceByMaterial;
            this.GenericEffect = GenericEffect;
            this.DicFixedPaintByMaterial = DicFixedPaintByMaterial;
            this.DicGlowByMaterial = DicGlowByMaterial;
            this.GlowEffect = GlowEffect;
            PaintColor = Vector3.One;
        }

        protected override EffectPassCollection GetRigidPasses(MeshPart Part, Matrix World, Matrix View, Matrix Projection)
        {
            EffectPassCollection Passes = base.GetRigidPasses(Part, World, View, Projection);
            if (Part.BasicEffect == null)
            {
                return Passes;
            }

            ShipPartGlow Glow;
            if (DicGlowByMaterial.TryGetValue(Part.Material.Index, out Glow))
            {
                return GlowEffect.GetPasses(World, View, Projection, Glow);
            }

            ShipPartSurface Surface;
            if (DicSurfaceByMaterial.TryGetValue(Part.Material.Index, out Surface))
            {
                if (PaintEffect == null)
                {
                    return GenericEffect.GetPasses(Part.BasicEffect, World, View, Projection, Tint, Surface, null, Vector3.One);
                }

                return GenericEffect.GetPasses(Part.BasicEffect, World, View, Projection, Tint, Surface, PaintEffect.Wear, PaintEffect.WearColor);
            }

            ShipPartFixedPaint FixedPaint;
            if (PaintEffect != null && DicFixedPaintByMaterial.TryGetValue(Part.Material.Index, out FixedPaint))
            {
                return PaintEffect.GetFixedPasses(Part.BasicEffect, World, View, Projection, Tint, FixedPaint);
            }

            if (Part.Material.Index != PaintMaterialIndex)
            {
                return Passes;
            }

            if (VampirePaintEffect != null)
            {
                return VampirePaintEffect.GetPasses(Part.BasicEffect, World, View, Projection);
            }

            if (PaintEffect != null)
            {
                return PaintEffect.GetPasses(Part.BasicEffect, World, View, Projection, LinearColor.FromDisplay(PaintColor) * Tint, Tint, HasDecal);
            }

            Part.BasicEffect.DiffuseColor = LinearColor.FromDisplay(PaintColor) * Tint;
            return Passes;
        }

        /// <summary>
        /// The pass of ShipSceneDepthDrawer: the part's opaque triangles at their node in the world, with the depth effect and the states the drawer set.
        /// A see-through material, such as a canopy's glass, writes no depth, as in the original, nor does a hidden one.
        /// </summary>
        protected override void DrawRigidDepth(GraphicsDevice Device, Effect Depth, MeshPart Part, Matrix Node, Matrix Instance, Matrix View, Matrix Projection)
        {
            if (Part.Translucent)
            {
                return;
            }

            ShipPartGlow Glow;
            if (DicGlowByMaterial.TryGetValue(Part.Material.Index, out Glow) && Glow.Kind == ShipPartGlow.Kinds.Hidden)
            {
                return;
            }

            Depth.Parameters["World"].SetValue(Node * Instance);
            Device.SetVertexBuffer(Part.Vertices);
            Device.Indices = Part.Indices;
            Depth.CurrentTechnique.Passes[0].Apply();
            Device.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, Part.PrimitiveCount);
        }
    }
}
