using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The sparkles of healing water (CHealEffect): 32 cells of basefx00 that rise and fade once around the character, following it. Each starts
    /// 3 to 9 out on a random bearing, turns up to 5 degrees a tick about it and rises from 2 to 12 high by up to 0.3 a tick; its phase runs a
    /// half sine in 60 ticks, which carries it out to its radius and back and sets its alpha (128 x sine - 32). It is drawn 0.4 to 1 wide.
    /// </summary>
    public class DungeonHealEffect
    {
        public const int ParticleCount = 32;
        public const float PhaseStep = 0.052359879f;
        private const float MinimumRadius = 3f;
        private const float RadiusRange = 6f;
        private const float MaximumTurnStep = 0.034906585f * 5f;
        private const float MinimumSize = 0.4f;
        private const float SizeRange = 0.6f;
        private const float MinimumRise = 2f;
        private const float RiseRange = 10f;
        private const float RiseStep = 0.3f;
        private const float FullAlpha = 128f;
        private const float AlphaFloor = 32f;

        /// <summary>
        /// The cell of basefx00 each sparkle shows (BtSet3DCellModel's 0x10, 0, 0x20, 0x20).
        /// </summary>
        public static readonly Rectangle Source = new Rectangle(0x10, 0, 0x20, 0x20);

        private readonly Random Random;
        public readonly Vector3[] ArrayOffset;
        private readonly float[] ArrayAngle;
        private readonly float[] ArrayTurnStep;
        private readonly float[] ArrayRadius;
        public readonly float[] ArrayAlpha;
        public readonly float[] ArrayPhase;
        public readonly float[] ArraySize;
        public bool IsActive;

        public DungeonHealEffect()
        {
            Random = new Random();
            ArrayOffset = new Vector3[ParticleCount];
            ArrayAngle = new float[ParticleCount];
            ArrayTurnStep = new float[ParticleCount];
            ArrayRadius = new float[ParticleCount];
            ArrayAlpha = new float[ParticleCount];
            ArrayPhase = new float[ParticleCount];
            ArraySize = new float[ParticleCount];
            IsActive = false;
        }

        /// <summary>
        /// CHealEffect::Set: every sparkle starts again at phase 0.
        /// </summary>
        public void Start()
        {
            IsActive = true;
            for (int P = 0; P < ParticleCount; ++P)
            {
                ArrayRadius[P] = MinimumRadius + RadiusRange * (float)Random.NextDouble();
                ArrayAngle[P] = MathHelper.TwoPi * (float)Random.NextDouble() - MathHelper.Pi;
                ArrayTurnStep[P] = MaximumTurnStep * (float)Random.NextDouble();
                ArraySize[P] = MinimumSize + SizeRange * (float)Random.NextDouble();
                ArrayAlpha[P] = 0f;
                ArrayPhase[P] = 0f;
                ArrayOffset[P] = new Vector3(0f, MinimumRise + RiseRange * (float)Random.NextDouble(), 0f);
            }
        }

        /// <summary>
        /// CHealEffect::Step, once a tick: the effect ends once every sparkle has run its half sine.
        /// </summary>
        public void Update()
        {
            if (!IsActive)
            {
                return;
            }

            int ExpiredCount = 0;
            for (int P = 0; P < ParticleCount; ++P)
            {
                if (ArrayPhase[P] >= MathHelper.Pi)
                {
                    ++ExpiredCount;
                    continue;
                }

                float Rise = (float)Math.Sin(ArrayPhase[P]);
                ArrayPhase[P] += PhaseStep;
                ArrayAlpha[P] = Math.Max(0f, FullAlpha * Rise - AlphaFloor);
                ArrayAngle[P] += ArrayTurnStep[P];
                if (ArrayAngle[P] > MathHelper.Pi)
                {
                    ArrayAngle[P] -= MathHelper.TwoPi;
                }

                if (ArrayAngle[P] < -MathHelper.Pi)
                {
                    ArrayAngle[P] += MathHelper.TwoPi;
                }

                float Out = Rise * ArrayRadius[P];
                float Height = ArrayOffset[P].Y + RiseStep * (float)Random.NextDouble();
                ArrayOffset[P] = new Vector3(Out * (float)Math.Sin(ArrayAngle[P]), Height, Out * (float)Math.Cos(ArrayAngle[P]));
            }

            if (ExpiredCount == ParticleCount)
            {
                IsActive = false;
            }
        }

        public bool IsShown(int Particle)
        {
            return IsActive && ArrayPhase[Particle] < MathHelper.Pi;
        }
    }
}
