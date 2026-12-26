using SharpGLTF.Animations;

namespace ProjectEternity.Core.Graphics
{
    /// <summary>
    /// How strong a light of the file is over the time of an animation.
    /// </summary>
    public sealed class GltfLightAnimation
    {
        public readonly int AnimationIndex;
        public readonly int LightIndex;
        public readonly ICurveSampler<float> IntensitySampler;

        public GltfLightAnimation(int AnimationIndex, int LightIndex, ICurveSampler<float> IntensitySampler)
        {
            this.AnimationIndex = AnimationIndex;
            this.LightIndex = LightIndex;
            this.IntensitySampler = IntensitySampler;
        }
    }
}
