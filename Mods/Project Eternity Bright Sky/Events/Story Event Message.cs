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

        /// <summary>
        /// The letters a talk writes in a tick; the windows of the game itself show their whole text at once (SetDrawSpeed, Preset).
        /// </summary>
        public const float TalkDrawSpeed = 1.2f;
        public const float WholeTextSpeed = 0f;

        /// <summary>
        /// The presets that show a balloon, and those that show no window.
        /// </summary>
        private const int TalkPreset = 0;
        private const int WindowPreset = 4;
        private const int SmallTalkPreset = 5;

        /// <summary>
        /// The balloon's own mark that asks for the button, four pictures of it in the sheet, and its hand beside a choice.
        /// </summary>
        private static readonly Rectangle BalloonButtonSource = new Rectangle(128, 90, 20, 20);
        private const int BalloonButtonPictures = 4;
        private const int BalloonButtonTicks = 8;
        private const int BalloonHandLeft = 47;
        private const int BalloonHandRise = 2;

        /// <summary>
        /// The other choices while one is pointed at: half as bright, or faint on a balloon.
        /// </summary>
        private const int FaintAlpha = 0x40;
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
        public readonly DarkCloud2TalkBalloon Balloon;

        /// <summary>
        /// The size of the widest and of the longest of the text's pages, which a balloon is made for.
        /// </summary>
        private int PagesWidth;
        private int PagesHeight;
        private bool IsButtonBesideText;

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
        /// The Options' fast messages.
        /// </summary>
        public bool IsFast;
        private const float FastRate = 2f;

        /// <summary>
        /// The speed each new text starts with (draw_speed_def).
        /// </summary>
        public float UsualDrawSpeed;

        /// <summary>
        /// The part of a letter a half-width one takes, and the height of a line: a talk's, or the smaller one of the game's own windows.
        /// </summary>
        public float HalfWidthRate;
        private int LineHeight;
        private const int SystemLineHeight = 20;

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
        /// _SET_MES_ITEM's names, _SET_MES_VALUE's numbers and _SET_MES_STR's words by slot from 0, and how a program's own text calls each of them, before
        /// the slot's number from 1.
        /// </summary>
        private const int SlotCount = 16;
        private const string NumberMark = "[Number";
        private const string WideNumberMark = "[数値";
        private const string WideNameMark = "[アイテム";
        private const string WideWordMark = "[文字列";
        private const string MarkEnd = "]";
        private const char WideZero = '０';
        private readonly string[] ArrayName;
        private readonly int[] ArrayNumber;
        private readonly string[] ArrayWord;

        /// <summary>
        /// _SET_MES_ETC: the colour of the text on the PS2 scale, W its opacity, and whether letters without a window have an edge.
        /// </summary>
        public Vector4 TextColor;
        public bool HasOutline;

        private bool HasNotice;
        private bool IsTextDark;
        private bool IsOpen;
        private float Fade;
        private float FadeSpeed;
        private float Reveal;
        private int LetterCount;
        private int ShownTicks;
        private int CursorTicks;

        public StoryEventMessage(BrightSky2Interface Interface, MessageWindow Window, Texture2D Sheet, float UsualDrawSpeed)
        {
            this.UsualDrawSpeed = UsualDrawSpeed;
            IsFast = false;
            HalfWidthRate = MessageFont.UsualHalfWidthRate;
            LineHeight = MessageFont.LineHeight;
            if (UsualDrawSpeed == WholeTextSpeed)
            {
                LineHeight = SystemLineHeight;
            }

            this.Interface = Interface;
            this.Window = Window;
            this.Sheet = Sheet;
            ListLine = new List<string>();
            ListNextPage = new List<string>();
            FadeSpeed = OpenSpeed;
            WindowMode = ModeBubble;
            Balloon = new DarkCloud2TalkBalloon(Interface.PixelTexture.GraphicsDevice);
            IsTextDark = false;
            ArrayName = new string[SlotCount];
            ArrayNumber = new int[SlotCount];
            ArrayWord = new string[SlotCount];
            for (int S = 0; S < SlotCount; ++S)
            {
                ArrayName[S] = string.Empty;
                ArrayWord[S] = string.Empty;
            }

            Clear();
        }

        /// <summary>
        /// _MES_CLOSE: gone at once.
        /// </summary>
        public void Close()
        {
            IsOpen = false;
            Fade = 0f;
            DrawSpeed = UsualDrawSpeed;
            Balloon.Clear();
        }

        public void Clear()
        {
            Close();
            ListLine.Clear();
            ListNextPage.Clear();
            Place = 0;
            OwnWindow = new Rectangle(NoPlace, NoPlace, NoPlace, NoPlace);
            OwnText = new Point(NoPlace, NoPlace);
            TextColor = new Vector4(TextRed, TextGreen, TextBlue, WindowAlpha);
            HasOutline = true;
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
        /// _SET_MES_PRESET: a talk's balloon, words without a window, or a window that opens twice as fast and does not ask for the button. Every
        /// preset but the talk's shows whole texts.
        /// </summary>
        public void SetPreset(int Preset)
        {
            UsualDrawSpeed = WholeTextSpeed;
            if (Preset == TalkPreset)
            {
                UsualDrawSpeed = TalkDrawSpeed;
            }

            Clear();
            if (Preset == TalkPreset || Preset == SmallTalkPreset)
            {
                SetWindowMode(ModeBubble);
            }
            else if (Preset == WindowPreset)
            {
                SetWindowMode(WindowPreset);
            }
            else
            {
                SetWindowMode(ModeBare);
            }

            FadeSpeed = PresetOpenSpeed;
            if (Preset == TalkPreset)
            {
                FadeSpeed = OpenSpeed;
            }
        }

        public void SetWindowMode(int NewWindowMode)
        {
            WindowMode = NewWindowMode;
            if (WindowMode == ModeBubble)
            {
                LineHeight = MessageFont.LineHeight;
            }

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
            if (Slot > 0 && Slot <= SlotCount)
            {
                ArrayNumber[Slot - 1] = Number;
            }
        }

        /// <summary>
        /// _SET_MES_ITEM: a name the next text says, by its slot from 1.
        /// </summary>
        public void SetName(int Slot, string Name)
        {
            if (Slot > 0 && Slot <= SlotCount)
            {
                ArrayName[Slot - 1] = Name;
            }
        }

        /// <summary>
        /// _SET_MES_STR: words the next text says, by their slot from 1.
        /// </summary>
        public void SetWord(int Slot, string Word)
        {
            if (Slot > 0 && Slot <= SlotCount)
            {
                ArrayWord[Slot - 1] = Word;
            }
        }

        public static string GetWideNumber(int Number)
        {
            string Digits = string.Empty;
            foreach (char ActiveDigit in Number.ToString())
            {
                Digits += (char)(WideZero + ActiveDigit - '0');
            }

            return Digits;
        }

        private string FillSlots(string Text)
        {
            Text = Text.Replace(ActionCommandWindow.NamePlace.ToString(), ArrayName[0]).Replace(ActionCommandWindow.SecondNamePlace.ToString(), ArrayName[1])
                .Replace(ActionCommandWindow.ThirdNamePlace.ToString(), ArrayName[2]).Replace(ActionCommandWindow.NumberPlace.ToString(), ArrayNumber[0].ToString())
                .Replace(ActionCommandWindow.SecondNumberPlace.ToString(), ArrayNumber[1].ToString())
                .Replace(ActionCommandWindow.ThirdNumberPlace.ToString(), ArrayNumber[2].ToString());
            for (int S = 0; S < SlotCount; ++S)
            {
                string WideEnd = GetWideNumber(S + 1) + MarkEnd;
                Text = Text.Replace(NumberMark + (S + 1) + MarkEnd, ArrayNumber[S].ToString()).Replace(WideNumberMark + WideEnd, ArrayNumber[S].ToString())
                    .Replace(WideNameMark + WideEnd, ArrayName[S]).Replace(WideWordMark + WideEnd, ArrayWord[S]);
            }

            return Text;
        }

        /// <summary>
        /// _MES_MAKE: a new text, written from its first letter.
        /// </summary>
        public void SetText(string Text)
        {
            Text = ButtonKeys.ReplaceTags(FillSlots(Text));
            HasNotice = Text.StartsWith(NoticeMark);
            if (HasNotice)
            {
                Text = Text.Substring(NoticeMark.Length);
            }

            ListNextPage.Clear();
            ListNextPage.AddRange(Text.Split(new string[] { PageMark }, StringSplitOptions.None));
            MeasurePages();
            ShowPage();
            DrawSpeed = UsualDrawSpeed;
            if (WindowMode == ModeBubble)
            {
                Fade = 0f;
            }

            IsOpen = true;
        }

        private void MeasurePages()
        {
            PagesWidth = 0;
            PagesHeight = 0;
            int WidestLastLine = 0;
            foreach (string ActivePage in ListNextPage)
            {
                string[] ArrayLine = ActivePage.Split('\n');
                PagesHeight = Math.Max(PagesHeight, ArrayLine.Length * LineHeight);
                foreach (string ActiveLine in ArrayLine)
                {
                    PagesWidth = Math.Max(PagesWidth, Interface.Font.GetTextWidth(ActiveLine, HalfWidthRate));
                }

                WidestLastLine = Math.Max(WidestLastLine, Interface.Font.GetTextWidth(ArrayLine[ArrayLine.Length - 1], HalfWidthRate));
            }

            if (HasNotice)
            {
                PagesWidth += NoticeSource.Width;
            }

            IsButtonBesideText = PagesWidth <= WidestLastLine;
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

        /// <summary>
        /// The whole text at once, with its window.
        /// </summary>
        public void ShowWhole()
        {
            Fade = 1f;
            Reveal = LetterCount;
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
            if (!IsOpen || (WindowMode == ModeBubble && !Balloon.HasSpeaker))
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
                float ShownSpeed = DrawSpeed;
                if (IsFast)
                {
                    ShownSpeed *= FastRate;
                }

                Reveal = Math.Min(LetterCount, Reveal + ShownSpeed);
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
            if (WindowMode == ModeSubtitle || (WindowMode == ModeBare && Place <= 0 && OwnWindow.X == NoPlace))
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

            if (WindowMode == ModeBare)
            {
                Width = TextWidth;
                Height = TextHeight;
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
        public void Draw(CustomSpriteBatch g, bool IsVoicePlaying, Matrix View, Matrix Projection)
        {
            if (!IsOpen || Fade <= 0f)
            {
                return;
            }

            if (WindowMode == ModeBubble)
            {
                DrawBalloon(g, IsVoicePlaying, View, Projection);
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
                int LineWidth = Interface.Font.GetTextWidth(ListLine[L], HalfWidthRate);
                if (L == 0)
                {
                    LineWidth += NoticeWidth;
                }

                TextWidth = Math.Max(TextWidth, LineWidth);
            }

            Rectangle WindowPlace = GetWindow(TextWidth, ListLine.Count * LineHeight);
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

        private void DrawBalloon(CustomSpriteBatch g, bool IsVoicePlaying, Matrix View, Matrix Projection)
        {
            if (!Balloon.HasSpeaker)
            {
                return;
            }

            Balloon.SetArea(View, Projection, Place, PagesWidth, PagesHeight, IsButtonBesideText);
            Balloon.Draw(Fade);
            if (Fade < 1f)
            {
                return;
            }

            int NoticeWidth = 0;
            if (HasNotice)
            {
                NoticeWidth = NoticeSource.Width;
            }

            Point TextPlace = Balloon.GetTextPlace();
            Interface.Begin(g, false);
            DrawText(g, TextPlace.X, TextPlace.Y, NoticeWidth, IsVoicePlaying);
            if (Cursor >= 0)
            {
                Window.DrawBalloonCursor(g, TextPlace.X - BalloonHandLeft, TextPlace.Y + (QuestionLine + Cursor) * LineHeight - BalloonHandRise, CursorTicks, WindowAlpha);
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
                LastY = TextY + L * LineHeight;
                if (L == 0)
                {
                    LastX += NoticeWidth;
                }

                bool IsOtherChoice = Cursor >= 0 && WindowMode != ModeYesNo && L >= QuestionLine && L != QuestionLine + Cursor;
                if (WindowMode == ModeBubble && IsOtherChoice)
                {
                    Interface.Font.DrawGlyphs(g, Shown, LastX, LastY, 0, 0, 0, FaintAlpha, false, HalfWidthRate);
                }
                else if (IsTextDark || WindowMode == ModeBubble)
                {
                    Interface.Font.DrawGlyphs(g, Shown, LastX, LastY, DarkText, DarkText, DarkText, WindowAlpha, false, HalfWidthRate);
                }
                else if (IsOtherChoice)
                {
                    Interface.Font.DrawGlyphs(g, Shown, LastX, LastY, (int)TextColor.X / 2, (int)TextColor.Y / 2, (int)TextColor.Z / 2, (int)TextColor.W,
                        HasOutline && WindowMode == ModeBare, HalfWidthRate);
                }
                else if (HasOutline && (WindowMode == ModeSubtitle || WindowMode == ModeBare))
                {
                    Interface.Font.DrawGlyphs(g, Shown, LastX, LastY, (int)TextColor.X, (int)TextColor.Y, (int)TextColor.Z, (int)TextColor.W, true, HalfWidthRate);
                }
                else
                {
                    Interface.Font.DrawGlyphs(g, Shown, LastX, LastY, (int)TextColor.X, (int)TextColor.Y, (int)TextColor.Z, (int)TextColor.W, false, HalfWidthRate);
                }

                LastX += Interface.Font.GetTextWidth(Shown, HalfWidthRate);
            }

            if (HasButton && WindowMode == ModeBubble && ShownTicks > 0 && Cursor < 0 && Sheet != null)
            {
                Rectangle ButtonPicture = BalloonButtonSource;
                ButtonPicture.X += (ShownTicks / BalloonButtonTicks) % BalloonButtonPictures * BalloonButtonSource.Width;
                g.Draw(Sheet, new Rectangle(LastX, LastY, BalloonButtonSource.Width, BalloonButtonSource.Height), ButtonPicture, Color.White);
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

            Window.DrawSelectCursor(g, TextX - TextMargin - HandLeft, TextY + (QuestionLine + Cursor) * LineHeight - HandRise, CursorTicks, WindowAlpha);
        }
    }
}
