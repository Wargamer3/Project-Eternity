using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The light that flies across the title and leaves the logo behind it (CSprite, title/sprite.cpp): it turns toward one point after another,
    /// its last places drawn as a tail of flickering sparks.
    /// </summary>
    public class TitleFairy
    {
        /// <summary>
        /// The places kept: the light's own and those of the ticks before.
        /// </summary>
        private const int PointCount = 12;
        private const float StartY = 150f;
        private const float StartAngle = 2.57f;
        private const float TurnStep = 0.08f;
        private const float Speed = 7.5f;
        private const float EndX = 700f;

        /// <summary>
        /// The points it flies to, each until the light is past its limit across.
        /// </summary>
        private static readonly float[] ArrayLimitX = { 150f, 230f, 320f, 400f, 510f, EndX };
        private static readonly Vector2[] ArrayTarget = { new Vector2(150f, 154f), new Vector2(250f, 94f), new Vector2(320f, 154f), new Vector2(400f, 194f),
            new Vector2(510f, 154f), new Vector2(EndX, 94f) };

        private const int GlowSize = 64;
        private const float GlowRise = 16f;
        private const int SparkTexels = 32;
        private const int SparkSize = 16;
        private const int TailSparkSize = 8;
        private const int SparkBrightness = 128;
        private static readonly int[] ArrayGlowBrightness = { 250, 60, 40, 20, 20 };

        /// <summary>
        /// By point, the first not drawn as a tail spark.
        /// </summary>
        private static readonly int[] ArrayTailAlpha = { 90, 80, 70, 60, 50, 40, 30, 20, 20, 10, 10, 0 };

        private readonly Random Randomizer;
        private readonly Vector2[] ArrayPoint;
        private float Angle;

        public bool IsStarted;

        public TitleFairy(Random Randomizer)
        {
            this.Randomizer = Randomizer;
            ArrayPoint = new Vector2[PointCount];
            Reset();
        }

        public float X
        {
            get
            {
                return ArrayPoint[0].X;
            }
        }

        public void Reset()
        {
            for (int P = 0; P < PointCount; ++P)
            {
                ArrayPoint[P] = new Vector2(0f, StartY);
            }

            Angle = StartAngle;
            IsStarted = false;
        }

        /// <summary>
        /// Start pressed while it flies: it is past the end.
        /// </summary>
        public void Skip()
        {
            ArrayPoint[0].X = EndX;
        }

        public void Step()
        {
            IsStarted = true;
            for (int P = PointCount - 1; P > 0; --P)
            {
                ArrayPoint[P] = ArrayPoint[P - 1];
            }

            if (ArrayPoint[0].X >= EndX)
            {
                return;
            }

            int T = 0;
            while (T < ArrayLimitX.Length - 1 && ArrayPoint[0].X >= ArrayLimitX[T])
            {
                ++T;
            }

            float TargetAngle = (float)Math.Atan2(ArrayTarget[T].X - ArrayPoint[0].X, ArrayTarget[T].Y - ArrayPoint[0].Y);
            if (Angle > TargetAngle)
            {
                Angle -= TurnStep;
            }

            if (Angle < TargetAngle)
            {
                Angle += TurnStep;
            }

            ArrayPoint[0].X += (float)Math.Sin(Angle) * Speed;
            ArrayPoint[0].Y += (float)Math.Cos(Angle) * Speed;
        }

        /// <summary>
        /// The glow at its last five places, two sparks round it and the tail, each at a brightness drawn anew every frame.
        /// </summary>
        public void Draw(CustomSpriteBatch g, BrightSkyInterface Interface, Texture2D GlowSheet, Texture2D SparkSheet)
        {
            if (ArrayPoint[0].X >= EndX || GlowSheet == null || SparkSheet == null)
            {
                return;
            }

            for (int P = 0; P < ArrayGlowBrightness.Length; ++P)
            {
                Interface.DrawSprite(g, GlowSheet, (int)ArrayPoint[P].X, (int)(ArrayPoint[P].Y - GlowRise), 0, 0, GlowSize, GlowSize,
                    BrightSkyInterface.GetAlpha(Randomizer.Next(ArrayGlowBrightness[P])));
            }

            DrawSpark(g, Interface, SparkSheet, ArrayPoint[0].X + 8f - Randomizer.Next(8), ArrayPoint[0].Y + Randomizer.Next(16), SparkSize,
                Randomizer.Next(SparkBrightness));
            DrawSpark(g, Interface, SparkSheet, ArrayPoint[0].X + 8f - Randomizer.Next(16), ArrayPoint[0].Y + Randomizer.Next(24) - 6f, SparkSize,
                Randomizer.Next(SparkBrightness));
            for (int P = 1; P < ArrayTailAlpha.Length; ++P)
            {
                DrawSpark(g, Interface, SparkSheet, ArrayPoint[P].X + 8f - Randomizer.Next(8), ArrayPoint[P].Y + 4f + Randomizer.Next(16), TailSparkSize,
                    ArrayTailAlpha[P]);
            }
        }

        private static void DrawSpark(CustomSpriteBatch g, BrightSkyInterface Interface, Texture2D SparkSheet, float X, float Y, int Size, int Alpha)
        {
            Interface.DrawStretchedSprite(g, SparkSheet, new Rectangle((int)X, (int)Y, Size, Size), 0, 0, SparkTexels, SparkTexels,
                BrightSkyInterface.GetAlpha(Alpha));
        }
    }
}
