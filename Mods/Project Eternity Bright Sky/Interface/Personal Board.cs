using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The board of cells of the item page and of the weapon page's attachments (DrawPersonalBoard): its three tabs, its four visible rows of five
    /// cells, its frame, scroll bar and count plate, and the trash beside it (CommonTrushDraw). The pages draw what the cells hold.
    /// </summary>
    public class PersonalBoard
    {
        public const int ColumnCount = 5;
        public const int VisibleRowCount = 4;
        public const int CellSize = 40;
        public const int CellsX = 0x167;
        public const int CellsY = 0x7E;
        private const int BoardX = 0x154;
        private const int BoardY = 0x79;
        private const int TabsY = 0x4A;
        private const int TabWidth = 0x100;
        private const int TabHeight = 0x30;
        private const int SeparatorDarkening = 9;
        private const int ScrollBarX = 0x23C;
        private const int ScrollBarY = 0x8E;
        private const int TrashY = 0x10C;

        public readonly TrashCan Trash;

        private readonly BrightSkyInterface Interface;

        public PersonalBoard(BrightSkyInterface Interface)
        {
            this.Interface = Interface;
            Trash = new TrashCan(Interface);
        }

        /// <summary>
        /// PersonalBoardTagDraw: three tab plates, the selected one drawn last, and its yellow label. The two others are dark where they can't be
        /// chosen, on the weapon page.
        /// </summary>
        public void DrawTabs(CustomSpriteBatch g, int SelectedTab, int HiddenBrightness, int Alpha)
        {
            int[] ArrayLabelWidth = new int[] { 0x34, 0x45, 0x4E };
            int[] ArrayLabelU = new int[] { 0, 0x34, 0x79 };
            int[] ArrayLabelOffset = new int[] { 2, -8, -16 };
            Color HiddenColor = BrightSkyInterface.GetColor(HiddenBrightness, HiddenBrightness, HiddenBrightness, Alpha);

            for (int T = 0; T < ArrayLabelWidth.Length; ++T)
            {
                if (T != SelectedTab)
                {
                    DrawTab(g, T, HiddenColor);
                }
            }

            DrawTab(g, SelectedTab, BrightSkyInterface.GetAlpha(Alpha));

            Interface.DrawSprite(g, Interface.PersonalBoardSheet, BoardX + 0x12 + SelectedTab * 0x44 + ArrayLabelOffset[SelectedTab], 0x2D, ArrayLabelU[SelectedTab], 0xC0,
                ArrayLabelWidth[SelectedTab], 0x1C, BrightSkyInterface.GetAlpha(Alpha));
        }

        private void DrawTab(CustomSpriteBatch g, int Tab, Color TabColor)
        {
            Interface.DrawStretchedSprite(g, Interface.PersonalBoardSheet, new Rectangle(BoardX, TabsY, TabWidth, TabHeight - 1), 0x100, Tab * TabHeight, TabWidth, TabHeight,
                TabColor);
        }

        public static Point GetCellPosition(int Cell, int TopRow)
        {
            return new Point(CellsX + CellSize * (Cell % ColumnCount), CellsY + CellSize * (Cell / ColumnCount - TopRow));
        }

        public void DrawCells(CustomSpriteBatch g, int Alpha)
        {
            Color CellColor = BrightSkyInterface.GetAlpha(Alpha);
            for (int C = 0; C < VisibleRowCount * ColumnCount; ++C)
            {
                Point CellPosition = GetCellPosition(C, 0);
                Interface.DrawSprite(g, Interface.PersonalBoardSheet, CellPosition.X, CellPosition.Y, 0x20, 0x14, 0x28, 0x28, CellColor);
            }
        }

        /// <summary>
        /// DrawPerBoardDraw's groove over the visible row, between two characters' weapons, darker toward the right.
        /// </summary>
        public void DrawSeparator(CustomSpriteBatch g, int VisibleRow, int Alpha)
        {
            int Brightness = BrightSkyInterface.FullIntensity;
            for (int C = 0; C < ColumnCount; ++C)
            {
                Interface.DrawSprite(g, Interface.PersonalBoardSheet, CellsX - 4 + CellSize * C, CellsY + CellSize * VisibleRow - 8, 0x20, 0x3C, 0x28, 0x10,
                    BrightSkyInterface.GetColor(Brightness, Brightness, Brightness, Alpha));
                Brightness -= SeparatorDarkening - C;
            }
        }

        /// <summary>
        /// PersonalBoardDrawWaku, over the cells.
        /// </summary>
        public void DrawFrame(CustomSpriteBatch g, int Alpha)
        {
            Color FrameColor = BrightSkyInterface.GetAlpha(Alpha);
            Interface.DrawSprite(g, Interface.PersonalBoardSheet, BoardX, BoardY, 0, 0, 0x14, 0xC0, FrameColor);
            Interface.DrawSprite(g, Interface.PersonalBoardSheet, BoardX + 0x14, BoardY, 0x14, 0, 0xC8, 0x14, FrameColor);
            Interface.DrawSprite(g, Interface.PersonalBoardSheet, BoardX + 0xDC, BoardY, 0xDC, 0, 0x24, 0xC0, FrameColor);
            Interface.DrawSprite(g, Interface.PersonalBoardSheet, BoardX + 0x14, BoardY + 0xA0, 0x14, 0xA0, 0xC8, 0x20, FrameColor);
        }

        public void DrawScrollBar(CustomSpriteBatch g, int TopRow, int RowCount, int Alpha)
        {
            if (RowCount <= VisibleRowCount)
            {
                return;
            }

            Color BarColor = BrightSkyInterface.GetAlpha(Alpha);
            int MiddleHeight = Math.Min(456 / RowCount - 8, 105);
            int BarY = ScrollBarY + 114 * TopRow / RowCount;
            Interface.DrawSprite(g, Interface.PersonalBoardSheet, ScrollBarX, BarY, 0xAE, 0x14, 8, 4, BarColor);
            Interface.DrawStretchedSprite(g, Interface.PersonalBoardSheet, new Rectangle(ScrollBarX, BarY + 4, 8, MiddleHeight), 0xAE, 0x18, 8, 4, BarColor);
            Interface.DrawSprite(g, Interface.PersonalBoardSheet, ScrollBarX, BarY + 4 + MiddleHeight, 0xAE, 0x1C, 8, 4, BarColor);
        }

        /// <summary>
        /// The count plate: how many the board holds over its capacity, the count in the second digit row while there is room.
        /// </summary>
        public void DrawCountPlate(CustomSpriteBatch g, int Count, int Capacity, int Alpha)
        {
            int CountRowV = 0xDC;
            if (Count < Capacity)
            {
                CountRowV = 0xE8;
            }

            Color PlateColor = BrightSkyInterface.GetAlpha(Alpha);
            Interface.DrawSprite(g, Interface.PersonalBoardSheet, 0x226, 0x51, 0x100, 0x90, 0x30, 0x30, PlateColor);
            Interface.DrawNumber(g, Interface.PersonalBoardSheet, Capacity, 0x24B, 0x6A, 0x90, 0xDC, 12, 12, 0, PlateColor);
            Interface.DrawNumber(g, Interface.PersonalBoardSheet, Count, 0x248, 0x56, 0x90, CountRowV, 12, 12, 0, PlateColor);
        }

        public void DrawTrash(CustomSpriteBatch g, bool IsPointedAt, int Alpha)
        {
            Trash.Draw(g, TrashY, IsPointedAt, Alpha);
        }
    }
}
