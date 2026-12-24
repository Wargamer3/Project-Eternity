using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The frames ClsMes::DrawMesWin draws around a menu message, from the gaiji picture: the fourth style (DrawVersatileWin_4), the one with
    /// Yes and No under the text (DrawVersatileWin_yesno and DrawYesNo) and the hand that points at a choice (DrawSelectCursor). Each frame is
    /// drawn twice, first black at a quarter of its alpha 5 lower and to the right (its shadow), and is scaled from its centre while it opens
    /// (CalcRectScale by the window's fade). Colours and alphas are on the PS2 scale (128 is full).
    /// </summary>
    public class MessageWindow
    {
        public const int CornerWidth = 0x17;
        public const int CornerHeight = 0x19;
        public const int ShadowOffset = 5;
        private const int BalloonHandReach = 8;
        private const float BalloonHandTap = 12f;
        private const float BalloonHandTicks = 20f;

        /// <summary>
        /// The floating window's pieces in the sheet: its frame and the inside it is filled with, side by side, and their points.
        /// </summary>
        private const int FloatingFrameLeft = 0x70;
        private const int FloatingFillLeft = 0xA0;
        private const int FloatingEdgeWidth = 7;
        private const int FloatingEdgeHeight = 9;
        private const int FloatingInsideWidth = 0x22;
        private const int FloatingInsideHeight = 0x1E;
        private const int FloatingPointSize = 0x15;
        private const int FloatingPointDepth = 8;
        private const int FloatingPointUpLeft = 0x7C;
        private const int FloatingPointDownLeft = 0x91;
        private const int FloatingPointFrameTop = 0x30;
        private const int FloatingPointFillTop = 0x45;
        private const int FloatingShadowAlpha = 0x40;

        /// <summary>
        /// waku_data of MES_WIN_YESNO: from the frame to the text on the left, top, right and bottom.
        /// </summary>
        public const int YesNoTextLeft = 24;
        public const int YesNoTextTop = 27;
        public const int YesNoTextRight = 23;
        public const int YesNoTextBottom = 63;

        /// <summary>
        /// OffsetYesNoWin: the narrowest window with Yes and No.
        /// </summary>
        public const int YesNoMinimumWidth = 0xA6;

        /// <summary>
        /// GetPos_AbsPosSet for the bubble places: the screen ClsMes sets them in (x, y, width, height).
        /// </summary>
        public static readonly Rectangle BubbleScreen = new Rectangle(0x10, 0x10, 0x1E0, 0x1C0);

        /// <summary>
        /// The texture parts of drawwin's data table, by VWIN number: x, y, width and height in gaiji.
        /// </summary>
        private static readonly Rectangle[] ArrayPart =
        {
            new Rectangle(208, 25, 23, 25), new Rectangle(231, 25, 2, 25), new Rectangle(233, 25, 23, 25), new Rectangle(208, 50, 23, 2),
            new Rectangle(231, 50, 2, 2), new Rectangle(233, 50, 23, 2), new Rectangle(208, 52, 23, 14), new Rectangle(231, 52, 2, 14),
            new Rectangle(233, 52, 23, 14), new Rectangle(208, 66, 23, 2), new Rectangle(231, 66, 2, 2), new Rectangle(233, 66, 23, 2),
            new Rectangle(208, 68, 23, 25), new Rectangle(231, 68, 2, 25), new Rectangle(233, 68, 23, 25), new Rectangle(208, 93, 23, 25),
            new Rectangle(231, 93, 2, 25), new Rectangle(233, 93, 23, 25), new Rectangle(208, 0, 23, 25), new Rectangle(231, 0, 2, 25),
            new Rectangle(233, 0, 23, 25),
        };

        private const int TopLeft = 0;
        private const int TopCentre = 1;
        private const int TopRight = 2;
        private const int SideLeft = 3;
        private const int SideRight = 5;
        private const int BandLeft = 6;
        private const int BandCentre = 7;
        private const int BandRight = 8;
        private const int LowerSideLeft = 9;
        private const int LowerSideCentre = 10;
        private const int LowerSideRight = 11;
        private const int LowerBottomLeft = 12;
        private const int LowerBottomCentre = 13;
        private const int LowerBottomRight = 14;
        private const int BottomLeft = 15;
        private const int BottomCentre = 16;
        private const int BottomRight = 17;
        private const int TopLeft4 = 18;
        private const int TopCentre4 = 19;
        private const int TopRight4 = 20;

        private static readonly Rectangle YesSource = new Rectangle(0x88, 0xE6, 0x3C, 0x1A);
        private static readonly Rectangle NoSource = new Rectangle(0xC4, 0xE6, 0x3C, 0x1A);

        /// <summary>
        /// The select cursor's hand (cursor_tex_x, cursor_tex_y, cursor_w, cursor_h).
        /// </summary>
        private static readonly Rectangle HandSource = new Rectangle(0x60, 0xE8, 0x28, 0x18);

        private readonly BrightSky2Interface Interface;
        private readonly Texture2D Sheet;

        public MessageWindow(BrightSky2Interface Interface, Texture2D Sheet)
        {
            this.Interface = Interface;
            this.Sheet = Sheet;
        }

        /// <summary>
        /// CalcRectScale: the window scaled by Fade from its centre.
        /// </summary>
        public static Rectangle GetScaled(Rectangle Window, float Fade)
        {
            int Width = (int)(Window.Width * Fade);
            int Height = (int)(Window.Height * Fade);
            return new Rectangle(Window.X + Window.Width / 2 - Width / 2, Window.Y + Window.Height / 2 - Height / 2, Width, Height);
        }

        /// <summary>
        /// GetPos_AbsPosSet: the top left of a window of Width by Height at one of the bubble places of the screen (5 is its centre), kept on it.
        /// </summary>
        public static Point GetBubblePlace(int Width, int Height, float AnchorX, float AnchorY)
        {
            int X = (int)(BubbleScreen.Width * AnchorX) - Width / 2;
            int Y = (int)(BubbleScreen.Height * AnchorY) - Height / 2;
            X = Math.Min(Math.Max(X, 0), BubbleScreen.Width - Width);
            Y = Math.Min(Math.Max(Y, 0), BubbleScreen.Height - Height);
            return new Point(X + BubbleScreen.X, Y + BubbleScreen.Y);
        }

        /// <summary>
        /// The plain window (MES_WIN_VERSATILE_1) with its shadow, opened by Fade, at Alpha.
        /// </summary>
        public void DrawVersatile1(CustomSpriteBatch g, Rectangle Window, float Fade, int Alpha)
        {
            Rectangle Shadow = new Rectangle(Window.X + ShadowOffset, Window.Y + ShadowOffset, Window.Width, Window.Height);
            DrawPlainFrame(g, GetScaled(Shadow, Fade), BrightSkyInterface.GetColor(0, 0, 0, Alpha * 0x40 / 128), Alpha);
            DrawPlainFrame(g, GetScaled(Window, Fade), BrightSkyInterface.GetColor(0x80, 0x80, 0x80, Alpha), Alpha);
        }

        /// <summary>
        /// The window of the fourth style (MES_WIN_VERSATILE_4) with its shadow, opened by Fade, at Alpha.
        /// </summary>
        public void DrawVersatile4(CustomSpriteBatch g, Rectangle Window, float Fade, int Alpha)
        {
            Rectangle Shadow = new Rectangle(Window.X + ShadowOffset, Window.Y + ShadowOffset, Window.Width, Window.Height);
            DrawVersatile4Frame(g, GetScaled(Shadow, Fade), BrightSkyInterface.GetColor(0, 0, 0, Alpha * 0x40 / 128), Alpha);
            DrawVersatile4Frame(g, GetScaled(Window, Fade), BrightSkyInterface.GetColor(0x80, 0x80, 0x80, Alpha), Alpha);
        }

        /// <summary>
        /// The floating window (MES_WIN_FLOATING, MyMenuFloatingWinDraw) with its shadow: its inside in FillColor and its point toward Target, a place of the
        /// screen above or under it.
        /// </summary>
        public void DrawFloating(CustomSpriteBatch g, Rectangle Window, Point Target, Color FillColor)
        {
            Rectangle Shadow = new Rectangle(Window.X + ShadowOffset, Window.Y + ShadowOffset, Window.Width, Window.Height);
            Point ShadowTarget = new Point(Target.X + ShadowOffset, Target.Y + ShadowOffset);
            Color ShadowColor = BrightSkyInterface.GetColor(0, 0, 0, FloatingShadowAlpha);
            DrawFloatingFrame(g, Shadow, ShadowTarget, ShadowColor, ShadowColor);
            DrawFloatingFrame(g, Window, Target, Color.White, FillColor);
        }

        private void DrawFloatingFrame(CustomSpriteBatch g, Rectangle Window, Point Target, Color FrameColor, Color FillColor)
        {
            if (Sheet == null)
            {
                return;
            }

            DrawFloatingPieces(g, Window, FloatingFillLeft, FillColor);
            DrawFloatingPieces(g, Window, FloatingFrameLeft, FrameColor);
            int PointLeft = Target.X - FloatingPointSize / 2;
            Rectangle PointPlace = new Rectangle(PointLeft, Window.Bottom - FloatingPointDepth, FloatingPointSize, FloatingPointSize);
            int PointSource = FloatingPointDownLeft;
            if (Target.Y < Window.Y)
            {
                PointPlace.Y = Window.Y - FloatingPointSize + FloatingPointDepth;
                PointSource = FloatingPointUpLeft;
            }

            g.Draw(Sheet, PointPlace, new Rectangle(PointSource, FloatingPointFillTop, FloatingPointSize, FloatingPointSize), FillColor);
            g.Draw(Sheet, PointPlace, new Rectangle(PointSource, FloatingPointFrameTop, FloatingPointSize, FloatingPointSize), FrameColor);
        }

        /// <summary>
        /// The nine pieces of the floating window from SourceLeft of the sheet, the frame's without its middle one.
        /// </summary>
        private void DrawFloatingPieces(CustomSpriteBatch g, Rectangle Window, int SourceLeft, Color PieceColor)
        {
            int[] ArrayX = { Window.X, Window.X + FloatingEdgeWidth, Window.Right - FloatingEdgeWidth };
            int[] ArrayY = { Window.Y, Window.Y + FloatingEdgeHeight, Window.Bottom - FloatingEdgeHeight };
            int[] ArrayWidth = { FloatingEdgeWidth, Window.Width - FloatingEdgeWidth * 2, FloatingEdgeWidth };
            int[] ArrayHeight = { FloatingEdgeHeight, Window.Height - FloatingEdgeHeight * 2, FloatingEdgeHeight };
            int[] ArraySourceX = { 0, FloatingEdgeWidth, FloatingEdgeWidth + FloatingInsideWidth };
            int[] ArraySourceY = { 0, FloatingEdgeHeight, FloatingEdgeHeight + FloatingInsideHeight };
            int[] ArraySourceWidth = { FloatingEdgeWidth, FloatingInsideWidth, FloatingEdgeWidth };
            int[] ArraySourceHeight = { FloatingEdgeHeight, FloatingInsideHeight, FloatingEdgeHeight };
            for (int Y = 0; Y < ArrayY.Length; ++Y)
            {
                for (int X = 0; X < ArrayX.Length; ++X)
                {
                    if (X == 1 && Y == 1 && SourceLeft == FloatingFrameLeft)
                    {
                        continue;
                    }

                    Rectangle Source = new Rectangle(SourceLeft + ArraySourceX[X], ArraySourceY[Y], ArraySourceWidth[X], ArraySourceHeight[Y]);
                    g.Draw(Sheet, new Rectangle(ArrayX[X], ArrayY[Y], ArrayWidth[X], ArrayHeight[Y]), Source, PieceColor);
                }
            }
        }

        /// <summary>
        /// DrawVersatileWin_1: the plain top, sides and bottom, the inside darkened by FillRect.
        /// </summary>
        private void DrawPlainFrame(CustomSpriteBatch g, Rectangle Window, Color FrameColor, int Alpha)
        {
            int Left = Window.X + CornerWidth;
            int Right = Window.X + Window.Width - CornerWidth;
            int InnerWidth = Window.Width - 0x2E;
            DrawPart(g, TopLeft, Window.X, Window.Y, CornerWidth, CornerHeight, FrameColor);
            DrawPart(g, TopCentre, Left, Window.Y, InnerWidth, CornerHeight, FrameColor);
            DrawPart(g, TopRight, Right, Window.Y, CornerWidth, CornerHeight, FrameColor);
            DrawLowerFrame(g, Window, FrameColor, 9, 0x18, Alpha);
        }

        /// <summary>
        /// DrawVersatileWin_4: the fourth style's top over the plain sides and bottom.
        /// </summary>
        private void DrawVersatile4Frame(CustomSpriteBatch g, Rectangle Window, Color FrameColor, int Alpha)
        {
            int Left = Window.X + CornerWidth;
            int Right = Window.X + Window.Width - CornerWidth;
            int InnerWidth = Window.Width - 0x2E;
            DrawPart(g, TopLeft4, Window.X, Window.Y, CornerWidth, CornerHeight, FrameColor);
            DrawPart(g, TopCentre4, Left, Window.Y, InnerWidth, CornerHeight, FrameColor);
            DrawPart(g, TopRight4, Right, Window.Y, CornerWidth, CornerHeight, FrameColor);
            DrawLowerFrame(g, Window, FrameColor, 0xD, 0x1C, Alpha);
        }

        /// <summary>
        /// The plain sides and bottom of a window and its inside, darkened from FillRise over the sides' top and FillGrowth taller than them.
        /// </summary>
        private void DrawLowerFrame(CustomSpriteBatch g, Rectangle Window, Color FrameColor, int FillRise, int FillGrowth, int Alpha)
        {
            int Left = Window.X + CornerWidth;
            int Right = Window.X + Window.Width - CornerWidth;
            int InnerWidth = Window.Width - 0x2E;
            int Top = Window.Y + CornerHeight;
            int InnerHeight = Window.Height - 0x32;
            int Bottom = Window.Y + Window.Height - CornerHeight;
            DrawPart(g, SideLeft, Window.X, Top, CornerWidth, InnerHeight, FrameColor);
            FillRect(g, Left - 10, Top - FillRise, InnerWidth + 0x16, InnerHeight + FillGrowth, Alpha * 0x36 / 128);
            DrawPart(g, SideRight, Right, Top, CornerWidth, InnerHeight, FrameColor);
            DrawPart(g, BottomLeft, Window.X, Bottom, CornerWidth, CornerHeight, FrameColor);
            DrawPart(g, BottomCentre, Left, Bottom, InnerWidth, CornerHeight, FrameColor);
            DrawPart(g, BottomRight, Right, Bottom, CornerWidth, CornerHeight, FrameColor);
        }

        /// <summary>
        /// CalcSelectCursorPos: where Yes (0) or No (1) goes in a window, a quarter and three quarters across its inside, 41 above its bottom.
        /// </summary>
        public static Point GetChoicePlace(Rectangle Window, int Choice)
        {
            int Left = Window.X + CornerWidth;
            int Inside = Window.Width - 0x2E;
            int Quarter = 5;
            if (Choice == 1)
            {
                Quarter = 15;
            }

            return new Point(Left + Inside * Quarter / 20 - 0x1E, Window.Y + Window.Height - 0x29);
        }

        /// <summary>
        /// The window with Yes and No (MES_WIN_YESNO) with its shadow, opened by Fade, at Alpha, its choices where GetChoicePlace puts them
        /// (DrawYesNo).
        /// </summary>
        public void DrawYesNo(CustomSpriteBatch g, Rectangle Window, float Fade, int Alpha)
        {
            Rectangle Shadow = new Rectangle(Window.X + ShadowOffset, Window.Y + ShadowOffset, Window.Width, Window.Height);
            Color FrameColor = BrightSkyInterface.GetColor(0x80, 0x80, 0x80, Alpha);
            DrawYesNoFrame(g, GetScaled(Shadow, Fade), BrightSkyInterface.GetColor(0, 0, 0, Alpha * 0x40 / 128), Alpha);
            Rectangle Opened = GetScaled(Window, Fade);
            DrawYesNoFrame(g, Opened, FrameColor, Alpha);

            Point YesPlace = GetChoicePlace(Opened, 0);
            Point NoPlace = GetChoicePlace(Opened, 1);
            if (Sheet != null)
            {
                g.Draw(Sheet, new Rectangle(YesPlace.X, YesPlace.Y, YesSource.Width, YesSource.Height), YesSource, FrameColor);
                g.Draw(Sheet, new Rectangle(NoPlace.X, NoPlace.Y, NoSource.Width, NoSource.Height), NoSource, FrameColor);
            }
        }

        /// <summary>
        /// DrawVersatileWin_yesno: the plain top and sides, a band, then the lower part where the choices go.
        /// </summary>
        private void DrawYesNoFrame(CustomSpriteBatch g, Rectangle Window, Color FrameColor, int Alpha)
        {
            int InsideWidth = Window.Width - 0x2E;
            int InsideX = Window.X + CornerWidth;
            int RightX = Window.X + Window.Width - CornerWidth;
            int SideY = Window.Y + CornerHeight;
            int SideHeight = Window.Height - 0x50;
            int BandY = Window.Y + Window.Height - 0x37;
            int LowerY = Window.Y + Window.Height - 0x29;
            int BottomY = Window.Y + Window.Height - CornerHeight;
            DrawPart(g, TopLeft, Window.X, Window.Y, CornerWidth, CornerHeight, FrameColor);
            DrawPart(g, TopCentre, InsideX, Window.Y, InsideWidth, CornerHeight, FrameColor);
            DrawPart(g, TopRight, RightX, Window.Y, CornerWidth, CornerHeight, FrameColor);
            DrawPart(g, SideLeft, Window.X, SideY, CornerWidth, SideHeight, FrameColor);
            FillRect(g, InsideX - 0xA, SideY - 9, InsideWidth + 0x16, SideHeight + 0xD, Alpha * 0x36 / 128);
            DrawPart(g, SideRight, RightX, SideY, CornerWidth, SideHeight, FrameColor);
            DrawPart(g, BandLeft, Window.X, BandY, CornerWidth, 0xE, FrameColor);
            DrawPart(g, BandCentre, InsideX, BandY, InsideWidth, 0xE, FrameColor);
            DrawPart(g, BandRight, RightX, BandY, CornerWidth, 0xE, FrameColor);
            DrawPart(g, LowerSideLeft, Window.X, LowerY, CornerWidth, 0x10, FrameColor);
            DrawPart(g, LowerSideCentre, InsideX, LowerY, InsideWidth, 0x10, FrameColor);
            DrawPart(g, LowerSideRight, RightX, LowerY, CornerWidth, 0x10, FrameColor);
            DrawPart(g, LowerBottomLeft, Window.X, BottomY, CornerWidth, CornerHeight, FrameColor);
            DrawPart(g, LowerBottomCentre, InsideX, BottomY, InsideWidth, CornerHeight, FrameColor);
            DrawPart(g, LowerBottomRight, RightX, BottomY, CornerWidth, CornerHeight, FrameColor);
        }

        /// <summary>
        /// DrawSelectCursor outside the bubbles: the hand at X, Y swaying 6 across over 120 frames and 4 down over 60, over its black shadow 5
        /// lower and to the right at half the alpha.
        /// </summary>
        public void DrawSelectCursor(CustomSpriteBatch g, int X, int Y, int CursorTime, int Alpha)
        {
            if (Sheet == null)
            {
                return;
            }

            int SwayX = (int)(6f * (float)Math.Cos(MathHelper.Pi * CursorTime / 60f));
            int SwayY = (int)(4f * (float)Math.Sin(MathHelper.Pi * CursorTime / 30f));
            Rectangle ShadowPlace = new Rectangle(X + SwayX + ShadowOffset, Y + SwayY + ShadowOffset, HandSource.Width, HandSource.Height);
            g.Draw(Sheet, ShadowPlace, HandSource, BrightSkyInterface.GetColor(0, 0, 0, Alpha * 0x40 / 128));
            g.Draw(Sheet, new Rectangle(X + SwayX, Y + SwayY, HandSource.Width, HandSource.Height), HandSource, BrightSkyInterface.GetAlpha(Alpha));
        }

        /// <summary>
        /// DrawSelectCursor in a balloon: the hand taps toward its line, without a shadow.
        /// </summary>
        public void DrawBalloonCursor(CustomSpriteBatch g, int X, int Y, int CursorTime, int Alpha)
        {
            if (Sheet == null)
            {
                return;
            }

            int TapX = BalloonHandReach - Math.Abs((int)(BalloonHandTap * (float)Math.Sin(MathHelper.Pi * CursorTime / BalloonHandTicks)));
            g.Draw(Sheet, new Rectangle(X + TapX, Y, HandSource.Width, HandSource.Height), HandSource, BrightSkyInterface.GetAlpha(Alpha));
        }

        private void DrawPart(CustomSpriteBatch g, int Part, int X, int Y, int Width, int Height, Color PartColor)
        {
            if (Sheet == null || Width <= 0 || Height <= 0)
            {
                return;
            }

            g.Draw(Sheet, new Rectangle(X, Y, Width, Height), ArrayPart[Part], PartColor);
        }

        /// <summary>
        /// FillRect: a black box at Alpha.
        /// </summary>
        private void FillRect(CustomSpriteBatch g, int X, int Y, int Width, int Height, int Alpha)
        {
            Interface.FillBox(g, X, Y, X + Width, Y + Height, BrightSkyInterface.GetColor(0, 0, 0, Alpha));
        }
    }
}
