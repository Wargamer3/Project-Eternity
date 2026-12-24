using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The board of a fish's parameters (DrawFishParam in menu/menuaqua.cpp), drawn over the aquarium, in the items' menu and before a race.
    /// </summary>
    public class DarkCloud2FishBoard
    {
        private const int BoardWidth = 0x14A;
        private const int BoardHeight = 0x8C;
        private const int ShadowShift = 4;
        private static readonly int[] ArrayFrameU = { 0, 50, 64, 78, 92 };
        private static readonly int[] ArrayFrameV = { 0, 44, 58, 72, 86 };
        private static readonly int[] ArrayFrameWidth = { 50, 14, 14, 14, 50 };
        private static readonly int[] ArrayFrameHeight = { 44, 14, 14, 14, 44 };

        private const int BoxU = 226;
        private const int BoxV = 76;
        private const int BoxCellWidth = 10;
        private const int BoxHeight = 24;
        private const int LabelHeight = 18;
        private const int DigitV = 238;
        private const int DigitWidth = 12;

        private const int FirstBoxLeft = 22;
        private const int FirstBoxTop = 44;
        private const int BoxStepY = 22;
        private const int StatBoxWidth = 92;
        private const int MeasureBoxWidth = 138;
        private const int BoxesPerRow = 3;

        private const int NameLeft = 72;
        private const int NameTop = 22;

        /// <summary>
        /// The words of the four natures, and those of the five parameters after them with the parameter each shows.
        /// </summary>
        private static readonly Rectangle[] ArrayNature =
            {
                new Rectangle(52, 202, 76, LabelHeight), new Rectangle(128, 202, 76, LabelHeight), new Rectangle(52, 220, 76, LabelHeight),
                new Rectangle(128, 220, 76, LabelHeight)
            };
        private static readonly Rectangle[] ArrayStatLabel =
            {
                new Rectangle(116, 166, 58, LabelHeight), new Rectangle(174, 166, 58, LabelHeight), new Rectangle(0, 184, 60, LabelHeight),
                new Rectangle(58, 184, 56, LabelHeight), new Rectangle(116, 184, 62, LabelHeight)
            };
        private static readonly DarkCloud2Fish.Stats[] ArrayShownStat =
            {
                DarkCloud2Fish.Stats.Battle, DarkCloud2Fish.Stats.Stamina, DarkCloud2Fish.Stats.Boost, DarkCloud2Fish.Stats.Endurance, DarkCloud2Fish.Stats.Tenacity
            };

        private readonly BrightSky2Interface Interface;
        private readonly Texture2D Sheet;

        public DarkCloud2FishBoard(BrightSky2Interface Interface, Texture2D Sheet)
        {
            this.Interface = Interface;
            this.Sheet = Sheet;
        }

        /// <summary>
        /// The board with its top left at (X, Y), in a batch of the menus' space.
        /// </summary>
        public void Draw(CustomSpriteBatch g, int X, int Y, DarkCloud2Fish Fish, string Name)
        {
            if (Sheet == null)
            {
                return;
            }

            DrawFrame(g, X, Y, Color.FromNonPremultiplied(0, 0, 0, 96));
            DrawFrame(g, X - ShadowShift, Y - ShadowShift, Color.White);

            DrawPart(g, X + 18, Y + 24, new Rectangle(0, 166, 58, LabelHeight));
            DrawBox(g, X + 232, Y + 22, 64);
            Rectangle SexWord = new Rectangle(0, 202, 52, LabelHeight);
            if (Fish.Sex == DarkCloud2Fish.Sexes.Female)
            {
                SexWord.Y += LabelHeight;
            }

            DrawPart(g, X + 239, Y + 24, SexWord);

            DrawBox(g, X + FirstBoxLeft, Y + FirstBoxTop, StatBoxWidth);
            DrawPart(g, X + FirstBoxLeft + 8, Y + FirstBoxTop + 2, ArrayNature[Fish.Variety]);
            for (int S = 0; S < ArrayShownStat.Length; ++S)
            {
                int BoxLeft = X + FirstBoxLeft + (S + 1) % BoxesPerRow * StatBoxWidth;
                int BoxTop = Y + FirstBoxTop + (S + 1) / BoxesPerRow * BoxStepY;
                DrawBox(g, BoxLeft, BoxTop, StatBoxWidth);
                DrawPart(g, BoxLeft + 2, BoxTop + 2, ArrayStatLabel[S]);
                DrawNumber(g, BoxLeft + 0x56, BoxTop + 3, Fish.ArrayStat[(int)ArrayShownStat[S]], -2);
            }

            int MeasureTop = Y + FirstBoxTop + 2 * BoxStepY;
            int SizeLeft = X + FirstBoxLeft;
            DrawBox(g, SizeLeft, MeasureTop, MeasureBoxWidth);
            DrawPart(g, SizeLeft + 2, MeasureTop + 2, new Rectangle(120, DigitV, 130, LabelHeight));
            DrawNumber(g, SizeLeft + 0x5A, MeasureTop + 2, Fish.Size / 10, -1);
            DrawNumber(g, SizeLeft + 0x6A, MeasureTop + 2, Fish.Size % 10, 0);

            int WeightLeft = SizeLeft + MeasureBoxWidth;
            DrawBox(g, WeightLeft, MeasureTop, MeasureBoxWidth);
            DrawPart(g, WeightLeft + 0x78, MeasureTop + 2, new Rectangle(204, 202, 12, LabelHeight));
            DrawPart(g, WeightLeft + 2, MeasureTop + 2, new Rectangle(0, 148, 58, LabelHeight));
            if (Fish.HasFlag(DarkCloud2Fish.FlagRaised))
            {
                DrawNumber(g, WeightLeft + 118, MeasureTop + 2, Fish.Weight, -1);
            }
            else
            {
                for (int Q = 0; Q < 3; ++Q)
                {
                    DrawPart(g, WeightLeft + 67 + Q * 14, MeasureTop + 2, new Rectangle(204, 220, 12, LabelHeight));
                }
            }

            if (Fish.HasFlag(DarkCloud2Fish.FlagElectric))
            {
                Interface.Font.DrawText(g, Name, X + NameLeft, Y + NameTop, 0xA8, 0xA0, 0x3C, 0x80);
            }
            else
            {
                Interface.Font.DrawText(g, Name, X + NameLeft, Y + NameTop, 0x80, 0x80, 0x80, 0x80);
            }
        }

        private void DrawPart(CustomSpriteBatch g, int X, int Y, Rectangle Source)
        {
            Interface.DrawRect(g, Sheet, X, Y, Source.Width, Source.Height, Source.X, Source.Y, Color.White);
        }

        /// <summary>
        /// The frame's corners as they are, the parts between them stretched.
        /// </summary>
        private void DrawFrame(CustomSpriteBatch g, int X, int Y, Color FrameColor)
        {
            int MiddleWidth = (BoardWidth - ArrayFrameWidth[0] - ArrayFrameWidth[2] - ArrayFrameWidth[4]) / 2;
            int MiddleHeight = (BoardHeight - ArrayFrameHeight[0] - ArrayFrameHeight[2] - ArrayFrameHeight[4]) / 2;
            int PartY = Y;
            for (int R = 0; R < ArrayFrameV.Length; ++R)
            {
                int PartHeight = ArrayFrameHeight[R];
                if (R % 2 == 1)
                {
                    PartHeight = MiddleHeight;
                }

                int PartX = X;
                for (int C = 0; C < ArrayFrameU.Length; ++C)
                {
                    int PartWidth = ArrayFrameWidth[C];
                    if (C % 2 == 1)
                    {
                        PartWidth = MiddleWidth;
                    }

                    Interface.DrawStretch(g, Sheet, PartX, PartY, PartWidth, PartHeight, ArrayFrameU[C], ArrayFrameV[R], ArrayFrameWidth[C], ArrayFrameHeight[R], FrameColor);
                    PartX += PartWidth;
                }

                PartY += PartHeight;
            }
        }

        private void DrawBox(CustomSpriteBatch g, int X, int Y, int Width)
        {
            Interface.DrawRect(g, Sheet, X, Y, BoxCellWidth, BoxHeight, BoxU, BoxV, Color.White);
            Interface.DrawStretch(g, Sheet, X + BoxCellWidth, Y, Width - 2 * BoxCellWidth, BoxHeight, BoxU + BoxCellWidth, BoxV, BoxCellWidth, BoxHeight, Color.White);
            Interface.DrawRect(g, Sheet, X + Width - BoxCellWidth, Y, BoxCellWidth, BoxHeight, BoxU + 2 * BoxCellWidth, BoxV, Color.White);
        }

        /// <summary>
        /// PrimDrawNumber: the last digit starts a digit before Right, the others before it, Spacing apart.
        /// </summary>
        private void DrawNumber(CustomSpriteBatch g, int Right, int Y, int Value, int Spacing)
        {
            int X = Right - DigitWidth;
            int Left = Value;
            do
            {
                DrawPart(g, X, Y, new Rectangle(Left % 10 * DigitWidth, DigitV, DigitWidth, LabelHeight));
                X -= DigitWidth + Spacing;
                Left /= 10;
            }
            while (Left > 0);
        }
    }
}
