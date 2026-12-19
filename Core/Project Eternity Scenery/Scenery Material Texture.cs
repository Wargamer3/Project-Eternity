using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// A texture a material graph samples, with how its coordinates repeat.
    /// </summary>
    public sealed class SceneryMaterialTexture
    {
        public readonly Texture2D Texture;
        public readonly SamplerState Sampler;

        public SceneryMaterialTexture(Texture2D Texture, SamplerState Sampler)
        {
            this.Texture = Texture;
            this.Sampler = Sampler;
        }
    }
}
