using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class LobbyCardGrid
    {
        public const int ColumnCount = 7;

        private const int FirstCellX = 300;
        private const int FirstCellY = 330;
        private const int CellWidth = 230;
        private const int CellHeight = 300;
        private const int ColumnStep = 270;
        private const int RowStep = 360;
        private const int VisibleRowCount = 4;
        private const int CursorOffsetX = 120;
        private const int ScrollbarX = 2190;
        private const int RowsPerWheelNotch = 1;

        private readonly Scrollbar RowScrollbar;
        private readonly Rectangle GridArea;

        public int CellCount;
        public int CursorIndex;
        private int FirstVisibleRow;

        public LobbyCardGrid()
        {
            float Ratio = Constants.Height / 2160f;
            GridArea = new Rectangle((int)(FirstCellX * Ratio), (int)(FirstCellY * Ratio), (int)(ColumnCount * ColumnStep * Ratio), (int)(((VisibleRowCount - 1) * RowStep + CellHeight) * Ratio));
            RowScrollbar = new Scrollbar(MenuHelper.sprScrollbarBackground, MenuHelper.sprScrollbar, new Vector2(ScrollbarX * Ratio, GridArea.Y), Ratio, GridArea.Height, 0, OnRowScrollbarChange);
        }

        private void OnRowScrollbarChange(float ScrollbarValue)
        {
            FirstVisibleRow = (int)Math.Round(ScrollbarValue);

            int CursorRow = CursorIndex / ColumnCount;
            int VisibleCursorRow = MathHelper.Clamp(CursorRow, FirstVisibleRow, FirstVisibleRow + VisibleRowCount - 1);
            CursorIndex += (VisibleCursorRow - CursorRow) * ColumnCount;
        }

        public void Update(GameTime gameTime)
        {
            float Ratio = Constants.Height / 2160f;
            int PreviousFirstVisibleRow = FirstVisibleRow;
            RowScrollbar.Update(gameTime);
            RowScrollbar.UpdateMouseWheel(GridArea, RowsPerWheelNotch);

            if (MouseHelper.MouseMoved() || FirstVisibleRow != PreviousFirstVisibleRow)
            {
                for (int C = GetFirstVisibleCell(); C < GetLastVisibleCell(); ++C)
                {
                    if (GetCellRectangle(C, Ratio).Contains(MouseHelper.MouseStateCurrent.Position))
                    {
                        CursorIndex = C;
                    }
                }
            }

            int Column = CursorIndex % ColumnCount;
            if (InputHelper.InputRightPressed())
            {
                if (Column == ColumnCount - 1 || CursorIndex + 1 >= CellCount)
                {
                    CursorIndex -= Column;
                }
                else
                {
                    ++CursorIndex;
                }
            }
            else if (InputHelper.InputLeftPressed())
            {
                if (Column == 0)
                {
                    CursorIndex = Math.Min(CellCount - 1, CursorIndex + ColumnCount - 1);
                }
                else
                {
                    --CursorIndex;
                }
            }
            else if (InputHelper.InputDownPressed())
            {
                if (CursorIndex + ColumnCount < CellCount)
                {
                    CursorIndex += ColumnCount;
                }
                else if (CursorIndex / ColumnCount < (CellCount - 1) / ColumnCount)
                {
                    CursorIndex = CellCount - 1;
                }
            }
            else if (InputHelper.InputUpPressed())
            {
                if (CursorIndex >= ColumnCount)
                {
                    CursorIndex -= ColumnCount;
                }
            }

            ShowCursorRow();
        }

        public void ShowCells(int CellCount, int SelectedCell)
        {
            this.CellCount = CellCount;
            CursorIndex = SelectedCell;
            FirstVisibleRow = 0;
            RowScrollbar.SetValue(0);
            ShowCursorRow();
        }

        private void ShowCursorRow()
        {
            if (CursorIndex >= CellCount)
            {
                CursorIndex = CellCount - 1;
            }

            if (CursorIndex < 0)
            {
                CursorIndex = 0;
            }

            RowScrollbar.ChangeMaxValue((CellCount + ColumnCount - 1) / ColumnCount - VisibleRowCount);

            int CursorRow = CursorIndex / ColumnCount;
            if (CursorRow < FirstVisibleRow)
            {
                FirstVisibleRow = CursorRow;
                RowScrollbar.SetValue(FirstVisibleRow);
            }
            else if (CursorRow >= FirstVisibleRow + VisibleRowCount)
            {
                FirstVisibleRow = CursorRow - VisibleRowCount + 1;
                RowScrollbar.SetValue(FirstVisibleRow);
            }
        }

        public int GetFirstVisibleCell()
        {
            return FirstVisibleRow * ColumnCount;
        }

        public int GetLastVisibleCell()
        {
            return Math.Min(CellCount, (FirstVisibleRow + VisibleRowCount) * ColumnCount);
        }

        public Rectangle GetCellRectangle(int CellIndex, float Ratio)
        {
            int Row = CellIndex / ColumnCount - FirstVisibleRow;
            int Column = CellIndex % ColumnCount;
            return new Rectangle((int)((FirstCellX + Column * ColumnStep) * Ratio), (int)((FirstCellY + Row * RowStep) * Ratio), (int)(CellWidth * Ratio), (int)(CellHeight * Ratio));
        }

        public void DrawCursorAndScrollbar(CustomSpriteBatch g)
        {
            float Ratio = Constants.Height / 2160f;
            if (CellCount > 0)
            {
                Rectangle CursorCell = GetCellRectangle(CursorIndex, Ratio);
                MenuHelper.DrawFingerIcon(g, new Vector2(CursorCell.X - CursorOffsetX * Ratio, CursorCell.Center.Y - 40 * Ratio), 2 * Ratio);
            }

            RowScrollbar.Draw(g);
        }
    }
}
