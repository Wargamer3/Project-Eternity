using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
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

        private readonly Texture2D sprFrameTop;
        private readonly SpriteFont fntRow;

        public readonly List<string> ListRow;
        public int CursorIndex;
        private int FirstVisibleRowIndex;

        public LobbyMenuList(Texture2D sprFrameTop, SpriteFont fntRow)
        {
            this.sprFrameTop = sprFrameTop;
            this.fntRow = fntRow;

            ListRow = new List<string>();
        }

        public void Update()
        {
            float Ratio = Constants.Height / 2160f;
            float FrameLeft = FrameX * Ratio;
            float FrameRight = FrameLeft + sprFrameTop.Width * Ratio;

            if (MouseHelper.MouseMoved() && MouseHelper.MouseStateCurrent.X >= FrameLeft && MouseHelper.MouseStateCurrent.X < FrameRight)
            {
                int MouseRow = (int)Math.Floor((MouseHelper.MouseStateCurrent.Y - FirstRowY * Ratio) / (RowHeight * Ratio));
                if (MouseRow >= 0 && MouseRow < VisibleRowCount && FirstVisibleRowIndex + MouseRow < ListRow.Count)
                {
                    CursorIndex = FirstVisibleRowIndex + MouseRow;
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

        private void ShowCursorRow()
        {
            if (CursorIndex >= ListRow.Count)
            {
                CursorIndex = ListRow.Count - 1;
            }

            if (CursorIndex < FirstVisibleRowIndex)
            {
                FirstVisibleRowIndex = CursorIndex;
            }
            else if (CursorIndex >= FirstVisibleRowIndex + VisibleRowCount)
            {
                FirstVisibleRowIndex = CursorIndex - VisibleRowCount + 1;
            }
        }

        public void Draw(CustomSpriteBatch g)
        {
            float Ratio = Constants.Height / 2160f;
            Color ColorBox = Color.FromNonPremultiplied(204, 204, 204, 255);
            Color ColorText = Color.FromNonPremultiplied(65, 70, 65, 255);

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
                g.DrawString(fntRow, ListRow[R], new Vector2(RowTextX * Ratio, RowY + RowHeight * Ratio / 2 - fntRow.LineSpacing / 2), ColorText);
            }

            Vector2 ArrowOrigin = new Vector2(MenuHelper.sprArrowUp.Width / 2, MenuHelper.sprArrowUp.Height / 2);
            float ArrowX = DrawX + sprFrameTop.Width * Ratio / 2;
            if (FirstVisibleRowIndex > 0)
            {
                g.Draw(MenuHelper.sprArrowUp, new Vector2(ArrowX, (FirstRowY - RowHeight / 4) * Ratio), null, Color.White, 0f, ArrowOrigin, Ratio * 2, SpriteEffects.None, 0f);
            }

            if (LastVisibleRowIndex < ListRow.Count)
            {
                g.Draw(MenuHelper.sprArrowUp, new Vector2(ArrowX, (FirstRowY + VisibleRowCount * RowHeight + RowHeight / 4) * Ratio), null, Color.White, 0f, ArrowOrigin, Ratio * 2, SpriteEffects.FlipVertically, 0f);
            }

            MenuHelper.DrawFingerIcon(g, new Vector2(CursorX * Ratio, (FirstRowY + CursorOffsetY + (CursorIndex - FirstVisibleRowIndex) * RowHeight) * Ratio));
        }
    }
}
