using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What the menus of the nine holes of Spheda are made of (menuaqua.cpp, DrawSubGame...): the plates, the lists with their bar, the lines and the digits
    /// of their picture.
    /// </summary>
    public class SphedaTourFrame
    {
        private const int FullAlpha = 128;
        private const int ShadowAlpha = 64;
        private const int ShadowOffset = 4;
        private const int DigitOverlap = 2;
        private const int LineHeight = 6;
        private const int LineEndWidth = 10;
        private const int BarRight = 15;
        private const int BarTop = 8;
        private const int BarEndHeight = 10;

        /// <summary>
        /// The left end, the middle that is stretched and the right end of each piece; a list has a top, a middle and a bottom.
        /// </summary>
        private static readonly Rectangle[] ArrayLargeTitleSource = { new Rectangle(172, 0, 24, 54), new Rectangle(196, 0, 10, 54), new Rectangle(206, 0, 24, 54) };
        private static readonly Rectangle[] ArraySmallTitleSource = { new Rectangle(172, 54, 24, 46), new Rectangle(196, 54, 10, 46), new Rectangle(206, 54, 24, 46) };
        private static readonly Rectangle[] ArrayListSource = { new Rectangle(0, 0, 28, 28), new Rectangle(28, 0, 10, 28), new Rectangle(38, 0, 28, 28) };
        private static readonly Rectangle[] ArrayBarListSource = { new Rectangle(0, 0, 28, 28), new Rectangle(28, 0, 10, 28), new Rectangle(66, 0, 40, 28) };
        private static readonly Rectangle[] ArrayLineSource = { new Rectangle(0, 66, 10, 6), new Rectangle(10, 66, 10, 6), new Rectangle(20, 66, 10, 6) };
        private static readonly int[] ArrayListRowTop = { 0, 28, 38 };
        private static readonly int[] ArrayListRowHeight = { 28, 10, 28 };

        /// <summary>
        /// The digits of the points, and the small ones of the holes.
        /// </summary>
        public static readonly Rectangle ScoreDigitSource = new Rectangle(0, 236, 18, 20);
        public static readonly Rectangle HoleDigitSource = new Rectangle(0, 116, 14, 20);

        private readonly BrightSky2Interface Interface;
        private readonly Texture2D Sheet;
        private readonly Texture2D TileSheet;

        public SphedaTourFrame(GraphicsDevice Device, BrightSky2Interface Interface, List<string> ListLoadError)
        {
            this.Interface = Interface;
            Sheet = BrightSky2Interface.LoadSheet(Device, BrightSky2Content.GetTexturePath(BrightSky2Content.SphedaTourTextureFolder, BrightSky2Content.SphedaTourSheet),
                ListLoadError);
            TileSheet = BrightSky2Interface.LoadSheet(Device, BrightSky2Content.GetTexturePath(BrightSky2Content.SphedaTourTextureFolder, BrightSky2Content.SphedaTourTile),
                ListLoadError);
        }

        /// <summary>
        /// The picture that goes round under a menu, Shift pixels to the right and down.
        /// </summary>
        public void DrawTiles(CustomSpriteBatch g, float Shift)
        {
            if (TileSheet == null)
            {
                return;
            }

            for (float Y = Shift - TileSheet.Height; Y < BrightSky2Interface.MenuHeight; Y += TileSheet.Height)
            {
                for (float X = Shift - TileSheet.Width; X < BrightSky2Interface.ScreenWidth; X += TileSheet.Width)
                {
                    g.Draw(TileSheet, new Vector2(X, Y), Color.White);
                }
            }
        }

        public void DrawLargeTitle(CustomSpriteBatch g, int X, int Y, int Width)
        {
            DrawTitle(g, ArrayLargeTitleSource, X, Y, Width);
        }

        public void DrawSmallTitle(CustomSpriteBatch g, int X, int Y, int Width)
        {
            DrawTitle(g, ArraySmallTitleSource, X, Y, Width);
        }

        private void DrawTitle(CustomSpriteBatch g, Rectangle[] ArraySource, int X, int Y, int Width)
        {
            int Height = ArraySource[0].Height;
            DrawStrip(g, ArraySource, 0, new Rectangle(X + ShadowOffset, Y + ShadowOffset, Width, Height), Height, BrightSkyInterface.GetColor(0, 0, 0, ShadowAlpha));
            DrawStrip(g, ArraySource, 0, new Rectangle(X, Y, Width, Height), Height, Color.White);
        }

        public void DrawList(CustomSpriteBatch g, Rectangle Place)
        {
            DrawListPieces(g, ArrayListSource, Place);
        }

        /// <summary>
        /// A list with its bar, BarPlace pixels under the top of its groove.
        /// </summary>
        public void DrawBarList(CustomSpriteBatch g, Rectangle Place, int BarPlace, int BarHeight)
        {
            DrawListPieces(g, ArrayBarListSource, Place);
            int BarLeft = Place.Right - BarRight;
            int BarY = Place.Y + BarPlace + BarTop;
            Interface.DrawStretch(g, Sheet, BarLeft, BarY, 8, BarEndHeight, 248, 0, 8, BarEndHeight, Color.White);
            Interface.DrawStretch(g, Sheet, BarLeft, BarY + BarEndHeight, 8, BarHeight - BarEndHeight * 2, 248, 10, 8, BarEndHeight, Color.White);
            Interface.DrawStretch(g, Sheet, BarLeft, BarY + BarHeight - BarEndHeight, 8, BarEndHeight, 248, 20, 8, BarEndHeight, Color.White);
        }

        private void DrawListPieces(CustomSpriteBatch g, Rectangle[] ArraySource, Rectangle Place)
        {
            DrawListLayer(g, ArraySource, new Rectangle(Place.X + ShadowOffset, Place.Y + ShadowOffset, Place.Width, Place.Height),
                BrightSkyInterface.GetColor(0, 0, 0, ShadowAlpha));
            DrawListLayer(g, ArraySource, Place, Color.White);
        }

        private void DrawListLayer(CustomSpriteBatch g, Rectangle[] ArraySource, Rectangle Place, Color LayerColor)
        {
            int MiddleHeight = Place.Height - ArrayListRowHeight[0] - ArrayListRowHeight[2];
            int[] ArrayHeight = { ArrayListRowHeight[0], MiddleHeight, ArrayListRowHeight[2] };
            int Top = Place.Y;
            for (int R = 0; R < ArrayHeight.Length; ++R)
            {
                DrawStrip(g, ArraySource, ArrayListRowTop[R], new Rectangle(Place.X, Top, Place.Width, ArrayHeight[R]), ArrayListRowHeight[R], LayerColor);
                Top += ArrayHeight[R];
            }
        }

        /// <summary>
        /// Menu3DivideTextureDraw: three pieces side by side, the middle one as wide as is left; SourceDrop rows lower in the picture.
        /// </summary>
        private void DrawStrip(CustomSpriteBatch g, Rectangle[] ArraySource, int SourceDrop, Rectangle Place, int SourceHeight, Color StripColor)
        {
            int MiddleWidth = Place.Width - ArraySource[0].Width - ArraySource[2].Width;
            int[] ArrayWidth = { ArraySource[0].Width, MiddleWidth, ArraySource[2].Width };
            int Left = Place.X;
            for (int P = 0; P < ArrayWidth.Length; ++P)
            {
                Interface.DrawStretch(g, Sheet, Left, Place.Y, ArrayWidth[P], Place.Height, ArraySource[P].X, ArraySource[P].Y + SourceDrop, ArraySource[P].Width,
                    SourceHeight, StripColor);
                Left += ArrayWidth[P];
            }
        }

        public void DrawLine(CustomSpriteBatch g, int X, int Y, int Width)
        {
            DrawStrip(g, ArrayLineSource, 0, new Rectangle(X, Y, Width, LineHeight), LineHeight, Color.White);
        }

        public void DrawPicture(CustomSpriteBatch g, Rectangle Source, int X, int Y, Color PictureColor)
        {
            Interface.DrawRect(g, Sheet, X, Y, Source.Width, Source.Height, Source.X, Source.Y, PictureColor);
        }

        /// <summary>
        /// PrimDrawNumber with its digits around X.
        /// </summary>
        public void DrawCenteredNumber(CustomSpriteBatch g, Rectangle DigitSource, int Number, int X, int Y, Color DigitColor)
        {
            int Step = DigitSource.Width - DigitOverlap;
            DrawNumber(g, Sheet, DigitSource, Number, X + Step * (GetDigitCount(Number) - 1) / 2, Y, DigitColor);
        }

        /// <summary>
        /// PrimDrawNumber: the digits of a picture end before X.
        /// </summary>
        public void DrawNumber(CustomSpriteBatch g, Rectangle DigitSource, int Number, int X, int Y, Color DigitColor)
        {
            DrawNumber(g, Sheet, DigitSource, Number, X, Y, DigitColor);
        }

        public void DrawNumber(CustomSpriteBatch g, Texture2D DigitSheet, Rectangle DigitSource, int Number, int X, int Y, Color DigitColor)
        {
            int Rest = Number;
            int DigitCount = GetDigitCount(Number);
            for (int D = 0; D < DigitCount; ++D)
            {
                X -= DigitSource.Width - DigitOverlap;
                Interface.DrawRect(g, DigitSheet, X, Y, DigitSource.Width, DigitSource.Height, DigitSource.X + DigitSource.Width * (Rest % 10), DigitSource.Y, DigitColor);
                Rest /= 10;
            }
        }

        public static int GetDigitCount(int Number)
        {
            int DigitCount = 1;
            while (Number >= 10)
            {
                Number /= 10;
                ++DigitCount;
            }

            return DigitCount;
        }
    }
}
