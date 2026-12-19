using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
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

        public int CellCount;
        public int CursorIndex;
        private int FirstVisibleRow;

        public void Update()
        {
            float Ratio = Constants.Height / 2160f;
            if (MouseHelper.MouseMoved())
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

        public void SelectCell(int CellIndex)
        {
            CursorIndex = CellIndex;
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

            int CursorRow = CursorIndex / ColumnCount;
            if (CursorRow < FirstVisibleRow)
            {
                FirstVisibleRow = CursorRow;
            }
            else if (CursorRow >= FirstVisibleRow + VisibleRowCount)
            {
                FirstVisibleRow = CursorRow - VisibleRowCount + 1;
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

        public void DrawCursorAndArrows(CustomSpriteBatch g)
        {
            float Ratio = Constants.Height / 2160f;
            if (CellCount > 0)
            {
                Rectangle CursorCell = GetCellRectangle(CursorIndex, Ratio);
                MenuHelper.DrawFingerIcon(g, new Vector2(CursorCell.X - CursorOffsetX * Ratio, CursorCell.Center.Y - 40 * Ratio));
            }

            Vector2 ArrowOrigin = new Vector2(MenuHelper.sprArrowUp.Width / 2, MenuHelper.sprArrowUp.Height / 2);
            float ArrowX = (FirstCellX + (ColumnCount - 1) * ColumnStep / 2 + CellWidth / 2) * Ratio;
            if (FirstVisibleRow > 0)
            {
                g.Draw(MenuHelper.sprArrowUp, new Vector2(ArrowX, (FirstCellY - 40) * Ratio), null, Color.White, 0f, ArrowOrigin, Ratio * 2, SpriteEffects.None, 0f);
            }

            if (GetLastVisibleCell() < CellCount)
            {
                g.Draw(MenuHelper.sprArrowUp, new Vector2(ArrowX, (FirstCellY + VisibleRowCount * RowStep) * Ratio), null, Color.White, 0f, ArrowOrigin, Ratio * 2, SpriteEffects.FlipVertically, 0f);
            }
        }
    }
}
