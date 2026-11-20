using System;
using Microsoft.Xna.Framework;
using SharpGLTF.Animations;

namespace ProjectEternity.Core.Graphics
{
    public sealed class GltfColorAnimation
    {
        public readonly int AnimationIndex;
        public readonly int MaterialIndex;
        private readonly ICurveSampler<System.Numerics.Vector4> Sampler;

        public GltfColorAnimation(int AnimationIndex, int MaterialIndex, ICurveSampler<System.Numerics.Vector4> Sampler)
        {
            this.AnimationIndex = AnimationIndex;
            this.MaterialIndex = MaterialIndex;
            this.Sampler = Sampler;
        }

        public Vector4 Sample(double Time)
        {
            System.Numerics.Vector4 Color = Sampler.GetPoint(Convert.ToSingle(Time));
            return new Vector4(Color.X, Color.Y, Color.Z, Color.W);
        }
    }
}
