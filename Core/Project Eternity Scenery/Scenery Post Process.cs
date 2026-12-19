using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// The post-process a scenery's frame gets, as Unreal Engine 3's uber post-process applies it to a linear scene.
    /// A pixel is out of focus by its view depth's distance from FocusDistance over FocusInnerRadius, raised to FalloffExponent, up to MaxNearBlur
    /// in front of the focus and MaxFarBlur behind it; a radius of 0 puts every pixel at its full blur. A quarter-size copy of the scene, each pixel
    /// weighed by how far it is out of focus, plus BloomScale where a channel passes 1, is blurred by BlurKernelSize scene pixels and mixed back
    /// over the scene as far as each pixel is out of focus. Then the scene tones: the colour less Shadows, kept between 0 and 1, divided by
    /// HighLights, raised to MidTones and moved toward its luminance by Desaturation. Depths are in the scenery's units.
    /// </summary>
    public sealed class SceneryPostProcess
    {
        public readonly float BloomScale;
        public readonly float FalloffExponent;
        public readonly float BlurKernelSize;
        public readonly float MaxNearBlur;
        public readonly float MaxFarBlur;
        public readonly float FocusInnerRadius;
        public readonly float FocusDistance;
        public readonly Vector3 Shadows;
        public readonly Vector3 HighLights;
        public readonly Vector3 MidTones;
        public readonly float Desaturation;

        public SceneryPostProcess(float BloomScale, float FalloffExponent, float BlurKernelSize, float MaxNearBlur, float MaxFarBlur, float FocusInnerRadius, float FocusDistance,
            Vector3 Shadows, Vector3 HighLights, Vector3 MidTones, float Desaturation)
        {
            this.BloomScale = BloomScale;
            this.FalloffExponent = FalloffExponent;
            this.BlurKernelSize = BlurKernelSize;
            this.MaxNearBlur = MaxNearBlur;
            this.MaxFarBlur = MaxFarBlur;
            this.FocusInnerRadius = FocusInnerRadius;
            this.FocusDistance = FocusDistance;
            this.Shadows = Shadows;
            this.HighLights = HighLights;
            this.MidTones = MidTones;
            this.Desaturation = Desaturation;
        }
    }
}
