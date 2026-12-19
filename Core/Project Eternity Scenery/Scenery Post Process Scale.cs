using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// What a scenery's own entry multiplies the blended post-process by: its bloom, its scene tones and its desaturation.
    /// </summary>
    public sealed class SceneryPostProcessScale
    {
        public readonly float BloomScale;
        public readonly Vector3 Shadows;
        public readonly Vector3 HighLights;
        public readonly Vector3 MidTones;
        public readonly float Desaturation;

        public SceneryPostProcessScale(float BloomScale, Vector3 Shadows, Vector3 HighLights, Vector3 MidTones, float Desaturation)
        {
            this.BloomScale = BloomScale;
            this.Shadows = Shadows;
            this.HighLights = HighLights;
            this.MidTones = MidTones;
            this.Desaturation = Desaturation;
        }
    }
}
