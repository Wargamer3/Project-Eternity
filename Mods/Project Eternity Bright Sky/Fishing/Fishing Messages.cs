using System;
using System.Collections.Generic;
using System.Globalization;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The messages of fishing and their windows: the names and numbers ClsMes puts in them (mes_no, values and value) and the plain box around
    /// their text.
    /// </summary>
    public static class FishingMessages
    {
        public const int WalkHelp = 200;
        public const int WalkHelpWithBait = 201;
        public const int BaitLost = 210;
        public const int Catch = 2000;
        public const int ExchangeQuestion = 202;
        public const int TooManyItems = 203;
        public const int NoPointWindow = 205;
        public const int NotEnoughPoints = 217;

        /// <summary>
        /// mes_no[0], values[0] and value; the values after the first count down from its code.
        /// </summary>
        private const short NameCode = -0x402;
        private const short FirstValueCode = -0x406;
        private const short WindowValueCode = -0x401;
        private const int FrameWidth = 0x10;
        private const int FrameHeight = 0xE;

        /// <summary>
        /// GetPos_AbsPosSet's area: a small window stands in the middle of its third of it.
        /// </summary>
        private const int AreaX = 0x10;
        private const int AreaY = 0x10;
        private const int AreaWidth = 0x260;
        private const int AreaHeight = 0x1A0;
        private const int AreaThirds = 3;
        private const int WindowAlpha = 100;

        /// <summary>
        /// The message with its name and its numbers in place; null when the file has none of that number.
        /// </summary>
        public static DungeonEventMessage Create(byte[] ArrayMessage, int MessageNumber, string Name, int[] ArrayValue)
        {
            if (ArrayMessage == null)
            {
                return null;
            }

            short[] ArrayCode = MonsterScript.ReadMessageCodes(ArrayMessage, 0, MessageNumber);
            if (ArrayCode == null)
            {
                return null;
            }

            List<short> ListCode = new List<short>();
            foreach (short Code in ArrayCode)
            {
                if (Code == NameCode)
                {
                    AddText(ListCode, Name);
                }
                else if (Code == WindowValueCode && ArrayValue.Length > 0)
                {
                    AddText(ListCode, ArrayValue[0].ToString(CultureInfo.InvariantCulture));
                }
                else if (Code <= FirstValueCode && Code > FirstValueCode - ArrayValue.Length)
                {
                    AddText(ListCode, ArrayValue[FirstValueCode - Code].ToString(CultureInfo.InvariantCulture));
                }
                else
                {
                    ListCode.Add(Code);
                }
            }

            return new DungeonEventMessage(ListCode.ToArray());
        }

        /// <summary>
        /// The first line of a message, such as a fish's name; empty when there is none.
        /// </summary>
        public static string GetLine(byte[] ArrayMessage, int MessageNumber)
        {
            DungeonEventMessage LineMessage = Create(ArrayMessage, MessageNumber, string.Empty, new int[0]);
            if (LineMessage == null)
            {
                return string.Empty;
            }

            return LineMessage.ListPage[0][0].Text;
        }

        /// <summary>
        /// The message's first page in a box, its text at (TextX, TextY).
        /// </summary>
        public static void DrawFramed(CustomSpriteBatch g, BrightSkyInterface Interface, DungeonEventMessage Message, int TextX, int TextY, int Alpha)
        {
            if (Message == null)
            {
                return;
            }

            GaijiTextStyle Style = GaijiFont.MenuStyle;
            List<DungeonEventLine> ListLine = Message.ListPage[0];
            Interface.DrawWindow(g, TextX - FrameWidth, TextY - FrameHeight, GetFrameWidth(Interface, ListLine, Style), GetFrameHeight(ListLine, Style),
                WindowAlpha * Alpha / BrightSkyInterface.FullIntensity);
            DrawLines(g, Interface, ListLine, TextX, TextY, Style, Alpha);
        }

        /// <summary>
        /// The same, placed by GetPos_AbsPosSet: Column and Row 0, 1 or 2 for the left, the middle and the right, the top, the middle and the
        /// bottom.
        /// </summary>
        public static void DrawPlaced(CustomSpriteBatch g, BrightSkyInterface Interface, DungeonEventMessage Message, int Column, int Row, int Alpha)
        {
            if (Message == null)
            {
                return;
            }

            GaijiTextStyle Style = GaijiFont.MenuStyle;
            List<DungeonEventLine> ListLine = Message.ListPage[0];
            int X = GetPlace(AreaX, AreaWidth, GetFrameWidth(Interface, ListLine, Style), Column);
            int Y = GetPlace(AreaY, AreaHeight, GetFrameHeight(ListLine, Style), Row);
            DrawFramed(g, Interface, Message, X + FrameWidth, Y + FrameHeight, Alpha);
        }

        /// <summary>
        /// GetPos_AbsPosSet on one side: a window under a third of the area is centred in its third, a larger one lies against its edge.
        /// </summary>
        public static int GetPlace(int Start, int Length, int WindowLength, int Third)
        {
            if (Third == 1)
            {
                return Start + Length / 2 - WindowLength / 2;
            }

            if (WindowLength < Length / AreaThirds)
            {
                return Start + Length * (Third * 2 + 1) / (AreaThirds * 2) - WindowLength / 2;
            }

            if (Third == 0)
            {
                return Start;
            }

            return Start + Length - WindowLength;
        }

        private static void DrawLines(CustomSpriteBatch g, BrightSkyInterface Interface, List<DungeonEventLine> ListLine, int X, int Y, GaijiTextStyle Style, int Alpha)
        {
            for (int L = 0; L < ListLine.Count; ++L)
            {
                Interface.DrawText(g, ListLine[L].Text, X, Y + L * Style.CharHeight, Style, Alpha);
            }
        }

        private static int GetFrameWidth(BrightSkyInterface Interface, List<DungeonEventLine> ListLine, GaijiTextStyle Style)
        {
            int Widest = 0;
            foreach (DungeonEventLine ActiveLine in ListLine)
            {
                Widest = Math.Max(Widest, Interface.Font.MeasureWidth(ActiveLine.Text, Style));
            }

            return Widest + FrameWidth * 2;
        }

        private static int GetFrameHeight(List<DungeonEventLine> ListLine, GaijiTextStyle Style)
        {
            return ListLine.Count * Style.CharHeight + FrameHeight * 2;
        }

        private static void AddText(List<short> ListCode, string Text)
        {
            foreach (char Letter in Text)
            {
                ListCode.Add(DungeonEventMessage.GetLetterCode(Letter));
            }
        }
    }
}
