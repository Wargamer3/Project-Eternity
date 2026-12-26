using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.GameScreens.SorcererStreetScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// Rows of cards with a cursor, for the keyboard and the mouse. It only knows how many cards there are and where each one goes.
    /// </summary>
    public sealed class CardGrid
    {
        // Measured on a screen 1080 pixels high.
        private const int ColumnCount = 6;
        private const int VisibleRowCount = 4;
        private const int FirstCellX = 48;
        private const int FirstCellY = 164;
        private const int CellWidth = 156;
        private const int CellHeight = 195;
        private const int ColumnStep = 176;
        private const int RowStep = 213;
        private const int ScrollbarX = 1108;

        private readonly Scrollbar RowScrollbar;
        private readonly float Ratio;
        public int CursorIndex;
        private int CellCount;
        private int FirstVisibleRow;

        public CardGrid()
        {
            Ratio = Constants.Height / 1080f;
            int GridHeight = Convert.ToInt32(((VisibleRowCount - 1) * RowStep + CellHeight) * Ratio);
            RowScrollbar = new Scrollbar(MenuHelper.sprScrollbarBackground, MenuHelper.sprScrollbar, new Vector2(ScrollbarX, FirstCellY) * Ratio, Ratio / 3f, GridHeight, 0, OnRowScrollbarChange);
        }

        public void ShowCells(int ShownCellCount)
        {
            CellCount = ShownCellCount;
            CursorIndex = 0;
            FirstVisibleRow = 0;
            RowScrollbar.ChangeMaxValue((CellCount + ColumnCount - 1) / ColumnCount - VisibleRowCount);
            RowScrollbar.SetValue(0);
        }

        // The cursor stays among the rows on screen.
        private void OnRowScrollbarChange(float ScrollbarValue)
        {
            FirstVisibleRow = Convert.ToInt32(ScrollbarValue);
            int CursorRow = CursorIndex / ColumnCount;
            int VisibleCursorRow = Math.Clamp(CursorRow, FirstVisibleRow, FirstVisibleRow + VisibleRowCount - 1);
            CursorIndex = Math.Clamp(CursorIndex + (VisibleCursorRow - CursorRow) * ColumnCount, 0, Math.Max(0, CellCount - 1));
        }

        public void Update(GameTime gameTime)
        {
            int PreviousFirstVisibleRow = FirstVisibleRow;
            RowScrollbar.Update(gameTime);
            RowScrollbar.UpdateMouseWheel(1f);
            int PointedCell = GetPointedCell();
            if (PointedCell >= 0 && (MouseHelper.MouseMoved() || FirstVisibleRow != PreviousFirstVisibleRow))
            {
                CursorIndex = PointedCell;
            }

            if (InputHelper.InputRightPressed())
            {
                CursorIndex = Math.Min(CursorIndex + 1, Math.Max(0, CellCount - 1));
            }
            else if (InputHelper.InputLeftPressed())
            {
                CursorIndex = Math.Max(CursorIndex - 1, 0);
            }
            else if (InputHelper.InputDownPressed())
            {
                // From a full row to a shorter last one, the cursor goes to its last card.
                if (CursorIndex / ColumnCount < (CellCount - 1) / ColumnCount)
                {
                    CursorIndex = Math.Min(CursorIndex + ColumnCount, CellCount - 1);
                }
            }
            else if (InputHelper.InputUpPressed() && CursorIndex >= ColumnCount)
            {
                CursorIndex -= ColumnCount;
            }

            ShowCursorRow();
        }

        private void ShowCursorRow()
        {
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

        // The cell under the mouse, or -1.
        public int GetPointedCell()
        {
            for (int C = GetFirstVisibleCell(); C < GetEndVisibleCell(); C++)
            {
                if (GetCellBounds(C).Contains(MouseHelper.MouseStateCurrent.Position))
                {
                    return C;
                }
            }

            return -1;
        }

        public int GetFirstVisibleCell()
        {
            return FirstVisibleRow * ColumnCount;
        }

        // The cell after the last one on screen.
        public int GetEndVisibleCell()
        {
            return Math.Min(CellCount, (FirstVisibleRow + VisibleRowCount) * ColumnCount);
        }

        public Rectangle GetCellBounds(int CellIndex)
        {
            int CellX = FirstCellX + CellIndex % ColumnCount * ColumnStep;
            int CellY = FirstCellY + (CellIndex / ColumnCount - FirstVisibleRow) * RowStep;
            return new Rectangle(Convert.ToInt32(CellX * Ratio), Convert.ToInt32(CellY * Ratio), Convert.ToInt32(CellWidth * Ratio), Convert.ToInt32(CellHeight * Ratio));
        }

        public void DrawScrollbar(CustomSpriteBatch g)
        {
            if (CellCount > VisibleRowCount * ColumnCount)
            {
                RowScrollbar.Draw(g);
            }
        }
    }
}
