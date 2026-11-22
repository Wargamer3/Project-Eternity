using System;
using Microsoft.Xna.Framework;
using SharpGLTF.Animations;
using SharpGLTF.Schema2;

namespace ProjectEternity.Core.Graphics
{
    public sealed class GltfMaterialAnimation
    {
        public readonly int AnimationIndex;
        public readonly int MaterialIndex;
        public readonly float AnimationDuration;
        public bool AccumulateUvLoops;
        public IAnimationSampler<System.Numerics.Vector2> UvSampler;
        public IAnimationSampler<System.Numerics.Vector4> ColorSampler;

        public GltfMaterialAnimation(int AnimationIndex, int MaterialIndex, float AnimationDuration)
        {
            this.AnimationIndex = AnimationIndex;
            this.MaterialIndex = MaterialIndex;
            this.AnimationDuration = AnimationDuration;
        }
        public GltfColorAnimation CreateColorAnimation()
        {
            return new GltfColorAnimation(AnimationIndex, MaterialIndex, ColorSampler.CreateCurveSampler(true));
        }

        public GltfUvAnimation CreateUvAnimation()
        {
            IAnimationSampler<System.Numerics.Vector2> Sampler = UvSampler;
            float Duration = 0f;
            if (Sampler.InterpolationMode == AnimationInterpolationMode.CUBICSPLINE)
            {
                foreach ((float Key, (System.Numerics.Vector2 TangentIn, System.Numerics.Vector2 Value, System.Numerics.Vector2 TangentOut) Value) Key in Sampler.GetCubicKeys())
                {
                    if (Key.Key > Duration)
                    {
                        Duration = Key.Key;
                    }
                }
            }
            else
            {
                foreach ((float Key, System.Numerics.Vector2 Value) Key in Sampler.GetLinearKeys())
                {
                    if (Key.Key > Duration)
                    {
                        Duration = Key.Key;
                    }
                }
            }


            if (float.IsNaN(Duration) || float.IsInfinity(Duration))
            {
                Duration = 0f;
            }


            if (!AccumulateUvLoops)
            {
                // A short material track holds its final key until the whole animation repeats.
                Duration = AnimationDuration;
            }
            ICurveSampler<System.Numerics.Vector2> Curve = Sampler.CreateCurveSampler(true);
            System.Numerics.Vector2 End = Curve.GetPoint(Duration);
            System.Numerics.Vector2 Start = Curve.GetPoint(0f);
            System.Numerics.Vector2 Delta = End - Start;
            GltfUvAnimation Track = new GltfUvAnimation();
            Track.AnimationIndex = AnimationIndex;
            Track.MaterialIndex = MaterialIndex;
            Track.Duration = Duration;
            Track.AccumulateLoops = AccumulateUvLoops;
            if (AccumulateUvLoops && !float.IsNaN(Delta.X) && !float.IsInfinity(Delta.X) && !float.IsNaN(Delta.Y) && !float.IsInfinity(Delta.Y))
            {
                Track.LoopDelta = new Vector2(Delta.X, Delta.Y);
            }
            Track.Sampler = Curve;
            return Track;
        }
    }
}
