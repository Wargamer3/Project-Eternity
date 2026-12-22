using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The moving picture the Fairy King explains the Atla with (Setsumei, game/title/op_d.cpp): a background, pieces that take turns by twos and
    /// by threes, the Atla that fall, and those that are sealed, waiting at first then rising.
    /// </summary>
    public class OpeningExplanation
    {
        private const string BackgroundPictureName = "0519";
        private const string PiecePictureName = "0519p";
        private const int PhaseTicks = 30;
        private const int FullFade = 128;
        private const int FadeStep = 8;
        private const int PairCount = 2;
        private const int TrioCount = 3;
        private const int FrameWidth = 640;
        private const int FrameHeight = 448;
        private const int RisingWidth = 178;
        private const int RisingHeight = 191;
        private const float RisingStartY = 245f;
        private const float QuarterTurn = 1.57f;

        private static readonly Rectangle AtlaSource = new Rectangle(210, 0, 178, 178);
        private static readonly Rectangle LitAtlaSource = new Rectangle(388, 0, 178, 178);
        private static readonly Rectangle FallingSource = new Rectangle(0, 0, 210, 206);
        private static readonly Rectangle BurstTarget = new Rectangle(40, 193, 463, 221);
        private static readonly Rectangle BurstSource = new Rectangle(177, 206, 463, 242);

        /// <summary>
        /// The pieces that take turns, as their place then where each of their pictures is.
        /// </summary>
        private static readonly Rectangle[] ArrayPairedPiece =
        {
            new Rectangle(540, 254, 88, 128), new Rectangle(89, 206, 88, 119), new Rectangle(0, 206, 88, 119),
            new Rectangle(100, 188, 117, 60), new Rectangle(0, 325, 117, 56), new Rectangle(0, 381, 117, 56)
        };

        private static readonly Rectangle[] ArrayTrioPiece =
        {
            new Rectangle(450, 27, 105, 113), new Rectangle(117, 448, 105, 105), new Rectangle(222, 448, 105, 105), new Rectangle(327, 448, 105, 105),
            new Rectangle(350, 139, 208, 62), new Rectangle(432, 448, 208, 58), new Rectangle(432, 506, 208, 58), new Rectangle(432, 564, 208, 58)
        };

        private static readonly int[] ArrayWaitingX = { 6, 184, 362 };

        private readonly OpeningStage Stage;
        private readonly Texture2D BackgroundSheet;
        private readonly Texture2D PieceSheet;
        private readonly int[] ArrayPairFade;
        private readonly int[] ArrayTrioFade;
        private readonly OpeningStar[] ArrayRisingStar;
        private readonly OpeningStar[] ArrayFallingStar;
        private int Ticks;
        private int PairPhase;
        private int TrioPhase;
        private bool IsRising;

        public OpeningExplanation(OpeningStage Stage)
        {
            this.Stage = Stage;
            BackgroundSheet = Stage.GetSheet(OpeningContent.FairyPicturePrefix, BackgroundPictureName);
            PieceSheet = Stage.GetSheet(OpeningContent.FairyPicturePrefix, PiecePictureName);
            ArrayPairFade = new int[PairCount];
            ArrayPairFade[0] = FullFade;
            ArrayTrioFade = new int[TrioCount];
            ArrayTrioFade[0] = FullFade;
            ArrayRisingStar = new OpeningStar[]
            {
                new OpeningStar(true, new Vector2(ArrayWaitingX[0], RisingStartY), -100f, -QuarterTurn),
                new OpeningStar(true, new Vector2(ArrayWaitingX[1], RisingStartY), 500f, QuarterTurn),
                new OpeningStar(true, new Vector2(ArrayWaitingX[2], RisingStartY), 900f, QuarterTurn)
            };
            ArrayFallingStar = new OpeningStar[]
            {
                new OpeningStar(false, new Vector2(426f, -221f), 40f, 0f),
                new OpeningStar(false, new Vector2(726f, -328f), 240f, 0f)
            };
            Ticks = 0;
            PairPhase = 0;
            TrioPhase = 0;
            IsRising = false;
        }

        /// <summary>
        /// A tick on screen. The second explanation has the Atla rise.
        /// </summary>
        public void Step(bool IsNowRising)
        {
            IsRising = IsNowRising;
            ++Ticks;
            if (Ticks > PhaseTicks)
            {
                Ticks = 0;
                PairPhase = (PairPhase + 1) % PairCount;
                TrioPhase = (TrioPhase + 1) % TrioCount;
            }

            StepFades(ArrayPairFade, PairPhase);
            StepFades(ArrayTrioFade, TrioPhase);
            if (IsRising)
            {
                foreach (OpeningStar ActiveStar in ArrayRisingStar)
                {
                    ActiveStar.Step();
                }
            }

            foreach (OpeningStar ActiveStar in ArrayFallingStar)
            {
                ActiveStar.Step();
            }
        }

        /// <summary>
        /// Batch is begun.
        /// </summary>
        public void Draw(CustomSpriteBatch Batch)
        {
            DrawPiece(Batch, BackgroundSheet, new Rectangle(0, 0, FrameWidth, FrameHeight), new Rectangle(0, 0, FrameWidth, FrameHeight), FullFade);
            DrawTurns(Batch, ArrayPairedPiece, ArrayPairFade);
            DrawTurns(Batch, ArrayTrioPiece, ArrayTrioFade);
            if (IsRising)
            {
                foreach (OpeningStar ActiveStar in ArrayRisingStar)
                {
                    // It shrinks as it goes.
                    int Cut = (int)((RisingStartY - ActiveStar.Position.Y) / 2f);
                    DrawPiece(Batch, PieceSheet, new Rectangle((int)ActiveStar.Position.X, (int)ActiveStar.Position.Y, RisingWidth - Cut, RisingHeight - Cut),
                        AtlaSource, ActiveStar.Alpha);
                }
            }
            else
            {
                foreach (int WaitingX in ArrayWaitingX)
                {
                    Rectangle Target = new Rectangle(WaitingX, (int)RisingStartY, RisingWidth, RisingHeight);
                    DrawPiece(Batch, PieceSheet, Target, LitAtlaSource, ArrayPairFade[0]);
                    DrawPiece(Batch, PieceSheet, Target, AtlaSource, ArrayPairFade[1]);
                }
            }

            foreach (OpeningStar ActiveStar in ArrayFallingStar)
            {
                DrawPiece(Batch, PieceSheet, new Rectangle((int)ActiveStar.Position.X, (int)ActiveStar.Position.Y, 210, 221), FallingSource, ActiveStar.Alpha);
            }

            if (IsRising)
            {
                DrawPiece(Batch, PieceSheet, BurstTarget, BurstSource, ArrayPairFade[0]);
            }
        }

        private static void StepFades(int[] ArrayFade, int Phase)
        {
            for (int F = 0; F < ArrayFade.Length; ++F)
            {
                if (F == Phase)
                {
                    ArrayFade[F] = FullFade;
                }
                else
                {
                    ArrayFade[F] = Math.Max(ArrayFade[F] - FadeStep, 0);
                }
            }
        }

        private void DrawTurns(CustomSpriteBatch Batch, Rectangle[] ArrayPiece, int[] ArrayFade)
        {
            for (int P = 0; P < ArrayPiece.Length; P += ArrayFade.Length + 1)
            {
                for (int F = 0; F < ArrayFade.Length; ++F)
                {
                    DrawPiece(Batch, PieceSheet, ArrayPiece[P], ArrayPiece[P + 1 + F], ArrayFade[F]);
                }
            }
        }

        private void DrawPiece(CustomSpriteBatch Batch, Texture2D Sheet, Rectangle Target, Rectangle Source, int Alpha)
        {
            if (Sheet == null || Alpha <= 0)
            {
                return;
            }

            int Top = OpeningMessage.ToScreenY(Target.Y);
            Rectangle ScreenTarget = new Rectangle(Target.X, Top, Target.Width, OpeningMessage.ToScreenY(Target.Bottom) - Top);
            Stage.Interface.DrawStretchedSprite(Batch, Sheet, ScreenTarget, Source.X, Source.Y, Source.Width, Source.Height,
                BrightSkyInterface.GetColor(FullFade, FullFade, FullFade, Alpha));
        }
    }
}
