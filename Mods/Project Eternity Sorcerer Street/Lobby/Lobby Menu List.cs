using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class LobbyMenuList
    {
        private const int FrameX = 150;
        private const int FrameY = 400;
        private const int FrameHeight = 994;
        private const int FirstRowY = 470;
        private const int RowHeight = 108;
        private const int RowTextX = 250;
        private const int CursorX = 40;
        private const int CursorOffsetY = 0;
        private const int VisibleRowCount = 9;
        private const int ScrollbarMargin = 70;
        private const int RowsPerWheelNotch = 1;

        private readonly Texture2D sprFrameTop;
        private readonly SpriteFont fntRow;

        private readonly Scrollbar RowScrollbar;
        private readonly Rectangle RowListArea;
        public readonly List<string> ListRow;
        public readonly List<int> ListUnavailableRowIndex;
        public int CursorIndex;
        private int FirstVisibleRowIndex;
        private bool HasEquippedRow;
        private int EquippedRowIndex;

        public LobbyMenuList(Texture2D sprFrameTop, SpriteFont fntRow)
        {
            this.sprFrameTop = sprFrameTop;
            this.fntRow = fntRow;

            ListRow = new List<string>();
            ListUnavailableRowIndex = new List<int>();

            float Ratio = Constants.Height / 2160f;
            float ScrollbarX = FrameX + sprFrameTop.Width - ScrollbarMargin;
            RowListArea = new Rectangle((int)(FrameX * Ratio), (int)(FirstRowY * Ratio), (int)((ScrollbarX - FrameX) * Ratio), (int)(VisibleRowCount * RowHeight * Ratio));
            RowScrollbar = new Scrollbar(MenuHelper.sprScrollbarBackground, MenuHelper.sprScrollbar, new Vector2(ScrollbarX * Ratio, RowListArea.Y), Ratio, RowListArea.Height, 0, OnRowScrollbarChange);
        }

        private void OnRowScrollbarChange(float ScrollbarValue)
        {
            FirstVisibleRowIndex = (int)Math.Round(ScrollbarValue);
            CursorIndex = MathHelper.Clamp(CursorIndex, FirstVisibleRowIndex, FirstVisibleRowIndex + VisibleRowCount - 1);
        }

        public void Update(GameTime gameTime)
        {
            int PreviousFirstVisibleRowIndex = FirstVisibleRowIndex;
            RowScrollbar.Update(gameTime);
            RowScrollbar.UpdateMouseWheel(RowsPerWheelNotch);

            bool RowUnderMouseChanged = MouseHelper.MouseMoved() || FirstVisibleRowIndex != PreviousFirstVisibleRowIndex;
            if (RowUnderMouseChanged && RowListArea.Contains(MouseHelper.MouseStateCurrent.X, MouseHelper.MouseStateCurrent.Y))
            {
                int MouseRowIndex = FirstVisibleRowIndex + (MouseHelper.MouseStateCurrent.Y - RowListArea.Y) * VisibleRowCount / RowListArea.Height;
                if (MouseRowIndex < ListRow.Count)
                {
                    CursorIndex = MouseRowIndex;
                }
            }

            if (InputHelper.InputUpPressed())
            {
                --CursorIndex;
                if (CursorIndex < 0)
                {
                    CursorIndex = ListRow.Count - 1;
                }
            }
            else if (InputHelper.InputDownPressed())
            {
                ++CursorIndex;
                if (CursorIndex >= ListRow.Count)
                {
                    CursorIndex = 0;
                }
            }

            ShowCursorRow();
        }

        public void SelectRow(int RowIndex)
        {
            CursorIndex = RowIndex;
            ShowCursorRow();
        }

        public void SetEquippedRow(int RowIndex)
        {
            HasEquippedRow = true;
            EquippedRowIndex = RowIndex;
        }

        private void ShowCursorRow()
        {
            if (CursorIndex >= ListRow.Count)
            {
                CursorIndex = ListRow.Count - 1;
            }

            RowScrollbar.ChangeMaxValue(ListRow.Count - VisibleRowCount);

            if (CursorIndex < FirstVisibleRowIndex)
            {
                FirstVisibleRowIndex = CursorIndex;
                RowScrollbar.SetValue(FirstVisibleRowIndex);
            }
            else if (CursorIndex >= FirstVisibleRowIndex + VisibleRowCount)
            {
                FirstVisibleRowIndex = CursorIndex - VisibleRowCount + 1;
                RowScrollbar.SetValue(FirstVisibleRowIndex);
            }
        }

        public void Draw(CustomSpriteBatch g)
        {
            float Ratio = Constants.Height / 2160f;
            Color ColorBox = Color.FromNonPremultiplied(204, 204, 204, 255);
            Color ColorText = Color.FromNonPremultiplied(65, 70, 65, 255);
            Color ColorEquipped = Color.FromNonPremultiplied(20, 130, 40, 255);
            Color ColorUnavailable = Color.FromNonPremultiplied(150, 150, 150, 255);

            float DrawX = FrameX * Ratio;
            float DrawY = FrameY * Ratio;
            int BoxHeight = (int)(FrameHeight * Ratio);

            g.Draw(sprFrameTop, new Vector2(DrawX, DrawY), null, Color.White, 0f, Vector2.Zero, Ratio, SpriteEffects.None, 0.9f);
            g.Draw(GameScreen.sprPixel, new Rectangle((int)DrawX, (int)(DrawY + sprFrameTop.Height * Ratio), (int)(sprFrameTop.Width * Ratio), BoxHeight), null, ColorBox, 0f, Vector2.Zero, SpriteEffects.None, 0.9f);
            g.Draw(sprFrameTop, new Vector2(DrawX, DrawY + sprFrameTop.Height * Ratio + BoxHeight), null, Color.White, 0f, Vector2.Zero, Ratio, SpriteEffects.FlipVertically, 0.9f);

            int LastVisibleRowIndex = Math.Min(ListRow.Count, FirstVisibleRowIndex + VisibleRowCount);
            for (int R = FirstVisibleRowIndex; R < LastVisibleRowIndex; ++R)
            {
                float RowY = (FirstRowY + (R - FirstVisibleRowIndex) * RowHeight) * Ratio;
                Color ColorRow = ColorText;
                if (HasEquippedRow && R == EquippedRowIndex)
                {
                    ColorRow = ColorEquipped;
                }
                else if (ListUnavailableRowIndex.Contains(R))
                {
                    ColorRow = ColorUnavailable;
                }

                g.DrawString(fntRow, ListRow[R], new Vector2(RowTextX * Ratio, RowY + RowHeight * Ratio / 2 - fntRow.LineSpacing / 2), ColorRow);
            }

            RowScrollbar.Draw(g);

            MenuHelper.DrawFingerIcon(g, new Vector2(CursorX * Ratio, (FirstRowY + CursorOffsetY + (CursorIndex - FirstVisibleRowIndex) * RowHeight) * Ratio), 2 * Ratio);
        }
    }
}
