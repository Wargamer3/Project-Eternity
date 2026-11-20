using System;
using Microsoft.Xna.Framework;
using SharpGLTF.Animations;

namespace ProjectEternity.Core.Graphics
{
    public sealed class GltfUvAnimation
    {
        public int AnimationIndex;
        public int MaterialIndex;
        public float Duration;
        public Vector2 LoopDelta;
        public bool AccumulateLoops;
        public ICurveSampler<System.Numerics.Vector2> Sampler;

        public Vector2 Sample(double Time)
        {
            double Loops = 0;
            if (AccumulateLoops)
            {
                Time = GltfTextureCoordinates.GetLoopTime(Time, Duration, out Loops);
            }
            System.Numerics.Vector2 Value = Sampler.GetPoint(Convert.ToSingle(Time));
            return GltfTextureCoordinates.GetLoopOffset(new Vector2(Value.X, Value.Y), LoopDelta, Loops);
        }
    }
}
