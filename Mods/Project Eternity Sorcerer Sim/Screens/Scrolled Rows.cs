using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// Rows of text with a cursor, for the keyboard and the mouse, in a column that can hold more of them than it shows.
    /// </summary>
    public sealed class ScrolledRows
    {
        private readonly Rectangle ColumnBounds;
        private readonly int RowHeight;
        private readonly int VisibleRowCount;
        public int RowCount;
        public int CursorIndex;
        private int FirstVisibleRow;

        public ScrolledRows(Rectangle ColumnBounds, int RowHeight)
        {
            this.ColumnBounds = ColumnBounds;
            this.RowHeight = RowHeight;
            VisibleRowCount = ColumnBounds.Height / RowHeight;
        }

        public void ShowRows(int ShownRowCount, int ChosenIndex)
        {
            RowCount = ShownRowCount;
            CursorIndex = Math.Clamp(ChosenIndex, 0, Math.Max(0, RowCount - 1));
            FirstVisibleRow = 0;
            ShowCursor();
        }

        public bool IsPointed()
        {
            return ColumnBounds.Contains(MouseHelper.MouseStateCurrent.Position);
        }

        // The row under the mouse, or -1.
        public int GetPointedRow()
        {
            for (int R = FirstVisibleRow; R < GetEndVisibleRow(); R++)
            {
                if (GetRowBounds(R).Contains(MouseHelper.MouseStateCurrent.Position))
                {
                    return R;
                }
            }

            return -1;
        }

        public void MoveCursor(int RowStep)
        {
            CursorIndex = Math.Clamp(CursorIndex + RowStep, 0, Math.Max(0, RowCount - 1));
            ShowCursor();
        }

        // The wheel moves the rows under the mouse, and the cursor stays among those on screen.
        public void Scroll(int RowStep)
        {
            FirstVisibleRow = Math.Clamp(FirstVisibleRow + RowStep, 0, Math.Max(0, RowCount - VisibleRowCount));
            CursorIndex = Math.Clamp(CursorIndex, FirstVisibleRow, Math.Max(FirstVisibleRow, GetEndVisibleRow() - 1));
        }

        private void ShowCursor()
        {
            if (CursorIndex < FirstVisibleRow)
            {
                FirstVisibleRow = CursorIndex;
            }
            else if (CursorIndex >= FirstVisibleRow + VisibleRowCount)
            {
                FirstVisibleRow = CursorIndex - VisibleRowCount + 1;
            }
        }

        public int GetFirstVisibleRow()
        {
            return FirstVisibleRow;
        }

        // The row after the last one on screen.
        public int GetEndVisibleRow()
        {
            return Math.Min(RowCount, FirstVisibleRow + VisibleRowCount);
        }

        public bool HasRowsBelow()
        {
            return GetEndVisibleRow() < RowCount;
        }

        public Rectangle GetRowBounds(int Row)
        {
            return new Rectangle(ColumnBounds.X, ColumnBounds.Y + (Row - FirstVisibleRow) * RowHeight, ColumnBounds.Width, RowHeight - 4);
        }
    }
}
