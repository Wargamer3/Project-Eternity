using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A text window of a story event (ClsMes, the _MES_ functions): it opens, writes its text letter by letter and waits for the script to turn its
    /// page or close it. The subtitles of the scenes have no window.
    /// </summary>
    public class StoryEventMessage
    {
        /// <summary>
        /// _SET_MES_WINDOW_MODE.
        /// </summary>
        public const int ModeBubble = 1;
        public const int ModeYesNo = 5;
        public const int ModeSubtitle = 7;
        public const int ModeNotice = 8;

        /// <summary>
        /// Words without a window: light ones with a dark edge, or plain dark ones over a bright picture.
        /// </summary>
        public const int ModeBare = 0;
        public const int ModeBareDark = 12;

        /// <summary>
        /// _GET_MES_STATUS.
        /// </summary>
        public const int StatusClosed = 0;
        public const int StatusOpening = 1;
        public const int StatusShown = 3;
        public const int StatusRevealing = 4;
        public const int StatusPageWait = 5;

        public const int NoCursor = -1;

        /// <summary>
        /// The mark of the game's advice, as the scripts write it, and where it is in the gaiji picture (GaijiDataTbl's 0xFD1A).
        /// </summary>
        public const string NoticeMark = "[(!)]";
        private const string PageMark = "<page>";
        private static readonly Rectangle NoticeSource = new Rectangle(88, 22, 22, 22);
        private const int NoticeOffsetX = -2;
        private const int NoticeOffsetY = -3;

        /// <summary>
        /// The dot that asks for the button at the end of a subtitle (data_4206), which blinks every 16 ticks.
        /// </summary>
        private static readonly Rectangle ButtonSource = new Rectangle(88, 116, 16, 16);
        private const int ButtonBlinkTicks = 16;
        private const int ButtonDrop = 8;

        private const float DefaultDrawSpeed = 1.2f;
        private const float OpenSpeed = 0.1f;
        private const float PresetOpenSpeed = 0.2f;

        /// <summary>
        /// waku_data of MES_WIN_VERSATILE_1: from the frame to the text on every side.
        /// </summary>
        private const int TextMargin = 28;

        /// <summary>
        /// waku_data of MES_WIN_VERSATILE_4: from the frame to the text on the left, top and right, then under it.
        /// </summary>
        private const int NoticeMargin = 16;
        private const int NoticeMarginBottom = 14;
        private const int HandLeft = 34;
        private const int HandRise = 4;
        private const float SubtitleHeightRatio = 0.95f;
        private const int WindowAlpha = 128;

        private const int DarkText = 0x20;
        private const int TextRed = 0x6B;
        private const int TextGreen = 0x6A;
        private const int TextBlue = 0x68;

        /// <summary>
        /// GetPos_AbsPosSet: a third of the nine places of _SET_MES_POS each way.
        /// </summary>
        private const float NearAnchor = 0.17f;
        private const float CentreAnchor = 0.5f;
        private const float FarAnchor = 0.83f;
        private const int CentrePlace = 5;

        private readonly List<string> ListLine;

        /// <summary>
        /// The pages still to come.
        /// </summary>
        private readonly List<string> ListNextPage;
        private readonly BrightSky2Interface Interface;
        private readonly MessageWindow Window;
        private readonly Texture2D Sheet;

        public int WindowMode;

        /// <summary>
        /// The place of the window from 1, the top left, to 9, the bottom right; 0 lets the game find one.
        /// </summary>
        public int Place;

        /// <summary>
        /// _SET_MES_ETC: the window's own place and size and its text's place in it, each NoPlace for the game's choice.
        /// </summary>
        public Rectangle OwnWindow;
        public Point OwnText;
        public const int NoPlace = -1;

        /// <summary>
        /// The letters written a tick, 0 for the whole text at once.
        /// </summary>
        public float DrawSpeed;

        /// <summary>
        /// The choice the hand points at, or NoCursor, and the line of the first choice.
        /// </summary>
        public int Cursor;
        public int QuestionLine;

        /// <summary>
        /// _SET_MES_OKURI: the text asks for the button once it is all there.
        /// </summary>
        public bool HasButton;

        /// <summary>
        /// How the game's texts write the select button.
        /// </summary>
        private const string SelectButtonName = "[select]";

        /// <summary>
        /// _SET_MES_ITEM and _SET_MES_VALUE: the item the next text names, a second name it has, and how many of the item.
        /// </summary>
        public string ItemName;
        public string SecondName;
        public int ItemCount;

        /// <summary>
        /// _SET_MES_VALUE's numbers by slot from 0, and how a program's own text calls each of them.
        /// </summary>
        private const int NumberCount = 4;
        private static readonly string[] ArrayNumberMark = { "[Number1]", "[Number2]", "[Number3]", "[Number4]" };
        private static readonly string[] ArrayWideNumberMark = { "[数値１]", "[数値２]", "[数値３]", "[数値４]" };
        private readonly int[] ArrayNumber;

        private bool HasNotice;
        private bool IsTextDark;
        private bool IsOpen;
        private float Fade;
        private float FadeSpeed;
        private float Reveal;
        private int LetterCount;
        private int ShownTicks;
        private int CursorTicks;

        public StoryEventMessage(BrightSky2Interface Interface, MessageWindow Window, Texture2D Sheet)
        {
            this.Interface = Interface;
            this.Window = Window;
            this.Sheet = Sheet;
            ListLine = new List<string>();
            ListNextPage = new List<string>();
            FadeSpeed = OpenSpeed;
            WindowMode = ModeBubble;
            IsTextDark = false;
            ItemName = string.Empty;
            SecondName = string.Empty;
            ItemCount = 0;
            ArrayNumber = new int[NumberCount];
            Clear();
        }

        /// <summary>
        /// _MES_CLOSE: gone at once.
        /// </summary>
        public void Close()
        {
            IsOpen = false;
            Fade = 0f;
            DrawSpeed = DefaultDrawSpeed;
        }

        public void Clear()
        {
            Close();
            ListLine.Clear();
            ListNextPage.Clear();
            Place = 0;
            OwnWindow = new Rectangle(NoPlace, NoPlace, NoPlace, NoPlace);
            OwnText = new Point(NoPlace, NoPlace);
            Cursor = NoCursor;
            QuestionLine = 0;
            HasButton = true;
            HasNotice = false;
            Reveal = 0f;
            LetterCount = 0;
            ShownTicks = 0;
            CursorTicks = 0;
        }

        /// <summary>
        /// _SET_MES_PRESET 4: a window that opens twice as fast and does not ask for the button.
        /// </summary>
        public void SetPreset(int WindowMode)
        {
            Clear();
            SetWindowMode(WindowMode);
            FadeSpeed = PresetOpenSpeed;
        }

        public void SetWindowMode(int NewWindowMode)
        {
            WindowMode = NewWindowMode;
            IsTextDark = NewWindowMode == ModeBareDark;
            if (IsTextDark)
            {
                WindowMode = ModeBare;
            }

            HasButton = NewWindowMode == ModeBubble || NewWindowMode == ModeSubtitle;
        }

        /// <summary>
        /// _SET_MES_VALUE: a number the next text says, by its slot from 1.
        /// </summary>
        public void SetNumber(int Slot, int Number)
        {
            ItemCount = Number;
            if (Slot > 0 && Slot <= NumberCount)
            {
                ArrayNumber[Slot - 1] = Number;
            }
        }

        /// <summary>
        /// _MES_MAKE: a new text, written from its first letter.
        /// </summary>
        public void SetText(string Text)
        {
            Text = ActionCommandWindow.Fill(Text, ItemName, SecondName, ItemCount, ItemCount);
            for (int N = 0; N < NumberCount; ++N)
            {
                Text = Text.Replace(ArrayNumberMark[N], ArrayNumber[N].ToString()).Replace(ArrayWideNumberMark[N], ArrayNumber[N].ToString());
            }

            HasNotice = Text.StartsWith(NoticeMark);
            if (HasNotice)
            {
                Text = Text.Substring(NoticeMark.Length);
            }

            ListNextPage.Clear();
            ListNextPage.AddRange(Text.Split(new string[] { PageMark }, StringSplitOptions.None));
            ShowPage();
            IsOpen = true;
        }

        /// <summary>
        /// Whether the text on the screen asks for the select button, which the program then waits for.
        /// </summary>
        public bool IsAskingSelect()
        {
            if (!IsOpen)
            {
                return false;
            }

            foreach (string ActiveLine in ListLine)
            {
                if (ActiveLine.Contains(SelectButtonName))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// _MES_MAKE with -1: the window opens on the text it was given.
        /// </summary>
        public void Reopen()
        {
            IsOpen = true;
            Reveal = 0f;
            ShownTicks = 0;
        }

        public void ShowNextPage()
        {
            if (ListNextPage.Count > 0)
            {
                HasNotice = false;
                ShowPage();
            }
        }

        public int GetLetterCount()
        {
            return LetterCount;
        }

        private void ShowPage()
        {
            ListLine.Clear();
            ListLine.AddRange(ListNextPage[0].Split('\n'));
            ListNextPage.RemoveAt(0);
            LetterCount = 0;
            foreach (string ActiveLine in ListLine)
            {
                LetterCount += ActiveLine.Length;
            }

            Reveal = 0f;
            ShownTicks = 0;
        }

        public void SetCursor(int NewCursor)
        {
            if (Cursor < 0)
            {
                CursorTicks = 0;
            }

            Cursor = NewCursor;
        }

        public int GetStatus()
        {
            if (Fade <= 0f)
            {
                return StatusClosed;
            }

            if (Fade < 1f)
            {
                return StatusOpening;
            }

            if (Reveal >= LetterCount)
            {
                if (ListNextPage.Count > 0)
                {
                    return StatusPageWait;
                }

                return StatusShown;
            }

            return StatusRevealing;
        }

        public void Step()
        {
            ++CursorTicks;
            if (!IsOpen)
            {
                return;
            }

            if (Fade < 1f)
            {
                Fade = Math.Min(1f, Fade + FadeSpeed);
                return;
            }

            if (Reveal < LetterCount)
            {
                Reveal = Math.Min(LetterCount, Reveal + DrawSpeed);
                if (DrawSpeed == 0f)
                {
                    Reveal = LetterCount;
                }

                return;
            }

            ++ShownTicks;
        }

        private static float GetAnchor(int Step)
        {
            switch (Step)
            {
                case 0:
                    return NearAnchor;

                case 1:
                    return CentreAnchor;

                default:
                    return FarAnchor;
            }
        }

        private Rectangle GetWindow(int TextWidth, int TextHeight)
        {
            if (WindowMode == ModeSubtitle || WindowMode == ModeBare)
            {
                return new Rectangle((BrightSky2Interface.ScreenWidth - TextWidth) / 2, (int)((BrightSky2Interface.ScreenHeight - TextHeight) * SubtitleHeightRatio),
                    TextWidth, TextHeight);
            }

            int Width = TextWidth + TextMargin * 2;
            int Height = TextHeight + TextMargin * 2;
            if (WindowMode == ModeNotice)
            {
                Width = TextWidth + NoticeMargin * 2;
                Height = TextHeight + NoticeMargin + NoticeMarginBottom;
            }

            if (WindowMode == ModeYesNo)
            {
                Width = Math.Max(MessageWindow.YesNoMinimumWidth, TextWidth + MessageWindow.YesNoTextLeft + MessageWindow.YesNoTextRight);
                Height = TextHeight + MessageWindow.YesNoTextTop + MessageWindow.YesNoTextBottom;
            }

            if (OwnWindow.Width != NoPlace)
            {
                Width = OwnWindow.Width;
            }

            if (OwnWindow.Height != NoPlace)
            {
                Height = OwnWindow.Height;
            }

            if (OwnWindow.X != NoPlace)
            {
                return new Rectangle(OwnWindow.X, OwnWindow.Y, Width, Height);
            }

            int ActivePlace = Place;
            if (ActivePlace <= 0)
            {
                ActivePlace = CentrePlace;
            }

            Point Corner = MessageWindow.GetBubblePlace(Width, Height, GetAnchor((ActivePlace - 1) % 3), GetAnchor((ActivePlace - 1) / 3));
            return new Rectangle(Corner.X, Corner.Y, Width, Height);
        }

        /// <summary>
        /// Draws the window over the scene, in a batch of its own. A subtitle asks for the button once its line is spoken.
        /// </summary>
        public void Draw(CustomSpriteBatch g, bool IsVoicePlaying)
        {
            if (!IsOpen || Fade <= 0f)
            {
                return;
            }

            int NoticeWidth = 0;
            if (HasNotice)
            {
                NoticeWidth = NoticeSource.Width;
            }

            int TextWidth = 0;
            for (int L = 0; L < ListLine.Count; ++L)
            {
                int LineWidth = Interface.Font.GetTextWidth(ListLine[L]);
                if (L == 0)
                {
                    LineWidth += NoticeWidth;
                }

                TextWidth = Math.Max(TextWidth, LineWidth);
            }

            Rectangle WindowPlace = GetWindow(TextWidth, ListLine.Count * MessageFont.LineHeight);
            Interface.Begin(g, false);
            int TextX = WindowPlace.X;
            int TextY = WindowPlace.Y;
            if (WindowMode == ModeYesNo)
            {
                Window.DrawYesNo(g, WindowPlace, Fade, WindowAlpha);
                TextX += MessageWindow.YesNoTextLeft;
                TextY += MessageWindow.YesNoTextTop;
            }
            else if (WindowMode == ModeNotice)
            {
                Window.DrawVersatile4(g, WindowPlace, Fade, WindowAlpha);
                TextX += NoticeMargin;
                TextY += NoticeMargin;
            }
            else if (WindowMode != ModeSubtitle && WindowMode != ModeBare)
            {
                Window.DrawVersatile1(g, WindowPlace, Fade, WindowAlpha);
                TextX += TextMargin;
                TextY += TextMargin;
            }

            if (OwnText.X != NoPlace)
            {
                TextX = WindowPlace.X + OwnText.X;
                TextY = WindowPlace.Y + OwnText.Y;
            }

            if (Fade >= 1f)
            {
                DrawText(g, TextX, TextY, NoticeWidth, IsVoicePlaying);
                DrawCursor(g, WindowPlace, TextX, TextY);
            }

            g.End();
        }

        private void DrawText(CustomSpriteBatch g, int TextX, int TextY, int NoticeWidth, bool IsVoicePlaying)
        {
            if (HasNotice && Sheet != null)
            {
                g.Draw(Sheet, new Rectangle(TextX + NoticeOffsetX, TextY + NoticeOffsetY, NoticeSource.Width, NoticeSource.Height), NoticeSource, Color.White);
            }

            int LettersLeft = (int)Reveal;
            int LastX = TextX;
            int LastY = TextY;
            for (int L = 0; L < ListLine.Count && LettersLeft > 0; ++L)
            {
                string Shown = ListLine[L];
                if (Shown.Length > LettersLeft)
                {
                    Shown = Shown.Substring(0, LettersLeft);
                }

                LettersLeft -= Shown.Length;
                LastX = TextX;
                LastY = TextY + L * MessageFont.LineHeight;
                if (L == 0)
                {
                    LastX += NoticeWidth;
                }

                if (IsTextDark)
                {
                    Interface.Font.DrawPlainText(g, Shown, LastX, LastY, DarkText, DarkText, DarkText, WindowAlpha);
                }
                else if (WindowMode == ModeSubtitle || WindowMode == ModeBare)
                {
                    Interface.Font.DrawText(g, Shown, LastX, LastY, TextRed, TextGreen, TextBlue, WindowAlpha);
                }
                else
                {
                    Interface.Font.DrawPlainText(g, Shown, LastX, LastY, TextRed, TextGreen, TextBlue, WindowAlpha);
                }

                LastX += Interface.Font.GetTextWidth(Shown);
            }

            if (HasButton && !IsVoicePlaying && WindowMode == ModeSubtitle && ShownTicks > 0 && (ShownTicks / ButtonBlinkTicks) % 2 == 0 && Sheet != null)
            {
                g.Draw(Sheet, new Rectangle(LastX, LastY + ButtonDrop, ButtonSource.Width, ButtonSource.Height), ButtonSource, Color.White);
            }
        }

        private void DrawCursor(CustomSpriteBatch g, Rectangle WindowPlace, int TextX, int TextY)
        {
            if (Cursor < 0)
            {
                return;
            }

            if (WindowMode == ModeYesNo)
            {
                Point Choice = MessageWindow.GetChoicePlace(WindowPlace, Cursor);
                Window.DrawSelectCursor(g, Choice.X - HandLeft, Choice.Y, CursorTicks, WindowAlpha);
                return;
            }

            Window.DrawSelectCursor(g, TextX - TextMargin - HandLeft, TextY + (QuestionLine + Cursor) * MessageFont.LineHeight - HandRise, CursorTicks, WindowAlpha);
        }
    }
}
