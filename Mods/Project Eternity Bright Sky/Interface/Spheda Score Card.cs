using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The score card of the nine holes of Spheda (SphidaScoreView): the hole played and the points of those before, over the floor, until a button is pressed.
    /// </summary>
    public class SphedaScoreCard
    {
        private const int HoleLabelLeft = 42;
        private const int HoleLabelTop = 340;
        private const int HoleNumberRight = 206;
        private const int HoleNumberTop = 342;
        private const int TitleLeft = 338;
        private const int TitleTop = 42;
        private const int TitleWidth = 120;
        private const int TitleTextLeft = 360;
        private const int TitleTextTop = 54;
        private const int RowTop = 132;
        private const int RowDrop = 22;
        private const int RowRise = 18;
        private const int LineLeft = 344;
        private const int LineWidth = 110;
        private const int NumberRight = 376;
        private const int EmptyLeft = 406;
        private const int ScoreRight = 422;
        private const int ScoreRise = 19;
        private const int UnitLeft = 430;
        private const int BlinkTime = 60;
        private const int BlinkStart = 30;
        private static readonly Rectangle ListPlace = new Rectangle(330, 90, 140, 250);
        private static readonly Rectangle HoleLabelSource = new Rectangle(0, 0, 136, 38);
        private static readonly Rectangle HoleNumberSource = new Rectangle(0, 96, 28, 32);
        private static readonly Rectangle TitleSource = new Rectangle(0, 136, 74, 22);
        private static readonly Rectangle RowLabelSource = new Rectangle(154, 116, 14, 20);
        private static readonly Rectangle EmptySource = new Rectangle(180, 236, 18, 20);
        private static readonly Rectangle UnitSource = new Rectangle(126, 136, 14, 22);
        private static readonly Color BlinkColor = BrightSkyInterface.GetColor(210, 210, 100, 128);

        private readonly BrightSky2Interface Interface;
        private readonly SphedaTourFrame Frame;
        private readonly SphedaTour Tour;
        private readonly Texture2D HoleSheet;
        private int Time;
        public bool IsOpen;

        public SphedaScoreCard(GraphicsDevice Device, BrightSky2Interface Interface, SphedaTourFrame Frame, SphedaTour Tour, List<string> ListLoadError)
        {
            this.Interface = Interface;
            this.Frame = Frame;
            this.Tour = Tour;
            HoleSheet = BrightSky2Interface.LoadSheet(Device, BrightSky2Content.GetTexturePath(BrightSky2Content.EventTextureFolder, BrightSky2Content.SphedaTourHoleSheet),
                ListLoadError);
            Time = 0;
            IsOpen = false;
        }

        public void Open()
        {
            Time = 0;
            IsOpen = true;
        }

        public void Update(VillageMenuPad Pad, List<int> ListSound)
        {
            Time = (Time + 1) % BlinkTime;
            if (Pad.IsConfirmPressed || Pad.IsCancelPressed || Pad.IsSquarePressed)
            {
                IsOpen = false;
                ListSound.Add(BrightSky2SaveMenu.SoundDecide);
            }
        }

        public void Draw(CustomSpriteBatch g)
        {
            Interface.BeginMenu(g, false, Rectangle.Empty);
            Interface.DrawRect(g, HoleSheet, HoleLabelLeft, HoleLabelTop, HoleLabelSource.Width, HoleLabelSource.Height, HoleLabelSource.X, HoleLabelSource.Y, Color.White);
            Frame.DrawNumber(g, HoleSheet, HoleNumberSource, Tour.HoleNumber + 1, HoleNumberRight, HoleNumberTop, Color.White);
            Frame.DrawSmallTitle(g, TitleLeft, TitleTop, TitleWidth);
            Frame.DrawPicture(g, TitleSource, TitleTextLeft, TitleTextTop, Color.White);
            Frame.DrawList(g, ListPlace);
            for (int H = 0; H < SphedaTour.HoleCount; ++H)
            {
                DrawRow(g, H, RowTop + H * RowDrop);
            }

            g.End();
        }

        private void DrawRow(CustomSpriteBatch g, int Hole, int Top)
        {
            Color NumberColor = Color.White;
            if (Hole == Tour.HoleNumber && Time > BlinkStart)
            {
                NumberColor = BlinkColor;
            }

            Frame.DrawLine(g, LineLeft, Top, LineWidth);
            Frame.DrawNumber(g, SphedaTourFrame.HoleDigitSource, Hole + 1, NumberRight, Top - RowRise, NumberColor);
            Frame.DrawPicture(g, RowLabelSource, NumberRight, Top - RowRise, NumberColor);
            if (Hole > Tour.HoleNumber)
            {
                Frame.DrawPicture(g, EmptySource, EmptyLeft, Top - RowRise, Color.White);
                return;
            }

            Frame.DrawNumber(g, SphedaTourFrame.ScoreDigitSource, Tour.GetScore(Hole), ScoreRight, Top - ScoreRise, Color.White);
            Frame.DrawPicture(g, UnitSource, UnitLeft, Top - RowRise, Color.White);
        }
    }
}
