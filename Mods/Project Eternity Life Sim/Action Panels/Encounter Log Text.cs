using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The latest entries of an encounter's result log in a column on the right of the screen, newest at the bottom,
    // drawn with the log's own text parsing and as many as fit in the given height.
    public static class EncounterLogText
    {
        // The log parser wraps entries at 300 pixels; the column leaves a margin around them.
        const int ColumnWidth = 320;
        const int RightMargin = 24;
        const int EntrySpacing = 6;
        // How far an outcome lies right of the action that brought it about.
        const int IndentWidth = 20;

        // Where the column starts in a pane.
        public static int GetLeft(int PaneWidth)
        {
            return PaneWidth - ColumnWidth - RightMargin;
        }

        public static void Draw(CustomSpriteBatch g, Skirmish Fight, int Top, int MaxHeight)
        {
            int Left = GetLeft(g.GraphicsDevice.Viewport.Width);
            int FirstShownEntry = Fight.ResultLog.ListLog.Count;
            int UsedHeight = 0;
            for (int L = Fight.ResultLog.ListLog.Count - 1; L >= 0; L--)
            {
                int EntryHeight = GetEntryHeight(Fight.ResultLog.ListLog[L]) + EntrySpacing;
                if (UsedHeight + EntryHeight > MaxHeight)
                {
                    break;
                }

                UsedHeight += EntryHeight;
                FirstShownEntry = L;
            }

            Vector2 TextPosition = new Vector2(Left, Top);
            for (int L = FirstShownEntry; L < Fight.ResultLog.ListLog.Count; L++)
            {
                ActionLogHolder.ActionLog ShownLog = Fight.ResultLog.ListLog[L];
                TextPosition.X = Left + ShownLog.Indent * IndentWidth;
                if (ShownLog.DescriptionText == null)
                {
                    TextHelper.DrawText(g, ShownLog.TextLogged, TextPosition, Color.White);
                }
                else
                {
                    ShownLog.DescriptionText.Draw(g, TextPosition);
                }

                TextPosition.Y += GetEntryHeight(ShownLog) + EntrySpacing;
            }
        }

        public static void DrawHeader(CustomSpriteBatch g, string Text, int Top)
        {
            TextHelper.DrawText(g, Text, new Vector2(GetLeft(g.GraphicsDevice.Viewport.Width), Top), Color.LightGray);
        }

        static int GetEntryHeight(ActionLogHolder.ActionLog ShownLog)
        {
            if (ShownLog.DescriptionText == null)
            {
                return TextHelper.fntShadowFont.LineSpacing;
            }

            return Convert.ToInt32(ShownLog.DescriptionText.SizeBox.Y);
        }
    }
}
