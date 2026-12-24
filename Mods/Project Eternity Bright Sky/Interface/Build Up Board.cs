using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// MenuWeaponBuildUpDraw's board: its tiles from 20 across (rows of 1, 5 and 1, columns repeated 1, 7, 1, 7, 1), its title, what changes on the
    /// left and what it can become on the right with the lines and the bar joining them, outside Japan's places. For a weapon, the monsters
    /// to defeat have a board of their own.
    /// </summary>
    public class BuildUpBoard
    {
        private static readonly int[] ArrayTileX = { 150, 176, 204, 238, 266 };
        private static readonly int[] ArrayTileWidth = { 26, 28, 34, 28, 26 };
        private static readonly int[] ArrayRepeatX = { 1, 7, 1, 7, 1 };
        private static readonly int[] ArrayTileY = { 150, 178, 206 };
        private static readonly int[] ArrayRepeatY = { 1, 5, 1 };
        private const int TileHeight = 28;
        private const int Left = 20;
        private const int TitleX = 48;
        private const int TitleDrop = 38;
        private const int NameX = 0x32;
        private const int NameWidth = 0xBE;
        private const int ListX = 0x11A;
        private const int TextX = 0x3A;
        private const int ListTextX = 0x122;
        private const int TextDrop = 5;
        private const int HandX = ListX - 40;

        private static readonly int[] ArrayMonsterRepeatX = { 1, 3, 1, 3, 1 };
        private static readonly int[] ArrayMonsterRepeatY = { 1, 4, 1 };
        private const int MonsterLeft = 232;
        private const int MonsterTop = BrightSky2Interface.MenuHeight - 210;
        private const int MonsterNameX = 0x114;
        private const int MonsterNameY = BrightSky2Interface.MenuHeight - 180;
        private const int MonsterStep = 32;
        private const int MonsterMarkX = 0x102;
        private const int MonsterMarkDrop = 7;
        private const int MonsterTextShift = 6;
        private const int MonsterTextDrop = 4;
        private static readonly Rectangle WaitingMark = new Rectangle(0x15A, 0xD0, 16, 16);
        private static readonly Rectangle BeatenMark = new Rectangle(0x16A, 0xD0, 16, 16);
        private const string MonsterHelp = "Defeat these enemies.";
        private const int MonsterHelpX = 0x112;
        private const int MonsterHelpDrop = 100;

        private readonly BrightSky2Interface Interface;
        private readonly Texture2D Sheet;
        private readonly Rectangle TitleSource;
        private readonly int Top;

        public BuildUpBoard(BrightSky2Interface Interface, Texture2D Sheet, Rectangle TitleSource, int Top)
        {
            this.Interface = Interface;
            this.Sheet = Sheet;
            this.TitleSource = TitleSource;
            this.Top = Top;
        }

        private static int GetHeight()
        {
            int Height = 0;
            foreach (int RepeatCount in ArrayRepeatY)
            {
                Height += RepeatCount * TileHeight;
            }

            return Height;
        }

        private static int GetListStep(int Count)
        {
            return (GetHeight() - 40) / Count;
        }

        /// <summary>
        /// list_y: the choices spread over the board's height round its middle.
        /// </summary>
        private int GetListY(int Choice, int Count)
        {
            int CenterY = Top + ((GetHeight() - TileHeight) >> 1);
            return (int)(CenterY - GetListStep(Count) * (0.5f * (Count - 1f) - Choice));
        }

        /// <summary>
        /// Where the hand points at a choice.
        /// </summary>
        public Vector2 GetHandPlace(int Choice, int Count)
        {
            return new Vector2(HandX, GetListY(Choice, Count) + TextDrop);
        }

        private void DrawTiles(CustomSpriteBatch g, int StartX, int Y, int[] ArrayAcross, int[] ArrayDown)
        {
            Color Neutral = BrightSkyInterface.GetAlpha(0x80);
            for (int R = 0; R < ArrayDown.Length; ++R)
            {
                for (int N = 0; N < ArrayDown[R]; ++N)
                {
                    int X = StartX;
                    for (int C = 0; C < ArrayTileX.Length; ++C)
                    {
                        Rectangle Tile = new Rectangle(ArrayTileX[C], ArrayTileY[R], ArrayTileWidth[C], TileHeight);
                        for (int K = 0; K < ArrayAcross[C]; ++K)
                        {
                            g.Draw(Sheet, new Rectangle(X, Y, Tile.Width, Tile.Height), Tile, Neutral);
                            X += Tile.Width;
                        }
                    }

                    Y += TileHeight;
                }
            }
        }

        /// <summary>
        /// BuildUpWeaponNameBoardDraw: a name's board, its ends 8 wide and its middle stretched.
        /// </summary>
        private void DrawNameBoard(CustomSpriteBatch g, int X, int Y)
        {
            Color Neutral = BrightSkyInterface.GetAlpha(0x80);
            g.Draw(Sheet, new Rectangle(X, Y, 8, 0x20), new Rectangle(0xAC, 0x76, 8, 0x20), Neutral);
            g.Draw(Sheet, new Rectangle(X + 8, Y, NameWidth - 16, 0x20), new Rectangle(0xB4, 0x76, 4, 0x20), Neutral);
            g.Draw(Sheet, new Rectangle(X + NameWidth - 8, Y, 8, 0x20), new Rectangle(0xB8, 0x76, 8, 0x20), Neutral);
        }

        /// <summary>
        /// A line from StartX to EndX, where its last piece goes.
        /// </summary>
        private void DrawLine(CustomSpriteBatch g, int StartX, int MiddleWidth, int EndX, int Y)
        {
            Color Neutral = BrightSkyInterface.GetAlpha(0x80);
            g.Draw(Sheet, new Rectangle(StartX, Y, 4, 6), new Rectangle(0x9A, 0x7C, 4, 6), Neutral);
            g.Draw(Sheet, new Rectangle(StartX + 4, Y, MiddleWidth, 6), new Rectangle(0x9E, 0x7C, 4, 6), Neutral);
            g.Draw(Sheet, new Rectangle(EndX, Y, 4, 6), new Rectangle(0xA2, 0x7C, 4, 6), Neutral);
        }

        public void Draw(CustomSpriteBatch g, string SourceName, List<string> ListChoiceName)
        {
            if (Sheet == null || ListChoiceName.Count == 0)
            {
                return;
            }

            Color Neutral = BrightSkyInterface.GetAlpha(0x80);
            DrawTiles(g, Left, Top, ArrayRepeatX, ArrayRepeatY);
            int Count = ListChoiceName.Count;
            int FirstY = GetListY(0, Count);
            int NameY = FirstY + (GetListY(Count - 1, Count) - FirstY) / 2;
            if (Count % 2 == 1)
            {
                NameY = GetListY((Count - 1) / 2, Count);
            }

            g.Draw(Sheet, new Rectangle(TitleX, Top + TitleDrop, TitleSource.Width, TitleSource.Height), TitleSource, Neutral);
            DrawNameBoard(g, NameX, NameY);
            for (int C = 0; C < Count; ++C)
            {
                int ChoiceY = GetListY(C, Count);
                DrawNameBoard(g, ListX, ChoiceY);
                DrawLine(g, 258, ListX - 0x104, ListX, ChoiceY + 12);
            }

            int BarY = FirstY + 14;
            int BarHeight = GetListStep(Count) * (Count - 1);
            g.Draw(Sheet, new Rectangle(256, BarY, 6, 4), new Rectangle(0xA6, 0x76, 6, 4), Neutral);
            g.Draw(Sheet, new Rectangle(256, BarY + 4, 6, Math.Max(0, BarHeight - 4)), new Rectangle(0xA6, 0x7A, 6, 4), Neutral);
            g.Draw(Sheet, new Rectangle(256, BarY + BarHeight, 6, 4), new Rectangle(0xA6, 0x7E, 6, 4), Neutral);
            DrawLine(g, NameX + NameWidth, 256 - NameX - NameWidth, 256, NameY + 12);

            Interface.Font.DrawText(g, SourceName, TextX, NameY + TextDrop, 0x80, 0x80, 0x80, 0x80);
            for (int C = 0; C < Count; ++C)
            {
                Interface.Font.DrawText(g, ListChoiceName[C], ListTextX, GetListY(C, Count) + TextDrop, 0x80, 0x80, 0x80, 0x80);
            }
        }

        /// <summary>
        /// The monsters to defeat for the choice, each with its mark once beaten.
        /// </summary>
        public void DrawMonsters(CustomSpriteBatch g, List<string> ListMonsterName, List<bool> ListBeaten)
        {
            if (Sheet == null || ListMonsterName.Count == 0)
            {
                return;
            }

            DrawTiles(g, MonsterLeft, MonsterTop, ArrayMonsterRepeatX, ArrayMonsterRepeatY);
            for (int M = 0; M < ListMonsterName.Count; ++M)
            {
                int Y = MonsterNameY + M * MonsterStep;
                Rectangle Mark = WaitingMark;
                if (ListBeaten[M])
                {
                    Mark = BeatenMark;
                }

                DrawNameBoard(g, MonsterNameX, Y);
                g.Draw(Sheet, new Rectangle(MonsterMarkX, Y + MonsterMarkDrop, Mark.Width, Mark.Height), Mark, BrightSkyInterface.GetAlpha(0x80));
                Interface.Font.DrawText(g, ListMonsterName[M], MonsterNameX + MonsterTextShift, Y + MonsterTextDrop, 0x80, 0x80, 0x80, 0x80);
            }

            Interface.Font.DrawText(g, MonsterHelp, MonsterHelpX, MonsterNameY + MonsterHelpDrop, 0x80, 0x80, 0x80, 0x80);
        }
    }
}
