using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// CSphida::DrawStatusSprite and CPowGage::Draw: what a shot of Spheda shows over the scene, all of it from the picture sphida_bar. The shots left and
    /// the distance to the distortion are at the top, the place the ball is struck at on the left, the gauge and the club's carry at the bottom.
    /// </summary>
    public class SphedaBoard
    {
        private const int GaugeX = 256;
        private const int GaugeY = 406;
        private const int ImpactOffset = 104;
        private const float BarWidth = 260f;
        private const float SafeWidth = 19.5f;
        private const float CountWidth = 6.5f;
        private const int FramePieceCount = 23;
        private const int FramePieceWidth = 13;
        private const float DistanceUnit = 20f;
        private const int MaximumDistance = 999;
        private const int DistanceDigitSpacing = 14;
        private const int SpinX = 60;
        private const int SpinY = 344;
        private const float SpinReach = 32f;

        private readonly BrightSky2Interface Interface;
        private CustomSpriteBatch Batch;
        private Texture2D Sheet;

        public SphedaBoard(BrightSky2Interface Interface)
        {
            this.Interface = Interface;
        }

        public void Draw(CustomSpriteBatch g, Texture2D NewSheet, StoryEventSpheda Spheda)
        {
            Batch = g;
            Sheet = NewSheet;
            Interface.Begin(g, false);
            DrawGauge(Spheda.Gauge);
            DrawShots(Spheda);
            DrawSpin(Spheda.SpinMark);

            DrawPiece(new Rectangle(264, 88, 66, 16), 460f, 382f, 66f, 16f);
            DrawPiece(new Rectangle(0, 130, 68, 28), 460f, 406f, 68f, 28f);
            DrawDistance((int)(Spheda.GetCarryDistance() / DistanceUnit), 438f, 406f, true);
            DrawPiece(new Rectangle(178, 74, 22, 22), 482f, 406f, 22f, 22f);
            g.End();
        }

        /// <summary>
        /// DPrimEnterSprite: a piece of the picture centred on its place.
        /// </summary>
        private void DrawPiece(Rectangle Source, float X, float Y, float Width, float Height)
        {
            Interface.DrawStretch(Batch, Sheet, (int)Math.Round(X - Width / 2f), (int)Math.Round(Y - Height / 2f), (int)Math.Round(Width), (int)Math.Round(Height),
                Source.X, Source.Y, Source.Width, Source.Height, Color.White);
        }

        private void DrawGauge(StoryEventPowerGauge Gauge)
        {
            DrawPiece(new Rectangle(22, 28, 2, 10), GaugeX, GaugeY, 325f, 10f);
            float PowerWidth = BarWidth * Gauge.Power;
            int BarSourceX = 40;
            if (Gauge.State == StoryEventPowerGauge.States.Charge)
            {
                BarSourceX = 28;
            }

            float ImpactX = GaugeX + ImpactOffset;
            DrawPiece(new Rectangle(BarSourceX, 28, 2, 10), ImpactX - PowerWidth / 2f, GaugeY, PowerWidth, 10f);
            DrawPiece(new Rectangle(20, 38, 14, 6), ImpactX, GaugeY + 10, SafeWidth * Gauge.SafeLevel, 10f);
            DrawPiece(new Rectangle(32, 28, 6, 10), ImpactX, GaugeY, 6f, 10f);
            DrawPiece(new Rectangle(32, 0, 18, 28), GaugeX + 156, GaugeY, 18f, 28f);
            DrawPiece(new Rectangle(0, 0, 18, 28), GaugeX - 156, GaugeY, 18f, 28f);
            for (int P = 0; P < FramePieceCount; ++P)
            {
                DrawPiece(new Rectangle(18, 0, 13, 28), GaugeX + 143 - FramePieceWidth * P, GaugeY, 13f, 28f);
            }

            DrawPiece(new Rectangle(0, 28, 12, 22), ImpactX, GaugeY, 12f, 22f);
            DrawPiece(new Rectangle(12, 28, 8, 22), GaugeX - 26, GaugeY, 8f, 22f);
            DrawPiece(new Rectangle(52, 0, 12, 30), ImpactX - CountWidth * Gauge.Count, GaugeY, 12f, 30f);
        }

        /// <summary>
        /// The shots left and how far the distortion is.
        /// </summary>
        private void DrawShots(StoryEventSpheda Spheda)
        {
            DrawPiece(new Rectangle(96, 0, 24, 24), 334f, 34f, 24f, 24f);
            DrawPiece(new Rectangle(150, 54, 102, 20), 430f, 34f, 102f, 20f);
            int Tens = Spheda.ShotCount / 10;
            if (Tens != 0)
            {
                DrawPiece(GetShotDigit(Tens), 355f, 33f, 18f, 20f);
            }

            DrawPiece(GetShotDigit(Spheda.ShotCount % 10), 371f, 33f, 18f, 20f);
            DrawPiece(new Rectangle(178, 74, 74, 22), 442f, 60f, 74f, 22f);
            DrawDistance((int)(Vector3.Distance(Spheda.PinPosition, Spheda.BallPosition) / DistanceUnit), 370f, 60f, false);
        }

        /// <summary>
        /// The ball seen from behind and the mark of the place it is struck at.
        /// </summary>
        private void DrawSpin(Vector2 SpinMark)
        {
            DrawPiece(new Rectangle(0, 50, 80, 80), SpinX, SpinY, 80f, 80f);
            DrawPiece(new Rectangle(330, 88, 54, 16), 60f, 304f, 54f, 16f);
            DrawPiece(new Rectangle(454, 88, 58, 16), 60f, 384f, 58f, 16f);
            DrawPiece(new Rectangle(384, 88, 34, 16), 40f, 336f, 34f, 16f);
            DrawPiece(new Rectangle(418, 88, 36, 16), 85f, 336f, 36f, 16f);
            DrawPiece(new Rectangle(68, 130, 10, 10), SpinX + SpinReach * SpinMark.X, SpinY + SpinReach * SpinMark.Y, 10f, 10f);
        }

        /// <summary>
        /// A digit of the shots left, which also floats over the ball.
        /// </summary>
        public static Rectangle GetShotDigit(int Digit)
        {
            return new Rectangle(Digit * 18 + 332, 212, 18, 20);
        }

        /// <summary>
        /// Three digits without the first zeros.
        /// </summary>
        private void DrawDistance(int Distance, float X, float Y, bool IsZeroShown)
        {
            int ShownDistance = Math.Min(Distance, MaximumDistance);
            int Divisor = 100;
            bool IsStarted = false;
            for (int D = 0; D < 3; ++D)
            {
                int Digit = ShownDistance / Divisor % 10;
                Divisor /= 10;
                if (Digit != 0 || IsStarted || (IsZeroShown && D == 2))
                {
                    IsStarted = true;
                    DrawPiece(new Rectangle(Digit * 16 + 352, 192, 16, 20), X + DistanceDigitSpacing * D, Y, 16f, 20f);
                }
            }
        }
    }
}
