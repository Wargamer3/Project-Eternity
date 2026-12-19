using System.Collections.Generic;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// How a scenery primitive is drawn: the graph its pixels run, the textures its samples read by slot, the cube map its cube samples read
    /// or null, how it blends, whether it is lit, the opacity mask under which a masked material discards a pixel, whether both faces are drawn,
    /// and the planar reflection its render target samples read, or null for black.
    /// </summary>
    public sealed class SceneryMaterial
    {
        public enum BlendModes { Opaque, Masked, Translucent, Additive, Modulate }

        public readonly SceneryMaterialGraph Graph;
        public readonly List<SceneryMaterialTexture> ListTexture;
        public readonly TextureCube Environment;
        public readonly BlendModes BlendMode;
        public readonly bool IsUnlit;
        public readonly float OpacityMaskClipValue;
        public readonly bool IsTwoSided;
        public readonly SceneryReflection Reflection;

        public SceneryMaterial(SceneryMaterialGraph Graph, List<SceneryMaterialTexture> ListTexture, TextureCube Environment, BlendModes BlendMode, bool IsUnlit,
            float OpacityMaskClipValue, bool IsTwoSided, SceneryReflection Reflection)
        {
            this.Graph = Graph;
            this.ListTexture = ListTexture;
            this.Environment = Environment;
            this.BlendMode = BlendMode;
            this.IsUnlit = IsUnlit;
            this.OpacityMaskClipValue = OpacityMaskClipValue;
            this.IsTwoSided = IsTwoSided;
            this.Reflection = Reflection;
        }
    }
}
