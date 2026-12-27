using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The stars that fly up around a part the party just placed (CStarEffect), in the game's ticks.
    /// </summary>
    public class VillageStarBurst
    {
        private const int StarCount = 64;
        private const int FewestStars = 10;
        private const float MaximumRadius = 300f;
        private const float SpreadRate = 0.12f;
        private const float FullScale = 10f;
        private const float ScaleTicks = 9f;
        private const int FadeTick = 10;
        private const int RiseTicks = 30;
        private const float SpinGain = 0.008f;
        private const float RiseGain = 0.21f;
        private const float FadeStep = 0.05f;

        /// <summary>
        /// The two pictures of a star on the sheet, by turns, and how wide each is for the smallest part.
        /// </summary>
        private static readonly Rectangle[] ArrayStarSource = { new Rectangle(0, 0, 32, 31), new Rectangle(32, 5, 16, 10) };
        private static readonly float[] ArrayStarSize = { 25f, 15f };

        private readonly Vector3[] ArrayStarPosition;
        private readonly Random StarRandom;
        private Vector3 Position;
        private int ShownCount;
        private int Tick;
        private float Scale;
        private float Spin;
        private float SpinSpeed;
        private float Rise;
        private float RiseSpeed;
        private float Size;
        private float Opacity;

        public VillageStarBurst()
        {
            ArrayStarPosition = new Vector3[StarCount];
            StarRandom = new Random();
            Opacity = 0f;
        }

        public void Start(VillagePlacedPart Part)
        {
            Vector3 HalfSpan = (Part.Part.Maximum - Part.Part.Minimum) / 2f;
            float Radius = Math.Min(MaximumRadius, new Vector2(HalfSpan.X, HalfSpan.Z).Length());
            Position = Part.Position;
            ShownCount = Math.Min(StarCount, FewestStars + (int)(Radius * (StarCount - FewestStars) / MaximumRadius));
            Size = 1f + Radius / MaximumRadius;
            for (int S = 0; S < ShownCount; ++S)
            {
                float StarRadius = 0.5f * Radius * SpreadRate * (1f + (float)StarRandom.NextDouble());
                float Angle = MathHelper.TwoPi * (float)StarRandom.NextDouble();
                ArrayStarPosition[S] = new Vector3(StarRadius * (float)Math.Sin(Angle), HalfSpan.Y * SpreadRate * (float)StarRandom.NextDouble(), StarRadius * (float)Math.Cos(Angle));
            }

            Tick = 0;
            Scale = 1f;
            Spin = 0f;
            SpinSpeed = 0f;
            Rise = 0f;
            RiseSpeed = 0f;
            Opacity = 1f;
        }

        public void Step()
        {
            if (Opacity <= 0f)
            {
                return;
            }

            Scale += (FullScale - Scale) / ScaleTicks;
            if (Tick > FadeTick)
            {
                if (Tick < RiseTicks)
                {
                    SpinSpeed += SpinGain;
                    RiseSpeed += RiseGain;
                }

                Opacity -= FadeStep;
            }

            Spin += SpinSpeed;
            Rise += RiseSpeed;
            ++Tick;
        }

        public void Draw(GraphicsDevice g, BillboardSprite StarSprite, Texture2D Sheet, Matrix View, Matrix Projection)
        {
            if (Opacity <= 0f)
            {
                return;
            }

            Matrix World = Matrix.CreateScale(Scale) * Matrix.CreateRotationY(Spin) * Matrix.CreateTranslation(Position.X, Position.Y + Rise, Position.Z);
            for (int S = 0; S < ShownCount; ++S)
            {
                int Look = S % ArrayStarSource.Length;
                StarSprite.Draw(g, View, Projection, Vector3.Transform(ArrayStarPosition[S], World), ArrayStarSize[Look] * Size, Sheet, ArrayStarSource[Look],
                    true, Opacity);
            }
        }
    }
}
