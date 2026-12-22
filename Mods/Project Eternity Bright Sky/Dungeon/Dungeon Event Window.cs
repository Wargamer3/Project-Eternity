using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The message window an event script opens (window 1, BtEventMes0): a plain box at the bottom centre of the screen (auto_pos 8) whose
    /// page types out a few letters a tick. A page waits for OK when it is shown in full; the last page is then complete. A menu shows its
    /// whole text at once with a hand pointing at the chosen row, the other rows dimmed.
    /// ClsMes::Draw's page arrow (syst04) blinks under the middle of the text, 16 ticks on in 32 starting off, once the page is shown in full
    /// with no hand, or waits for OK, while the window's page_arrow is on (_SET_MES_OKURI).
    /// </summary>
    public class DungeonEventWindow
    {
        /// <summary>
        /// Letters typed a tick: 0.3 with the normal message speed, 0.6 with the speedy one (BtSystemScriptInit, the options' config[4]). A draw
        /// speed of 0 shows the page at once.
        /// </summary>
        public static float TextRate = BrightSkyOptions.NormalTextRate;
        public const int NoCursor = -1;

        private const int PaddingWidth = 24;
        private const int PaddingHeight = 14;
        private const int CursorWidth = 40;
        private const int BottomMargin = 40;
        private const int CornerMargin = 0x10;
        private const int WindowAlpha = 100;
        private const int HandU = 0x60;
        private const int HandV = 0x60;
        private const int HandSize = 32;
        private const int DimmedAlpha = 0x50;
        private const int PageArrowSize = 0x10;
        private const int PageArrowBlinkShift = 4;
        private const int BalloonHandLeft = 0xC;
        private const int BalloonHandUp = 4;

        /// <summary>
        /// The window's page_arrow, on from the start (BtEventMes0, gameloop) until a script turns it off.
        /// </summary>
        public bool IsPageArrowShown;

        /// <summary>
        /// auto_pos 1, the top left corner, as the fish caught are told; the bottom centre otherwise.
        /// </summary>
        public bool IsAtTopLeft;

        private DungeonEventMessage Message;
        private int Page;
        private float ShownLetters;
        private float DrawSpeed;
        private int _Cursor;
        private float CursorY;
        private int Blink;

        public DungeonEventWindow()
        {
            IsPageArrowShown = true;
            IsAtTopLeft = false;
            Blink = 0;
            Message = null;
            Page = 0;
            ShownLetters = 0f;
            DrawSpeed = TextRate;
            _Cursor = NoCursor;
            CursorY = 0f;
        }

        public bool IsOpen
        {
            get
            {
                return Message != null;
            }
        }

        public int Cursor
        {
            get
            {
                return _Cursor;
            }
        }

        /// <summary>
        /// _CHECK_MES_COMPLETE: the last page is shown in full.
        /// </summary>
        public bool IsComplete
        {
            get
            {
                return IsOpen && Page == Message.ListPage.Count - 1 && IsPageShown;
            }
        }

        /// <summary>
        /// _CHECK_MES_WAIT: a page before the last is shown in full and waits for OK.
        /// </summary>
        public bool IsWaiting
        {
            get
            {
                return IsOpen && Page < Message.ListPage.Count - 1 && IsPageShown;
            }
        }

        public bool IsPageShown
        {
            get
            {
                return ShownLetters >= Message.GetLetterCount(Page);
            }
        }

        /// <summary>
        /// _MES_MAKE: the window opens on the message's first page, typing at the normal rate.
        /// </summary>
        public void Open(DungeonEventMessage NewMessage)
        {
            Message = NewMessage;
            Page = 0;
            ShownLetters = 0f;
            DrawSpeed = TextRate;
            _Cursor = NoCursor;
            Blink = 0;
        }

        /// <summary>
        /// _MES_CLOSE: the window goes away and the next one types at the normal rate again.
        /// </summary>
        public void Close()
        {
            Message = null;
            DrawSpeed = TextRate;
            _Cursor = NoCursor;
        }

        /// <summary>
        /// _MES_NEXTPAGE: the next page starts typing, at once when the draw speed was set to 0.
        /// </summary>
        public void NextPage()
        {
            if (!IsOpen || Page >= Message.ListPage.Count - 1)
            {
                return;
            }

            ++Page;
            ShownLetters = 0f;
            Blink = 0;
            if (DrawSpeed <= 0f)
            {
                ShownLetters = Message.GetLetterCount(Page);
            }
        }

        /// <summary>
        /// _SET_MES_DRAWSPEED: letters a tick; 0 shows the rest of the page at once.
        /// </summary>
        public void SetDrawSpeed(float Speed)
        {
            DrawSpeed = Speed;
            if (IsOpen && DrawSpeed <= 0f)
            {
                ShownLetters = Message.GetLetterCount(Page);
            }
        }

        /// <summary>
        /// _SET_MES_CURSOR: the row the hand points at, or -1 for none. The hand jumps to the first row it is given.
        /// </summary>
        public void SetCursor(int Row)
        {
            if (_Cursor == NoCursor)
            {
                CursorY = Row * GaijiFont.EventStyle.CharHeight;
            }

            _Cursor = Row;
        }

        /// <summary>
        /// Whether the page arrow shows this tick: on for the window, the page shown in full with no hand or waiting for OK, and in the lit half
        /// of its blink.
        /// </summary>
        public bool IsPageArrowLit
        {
            get
            {
                return IsOpen && IsPageArrowShown && IsPageShown && (_Cursor == NoCursor || IsWaiting) && ((Blink >> PageArrowBlinkShift) & 1) != 0;
            }
        }

        /// <summary>
        /// One tick: the page types on, the hand moves halfway to its row and the blink counts on.
        /// </summary>
        public void Update()
        {
            if (!IsOpen)
            {
                return;
            }

            ++Blink;

            if (DrawSpeed <= 0f)
            {
                ShownLetters = Message.GetLetterCount(Page);
            }
            else
            {
                ShownLetters = Math.Min(ShownLetters + DrawSpeed, Message.GetLetterCount(Page));
            }

            if (_Cursor != NoCursor)
            {
                CursorY += (_Cursor * GaijiFont.EventStyle.CharHeight - CursorY) * 0.5f;
            }
        }

        /// <summary>
        /// NeedMesWinWH: the letters of the message's widest line and the lines of its longest page.
        /// </summary>
        public void GetTextSize(out int Columns, out int Rows)
        {
            Columns = 0;
            Rows = 0;
            if (!IsOpen)
            {
                return;
            }

            foreach (List<DungeonEventLine> ActivePage in Message.ListPage)
            {
                Rows = Math.Max(Rows, ActivePage.Count);
                foreach (DungeonEventLine ActiveLine in ActivePage)
                {
                    Columns = Math.Max(Columns, ActiveLine.Text.Length);
                }
            }
        }

        /// <summary>
        /// The page's text from a balloon's text corner (ClsMes::DrawMesWin): the rows the hand is not on dimmed, the hand two letters and 12
        /// left of the text (PAL), 4 up, and the page arrow under the middle of the balloon's columns.
        /// </summary>
        public void DrawText(CustomSpriteBatch g, BrightSkyInterface Interface, int TextX, int TextY, int Columns, int Rows, GaijiTextStyle Style)
        {
            if (!IsOpen)
            {
                return;
            }

            List<DungeonEventLine> ListLine = Message.ListPage[Page];
            int LettersLeft = (int)ShownLetters;
            for (int L = 0; L < ListLine.Count && LettersLeft > 0; ++L)
            {
                string ShownText = ListLine[L].Text;
                if (ShownText.Length > LettersLeft)
                {
                    ShownText = ShownText.Substring(0, LettersLeft);
                }

                LettersLeft -= ShownText.Length;
                int TextColor = Style.DefaultColor;
                if (ListLine[L].IsHighlighted)
                {
                    TextColor = GaijiFont.Gold;
                }

                int TextAlpha = BrightSkyInterface.FullIntensity;
                if (_Cursor != NoCursor && L != _Cursor)
                {
                    TextAlpha = DimmedAlpha;
                }

                Interface.DrawText(g, ShownText, TextX, TextY + L * Style.CharHeight, Style, TextColor, TextAlpha);
            }

            if (_Cursor != NoCursor)
            {
                int HandX = TextX - BalloonHandLeft - Style.CharWidth * 2;
                int HandY = TextY + (int)CursorY - BalloonHandUp;
                Interface.DrawSprite(g, Interface.GaijiSheet, HandX, HandY, HandU, HandV, HandSize, HandSize);
            }

            if (IsPageArrowLit && Interface.PageArrowSheet != null)
            {
                int ArrowX = TextX + (Style.CharWidth * Columns >> 1) - PageArrowSize / 2;
                int ArrowY = TextY + Style.CharHeight * Rows;
                Interface.DrawSprite(g, Interface.PageArrowSheet, ArrowX, ArrowY, 0, 0, PageArrowSize, PageArrowSize);
            }
        }

        public void Draw(CustomSpriteBatch g, BrightSkyInterface Interface)
        {
            if (!IsOpen)
            {
                return;
            }

            GaijiTextStyle Style = GaijiFont.EventStyle;
            int LineHeight = Style.CharHeight;
            List<DungeonEventLine> ListLine = Message.ListPage[Page];
            int TextWidth = 0;
            foreach (DungeonEventLine ActiveLine in ListLine)
            {
                TextWidth = Math.Max(TextWidth, Interface.Font.MeasureWidth(ActiveLine.Text, Style));
            }

            int TextX = PaddingWidth;
            if (_Cursor != NoCursor)
            {
                TextX += CursorWidth;
            }

            int WindowWidth = TextX + TextWidth + PaddingWidth;
            int WindowHeight = ListLine.Count * LineHeight + PaddingHeight * 2;
            int WindowX = (BrightSkyInterface.ScreenWidth - WindowWidth) / 2;
            int WindowY = BrightSkyInterface.ScreenHeight - BottomMargin - WindowHeight;
            if (IsAtTopLeft)
            {
                WindowX = CornerMargin;
                WindowY = CornerMargin;
            }

            Interface.DrawWindow(g, WindowX, WindowY, WindowWidth, WindowHeight, WindowAlpha);

            int LettersLeft = (int)ShownLetters;
            for (int L = 0; L < ListLine.Count && LettersLeft > 0; ++L)
            {
                string ShownText = ListLine[L].Text;
                if (ShownText.Length > LettersLeft)
                {
                    ShownText = ShownText.Substring(0, LettersLeft);
                }

                LettersLeft -= ShownText.Length;

                int TextColor = Style.DefaultColor;
                if (ListLine[L].IsHighlighted)
                {
                    TextColor = GaijiFont.Gold;
                }

                int TextAlpha = BrightSkyInterface.FullIntensity;
                if (_Cursor != NoCursor && L != _Cursor)
                {
                    TextAlpha = DimmedAlpha;
                }

                Interface.DrawText(g, ShownText, WindowX + TextX, WindowY + PaddingHeight + L * LineHeight, Style, TextColor, TextAlpha);
            }

            if (_Cursor != NoCursor)
            {
                int HandX = WindowX + TextX - CursorWidth + 4;
                int HandY = WindowY + PaddingHeight + (int)CursorY - 8;
                Interface.DrawSprite(g, Interface.GaijiSheet, HandX + 5, HandY + 3, HandU, HandV, HandSize, HandSize, BrightSkyInterface.GetColor(0, 0, 0, 100));
                Interface.DrawSprite(g, Interface.GaijiSheet, HandX, HandY, HandU, HandV, HandSize, HandSize);
            }

            if (IsPageArrowLit && Interface.PageArrowSheet != null)
            {
                int ArrowX = WindowX + TextX + TextWidth / 2 - PageArrowSize / 2;
                int ArrowY = WindowY + PaddingHeight + ListLine.Count * LineHeight;
                Interface.DrawSprite(g, Interface.PageArrowSheet, ArrowX, ArrowY, 0, 0, PageArrowSize, PageArrowSize);
            }
        }
    }
}
