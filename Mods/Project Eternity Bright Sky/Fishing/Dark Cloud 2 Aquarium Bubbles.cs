using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A column of bubbles of the aquarium (CBubble in menu/menuaqua.cpp): each one rises faster and wider the higher it is, bursts under the surface and
    /// starts again from the bottom, unless the column is the one a dead fish leaves.
    /// </summary>
    public class DarkCloud2AquariumBubbles
    {
        public class Bubble
        {
            public Vector3 Position;
            public float DriftX;
            public float DriftZ;
            public float Phase;
            public int Pattern;
            public float Alpha;
            public bool IsBursting;
            public bool IsGone;

            public Bubble()
            {
                Position = Vector3.Zero;
                DriftX = 0f;
                DriftZ = 0f;
                Phase = 0f;
                Pattern = 0;
                Alpha = 0f;
                IsBursting = false;
                IsGone = true;
            }
        }

        private const float SurfaceHeight = 47f;
        private const float FullAlpha = 32f;
        private const float PhaseStep = MathHelper.Pi / 20f;
        private const int PatternCount = 5;

        /// <summary>
        /// up_tbl and amptbl: how fast each kind of bubble rises, and how wide it swings along X and Z.
        /// </summary>
        private static readonly float[] ArrayRise = { 0.05f, 0.1f, 0.15f, 0.2f, 0.25f };
        private static readonly float[] ArraySwingX = { 0.02f, 0.01f, 0.04f, 0.02f, 0.01f };
        private static readonly float[] ArraySwingZ = { 0.02f, 0.02f, 0.01f, 0.01f, 0.04f };

        public readonly Bubble[] ArrayBubble;
        private readonly Vector3 Origin;
        private readonly bool IsOnce;
        private readonly Random BubbleRandom;

        public DarkCloud2AquariumBubbles(Vector3 Origin, int Count, bool IsOnce, Random BubbleRandom)
        {
            this.Origin = Origin;
            this.IsOnce = IsOnce;
            this.BubbleRandom = BubbleRandom;
            ArrayBubble = new Bubble[Count];
            for (int B = 0; B < Count; ++B)
            {
                ArrayBubble[B] = new Bubble();
                Start(ArrayBubble[B]);
                if (IsOnce)
                {
                    ArrayBubble[B].Position += new Vector3(GetRandom(5f) - 2.5f, GetRandom(3f) - 1.5f, GetRandom(5f) - 2.5f);
                }
                else
                {
                    ArrayBubble[B].Position.Y = Origin.Y + GetRandom(SurfaceHeight - Origin.Y);
                }
            }
        }

        private float GetRandom(float Range)
        {
            return (float)BubbleRandom.NextDouble() * Range;
        }

        private void Start(Bubble StartedBubble)
        {
            float DriftX = GetRandom(2f) - 1f;
            float DriftZ = GetRandom(2f) - 1f;
            StartedBubble.Position = Origin + new Vector3(DriftX, GetRandom(2f), DriftZ);
            StartedBubble.DriftX = 0.1f * DriftX;
            StartedBubble.DriftZ = 0.1f * DriftZ;
            StartedBubble.Phase = GetRandom(MathHelper.Pi);
            StartedBubble.Pattern = BubbleRandom.Next(PatternCount);
            StartedBubble.Alpha = FullAlpha;
            StartedBubble.IsBursting = false;
            StartedBubble.IsGone = false;
        }

        /// <summary>
        /// False once every bubble of a dead fish's column is gone.
        /// </summary>
        public bool Step()
        {
            bool IsAlive = false;
            foreach (Bubble ActiveBubble in ArrayBubble)
            {
                if (ActiveBubble.IsGone)
                {
                    continue;
                }

                IsAlive = true;
                if (!ActiveBubble.IsBursting)
                {
                    Rise(ActiveBubble);
                }

                if (ActiveBubble.IsBursting)
                {
                    Burst(ActiveBubble);
                }
            }

            return IsAlive;
        }

        private void Rise(Bubble RisingBubble)
        {
            float Rate = (RisingBubble.Position.Y - Origin.Y) / (SurfaceHeight - Origin.Y);
            RisingBubble.Position.Y += 0.18f * Rate + ArrayRise[RisingBubble.Pattern];
            float Wobble = (0.5f * Rate + GetRandom(1f)) * (float)Math.Sin(RisingBubble.Phase);
            float Spread = 0.14f * Rate;
            float Jitter = 1f + GetRandom(Spread);
            RisingBubble.Position.X += (ArraySwingX[RisingBubble.Pattern] * Wobble + RisingBubble.DriftX * Spread) * Jitter;
            RisingBubble.Position.Z += (ArraySwingZ[RisingBubble.Pattern] * Wobble + RisingBubble.DriftZ * Spread) * Jitter;
            RisingBubble.Phase += PhaseStep;
            if (RisingBubble.Position.Y >= SurfaceHeight)
            {
                RisingBubble.IsBursting = true;
                RisingBubble.Position.Y -= GetRandom(0.1f);
                RisingBubble.Pattern = BubbleRandom.Next(10) + 16;
            }
        }

        private void Burst(Bubble BurstingBubble)
        {
            BurstingBubble.Position.X += BurstingBubble.DriftX;
            BurstingBubble.Position.Z += BurstingBubble.DriftZ;
            --BurstingBubble.Pattern;
            BurstingBubble.Alpha -= 1f;
            if (BurstingBubble.Pattern > 0)
            {
                return;
            }

            if (IsOnce)
            {
                BurstingBubble.IsGone = true;
            }
            else
            {
                Start(BurstingBubble);
            }
        }
    }
}
