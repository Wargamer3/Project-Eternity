using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The powder that falls over the icon of a weapon repaired in the items' menu (CRepairEffect of menu/menudraw.cpp).
    /// </summary>
    public class RepairPowder
    {
        public const int GrainCount = 32;
        private const int GrainRange = 34;
        private const int LeftGrainEnd = 19;
        private const float GrainSpeed = 0.16f;
        private const float FallSpeed = 0.5f;
        private const float GrainFade = 1.7f;
        private const int LightFade = 2;

        /// <summary>
        /// The corner of the icon.
        /// </summary>
        public readonly Vector2 Place;
        public readonly Vector2[] ArrayGrain;
        public readonly float[] ArrayGrainAlpha;
        private readonly float[] ArrayGrainSpeed;
        public int LightAlpha;
        public bool IsFalling;

        public RepairPowder(Vector2 Place, Random PowderRandom)
        {
            this.Place = Place;
            ArrayGrain = new Vector2[GrainCount];
            ArrayGrainAlpha = new float[GrainCount];
            ArrayGrainSpeed = new float[GrainCount];
            LightAlpha = 0x80;
            IsFalling = true;
            for (int G = 0; G < GrainCount; ++G)
            {
                int Side = PowderRandom.Next(GrainRange);
                ArrayGrain[G] = Place + new Vector2(Side, (float)PowderRandom.NextDouble() * 40f - 22f);
                ArrayGrainAlpha[G] = 90f + (float)PowderRandom.NextDouble() * 20f;
                ArrayGrainSpeed[G] = (float)PowderRandom.NextDouble() * GrainSpeed;
                if (Side < LeftGrainEnd)
                {
                    ArrayGrainSpeed[G] = -ArrayGrainSpeed[G];
                }
            }
        }

        public void Step()
        {
            LightAlpha = Math.Max(0, LightAlpha - LightFade);
            IsFalling = false;
            for (int G = 0; G < GrainCount; ++G)
            {
                if (ArrayGrainAlpha[G] <= 0f)
                {
                    continue;
                }

                IsFalling = true;
                ArrayGrain[G] += new Vector2(ArrayGrainSpeed[G], FallSpeed);
                ArrayGrainAlpha[G] -= GrainFade;
            }
        }
    }
}
