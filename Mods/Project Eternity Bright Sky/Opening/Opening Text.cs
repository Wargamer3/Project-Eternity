using System;
using System.Collections.Generic;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A message window without a frame, shown whole (ClsMes with text_rate 0 and stay_frame off): the lines of one message of a file, which
    /// start at the same place and stand in the middle of the window's rows.
    /// </summary>
    public class OpeningText
    {
        private const int PageArrowSize = 0x10;

        private readonly List<string> ListLine;
        private readonly GaijiTextStyle Style;

        public readonly int Width;

        /// <summary>
        /// The letters and spaces of the message (GetMesLen_system).
        /// </summary>
        public readonly int LetterCount;

        public OpeningText(BrightSkyInterface Interface, byte[] ArrayMessageFile, int MessageNumber, string[] ArrayCharacterName, GaijiTextStyle Style)
        {
            this.Style = Style;
            ListLine = new List<string>();
            Width = 0;
            LetterCount = 0;
            short[] ArrayCode = MonsterScript.ReadMessageCodes(ArrayMessageFile, 0, MessageNumber);
            if (ArrayCode == null)
            {
                return;
            }

            DungeonEventMessage Message = new DungeonEventMessage(ArrayCode, string.Empty, ArrayCharacterName);
            foreach (DungeonEventLine ActiveLine in Message.ListPage[0])
            {
                ListLine.Add(ActiveLine.Text);
                LetterCount += ActiveLine.Text.Length;
                Width = Math.Max(Width, Interface.Font.MeasureWidth(ActiveLine.Text, Style));
            }
        }

        public void Draw(CustomSpriteBatch g, BrightSkyInterface Interface, int X, int Y, int Rows, int Alpha)
        {
            int LineY = GetTop(Y, Rows);
            foreach (string ActiveLine in ListLine)
            {
                Interface.DrawText(g, ActiveLine, X, LineY, Style, Alpha);
                LineY += Style.CharHeight;
            }
        }

        /// <summary>
        /// The arrow under the middle of the text that asks for the next page.
        /// </summary>
        public void DrawPageArrow(CustomSpriteBatch g, BrightSkyInterface Interface, int X, int Y, int Rows, int Alpha)
        {
            if (Interface.PageArrowSheet != null)
            {
                Interface.DrawSprite(g, Interface.PageArrowSheet, X + (Width >> 1) - PageArrowSize / 2, GetTop(Y, Rows) + Style.CharHeight * ListLine.Count, 0, 0,
                    PageArrowSize, PageArrowSize, BrightSkyInterface.GetAlpha(Alpha));
            }
        }

        private int GetTop(int Y, int Rows)
        {
            return Y + (Style.CharHeight * (Rows - ListLine.Count) >> 1);
        }
    }
}
