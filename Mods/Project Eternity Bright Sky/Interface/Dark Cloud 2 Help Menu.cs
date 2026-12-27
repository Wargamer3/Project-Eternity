using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The main menu's Help (CManualMenu): the list of its subjects, which open as the story goes on, and the movie or the pictures of each one.
    /// </summary>
    public class DarkCloud2HelpMenu
    {
        private enum Steps { Closed, Arriving, List, Opening, Page, PageLeaving, Leaving }

        /// <summary>
        /// manual_boot_event_no: the story's flag that opens each subject.
        /// </summary>
        private static readonly int[] ArrayEntryFlag =
        {
            100, 100, 100, 100, 100, 100, 100, 100, 100, 100, 100, 100, 100, 100, 100, 100, 100, 100, 100, 100, 100, 100, 104, 108, 277, 277, 105, 105, 207, 207,
            207, 207, 220, 48, 344, 314, 314, 250, 250, 250, 250, 250, 250, 424, 424, 424
        };

        private const int SphedaEntry = 35;
        private const int SphedaRulesEntry = 36;
        private const int MonsterFormEntry = 24;
        private const int MonsterBadgeEntry = 25;
        private const int IconPageCount = 6;
        private const int PowerUpPageCount = 3;

        private const int MessageUnknown = 80;
        private const int MessageHelp = 1850;
        private const int MessageFirstEntry = 4500;
        private const int MessagePicture = 4550;
        private const string ButtonWord = " button";
        private const string ConfirmKeyName = "X";
        private const string CancelKeyName = "Z";
        private const int SoundCursor = 0;
        private const int SoundDecide = 1;
        private const int SoundCancel = 5;
        private const int HelpMusic = 192;
        private const int MonsterHelpMusic = 151;

        private const int OpenFrames = 60;
        private const int PageWaitFrames = 3;
        private const int PageFrames = 20;
        private const int PageCloseFrames = 30;
        private const int ListFrames = 50;

        /// <summary>
        /// MENU_MAIN_FRAME_LEAVE_UP: the main menu swings up out of the screen with the board under it, and back down at the end.
        /// </summary>
        private const float FrameRestY = 208f;
        private const float FrameAwayY = -228f;
        private const float FrameSwingStart = MathHelper.Pi / 12f;
        private const float FrameSwingStep = 0.08726647f;
        private const float FrameSwingRate = 24f;
        private const int FrameHeight = BrightSky2Interface.MenuHeight;

        private const string BoardFormName = "op_bg";
        private const string ListPlaceName = "base_msg";
        private const string HelpPlaceName = "info_msg";
        private const string ClipPlaceName = "msg_clip";
        private const string BarPlaceName = "scrlbase";
        private const string BarReachName = "manualbarwh";
        private const int ClipWidth = 378;
        private const int ClipHeight = 239;
        private static readonly string[] ArrayBarPicture = { "scrlbar_mn0", "scrlbar_mn1", "scrlbar_mn2" };
        private static readonly string[] ArrayBarPart = { "bar0", "bar1", "bar2" };
        private const int BarLeft = 464;
        private const int BarEndHeight = 10;

        private const int ShownRowCount = 10;
        private const int RowHeight = 24;
        private const float ListRate = 3.5f;
        private const float HandRate = 3.6f;
        private const float BarRate = 4f;
        private const float SlideSnap = 3f;
        private const int HandShift = 50;
        private const string NumberRoom = "00";
        private const string NameGap = "00 ";
        private const int FullAlpha = 128;

        private const int HelpTextLeft = 26;
        private const int HelpTextTop = 22;
        private const int HelpWidthOver = 48;
        private const int HelpHeightOver = 42;
        private const int HelpShade = 0x6B;
        private const int PageLineLeft = 35;
        private const int PageLineRise = 40;
        private const int PageLineWidth = 356;
        private const int PageLineHeight = 30;
        private const int PageTextLeft = 40;
        private const int PageTextRise = 36;
        private static readonly Rectangle PageSource = new Rectangle(0, 0, BrightSky2Interface.ScreenWidth, BrightSky2Interface.MenuHeight);

        private readonly GraphicsDevice Device;
        private readonly DarkCloud2MoviePlayer Movies;
        private readonly BrightSky2Interface Interface;
        private readonly MessageWindow Window;
        private readonly MenuMessageBank Messages;
        private readonly ActionMusic Music;
        private readonly StoryEventPlayer StoryEvents;
        private readonly MenuLayout Layout;
        private readonly MenuFormPainter Painter;
        private readonly Texture2D[] ArrayIconPage;
        private readonly Texture2D[] ArrayPowerUpPage;
        public readonly List<int> ListSound;

        private Steps Step;

        /// <summary>
        /// OmakeFlag: opened from the title's Spheda, only what tells about it can be read.
        /// </summary>
        private bool IsSphedaOnly;
        private int Selected;
        private int FirstShown;
        private float ListShift;
        private float BarShift;
        private float HandPlace;
        private int HandTime;
        private float FrameY;
        private float FrameSwing;
        private int BoardTop;
        private int FadeTime;
        private int FadeLength;
        private bool IsFadeOut;
        private int PageTime;
        private int Page;

        /// <summary>
        /// The pictures of the open subject, or null for a movie.
        /// </summary>
        private Texture2D[] ArrayOpenPage;

        public DarkCloud2HelpMenu(GraphicsDevice Device, DarkCloud2MoviePlayer Movies, BrightSky2Interface Interface, MessageWindow Window, MenuMessageBank Messages,
            ActionMusic Music, StoryEventPlayer StoryEvents, List<string> ListLoadError)
        {
            this.Device = Device;
            this.Movies = Movies;
            this.Interface = Interface;
            this.Window = Window;
            this.Messages = Messages;
            this.Music = Music;
            this.StoryEvents = StoryEvents;
            Layout = new MenuLayout();
            string ScriptPath = BrightSky2Content.DataPath + BrightSky2Content.MenuDataFolder + DarkCloud2HelpContent.MenuScriptName;
            if (File.Exists(ScriptPath))
            {
                Layout.AddScript(System.Text.CodePagesEncodingProvider.Instance.GetEncoding(932).GetString(File.ReadAllBytes(ScriptPath)));
            }
            else
            {
                ListLoadError.Add("Missing " + ScriptPath);
            }

            Painter = new MenuFormPainter(Interface, Layout);
            Painter.ListHiddenPart.AddRange(ArrayBarPart);
            string[] ArraySheetName = { DarkCloud2HelpContent.BackPictureName, DarkCloud2HelpContent.WindowPictureName };
            foreach (string SheetName in ArraySheetName)
            {
                Painter.AddSheet(SheetName, LoadPicture(SheetName, ListLoadError));
            }

            ArrayIconPage = LoadPages(DarkCloud2HelpContent.IconsEntry, IconPageCount, ListLoadError);
            ArrayPowerUpPage = LoadPages(DarkCloud2HelpContent.PowerUpItemsEntry, PowerUpPageCount, ListLoadError);
            ListSound = new List<int>();
            Step = Steps.Closed;
            IsSphedaOnly = false;
            Selected = 0;
            FirstShown = 0;
            ListShift = 0f;
            BarShift = 0f;
            HandPlace = 0f;
            HandTime = 0;
            FrameY = FrameRestY;
            FrameSwing = 0f;
            BoardTop = FrameHeight;
            FadeTime = 0;
            FadeLength = 0;
            IsFadeOut = false;
            PageTime = 0;
            Page = 0;
            ArrayOpenPage = null;
        }

        public bool IsOpen
        {
            get
            {
                return Step != Steps.Closed;
            }
        }

        /// <summary>
        /// The player is taken elsewhere: the menu is gone at once.
        /// </summary>
        public void CloseAtOnce()
        {
            Step = Steps.Closed;
        }

        /// <summary>
        /// Whether the board's script was imported.
        /// </summary>
        public bool IsReady
        {
            get
            {
                return Layout.DicFormByName.ContainsKey(BoardFormName);
            }
        }

        private Texture2D LoadPicture(string PictureName, List<string> ListLoadError)
        {
            return BrightSky2Interface.LoadSheet(Device, BrightSky2Content.GetTexturePath(BrightSky2Content.MenuTextureFolder, PictureName), ListLoadError);
        }

        private Texture2D[] LoadPages(int Entry, int PageCount, List<string> ListLoadError)
        {
            Texture2D[] ArrayPage = new Texture2D[PageCount];
            for (int P = 0; P < PageCount; ++P)
            {
                ArrayPage[P] = LoadPicture(DarkCloud2HelpContent.GetPagePictureName(Entry, P), ListLoadError);
            }

            return ArrayPage;
        }

        /// <summary>
        /// How far over its place the main frame is, seen while the board comes and leaves.
        /// </summary>
        public float FrameDrop
        {
            get
            {
                return FrameY - FrameRestY;
            }
        }

        public bool IsPageShown
        {
            get
            {
                return Step == Steps.Page || Step == Steps.PageLeaving;
            }
        }

        public void Open(bool IsSphedaOnly)
        {
            this.IsSphedaOnly = IsSphedaOnly;
            Step = Steps.Arriving;
            Selected = 0;
            FirstShown = 0;
            ListShift = 0f;
            BarShift = 0f;
            HandTime = 0;
            HandPlace = 0f;
            FrameY = FrameRestY;
            BoardTop = FrameHeight;
            FrameSwing = FrameSwingStart;
            StartFade(false, 0);
        }

        private static string GetMovieName(int Entry)
        {
            return DarkCloud2HelpContent.MovieNameStart + DarkCloud2HelpContent.GetMovieNumber(Entry);
        }

        /// <summary>
        /// Whether the story told about the subject yet.
        /// </summary>
        private bool IsKnown(int Entry)
        {
            if (IsSphedaOnly)
            {
                return Entry == SphedaEntry || Entry == SphedaRulesEntry;
            }

            return StoryEvents.GetFlag(ArrayEntryFlag[Entry]) != 0;
        }

        private bool HasPage(int Entry)
        {
            return DarkCloud2HelpContent.IsPicture(Entry) || Movies.HasMovie(GetMovieName(Entry));
        }

        private void StartFade(bool IsFadeOut, int FadeLength)
        {
            this.IsFadeOut = IsFadeOut;
            this.FadeLength = FadeLength;
            FadeTime = 0;
        }

        private bool IsFadeDone()
        {
            return FadeTime >= FadeLength;
        }

        public void Update(VillageMenuPad Pad, bool IsStartPressed)
        {
            ListSound.Clear();
            ++HandTime;
            FadeTime = Math.Min(FadeLength, FadeTime + 1);
            StepList();
            switch (Step)
            {
                case Steps.Arriving:
                    StepFrame(-1f);
                    if (FrameY <= FrameAwayY)
                    {
                        Step = Steps.List;
                    }
                    break;

                case Steps.List:
                    UpdateList(Pad);
                    break;

                case Steps.Opening:
                    if (IsFadeDone())
                    {
                        OpenPage();
                    }
                    break;

                case Steps.Page:
                    ++PageTime;
                    if (PageTime == PageWaitFrames)
                    {
                        StartFade(false, PageFrames);
                    }
                    else if (PageTime > PageWaitFrames)
                    {
                        UpdatePage(Pad, IsStartPressed);
                    }
                    break;

                case Steps.PageLeaving:
                    if (IsFadeDone())
                    {
                        ClosePage();
                    }
                    break;

                case Steps.Leaving:
                    StepFrame(1f);
                    if (FrameY >= FrameRestY)
                    {
                        Step = Steps.Closed;
                    }
                    break;
            }
        }

        /// <summary>
        /// MenuMainFrameStep: the board stays where it was on the last tick before the swing's end.
        /// </summary>
        private void StepFrame(float Way)
        {
            FrameSwing += FrameSwingStep;
            FrameY += Way * Math.Abs(FrameSwingRate * (float)Math.Sin(FrameSwing));
            if (FrameY > FrameAwayY && FrameY < FrameRestY)
            {
                BoardTop = FrameHeight + (int)(FrameY - FrameRestY);
            }
        }

        private void StepList()
        {
            ListShift = Slide(ListShift, FirstShown * RowHeight, ListRate);
            BarShift = Slide(BarShift, FirstShown * GetBarStep(), BarRate);
            HandPlace = Slide(HandPlace, (Selected - FirstShown) * RowHeight, HandRate);
        }

        private static float Slide(float Place, float Goal, float Rate)
        {
            if (Math.Abs(Goal - Place) <= SlideSnap)
            {
                return Goal;
            }

            return Place + (Goal - Place) / Rate;
        }

        private void UpdateList(VillageMenuPad Pad)
        {
            int LastSelected = Selected;
            Selected = MathHelper.Clamp(Selected + Pad.GetLineStep(ShownRowCount), 0, ArrayEntryFlag.Length - 1);
            FirstShown = MathHelper.Clamp(FirstShown, Selected - ShownRowCount + 1, Selected);
            if (Selected != LastSelected)
            {
                ListSound.Add(SoundCursor);
            }

            if (Pad.IsConfirmPressed)
            {
                if (!IsKnown(Selected) || !HasPage(Selected))
                {
                    ListSound.Add(SoundCancel);
                    return;
                }

                ListSound.Add(SoundDecide);
                Step = Steps.Opening;
                StartFade(true, OpenFrames);
            }
            else if (Pad.IsCancelPressed)
            {
                ListSound.Add(SoundCancel);
                Step = Steps.Leaving;
                FrameY = FrameAwayY;
                FrameSwing = FrameSwingStart;
            }
        }

        private void OpenPage()
        {
            Step = Steps.Page;
            PageTime = 0;
            Page = 0;
            Music.HoldAmbience(true);
            if (Selected == MonsterFormEntry || Selected == MonsterBadgeEntry)
            {
                Music.StartMenuMusic(MonsterHelpMusic);
            }
            else
            {
                Music.StartMenuMusic(HelpMusic);
            }

            ArrayOpenPage = null;
            if (Selected == DarkCloud2HelpContent.IconsEntry)
            {
                ArrayOpenPage = ArrayIconPage;
            }
            else if (Selected == DarkCloud2HelpContent.PowerUpItemsEntry)
            {
                ArrayOpenPage = ArrayPowerUpPage;
            }
            else
            {
                Movies.Play(GetMovieName(Selected));
            }
        }

        private void UpdatePage(VillageMenuPad Pad, bool IsStartPressed)
        {
            if (ArrayOpenPage == null)
            {
                if (Movies.CheckEnd() || IsStartPressed || Pad.IsCancelPressed)
                {
                    LeavePage();
                }

                return;
            }

            int LastPage = Page;
            if (Pad.IsLeftPressed)
            {
                --Page;
            }

            if (Pad.IsRightPressed || Pad.IsConfirmPressed)
            {
                ++Page;
            }

            Page = (Page + ArrayOpenPage.Length) % ArrayOpenPage.Length;
            if (Page != LastPage)
            {
                ListSound.Add(SoundCursor);
            }

            if (Pad.IsCancelPressed)
            {
                ListSound.Add(SoundCancel);
                LeavePage();
            }
        }

        private void LeavePage()
        {
            Step = Steps.PageLeaving;
            StartFade(true, PageCloseFrames);
        }

        private void ClosePage()
        {
            Movies.Stop();
            Music.EndMenuMusic();
            Music.HoldAmbience(false);
            Step = Steps.List;
            StartFade(false, ListFrames);
        }

        private Point GetBoardPlace(string PartName)
        {
            foreach (MenuFormPart ActivePart in Layout.DicFormByName[BoardFormName].ListPart)
            {
                if (ActivePart.Name == PartName)
                {
                    return new Point(ActivePart.X, ActivePart.Y + BoardTop);
                }
            }

            return Point.Zero;
        }

        /// <summary>
        /// LocalFunc_AdjustScrlBar: the bar is as long as the shown part of the list.
        /// </summary>
        private float GetBarHeight()
        {
            return Layout.DicEtcByName[BarReachName].Y / (float)ArrayEntryFlag.Length * ShownRowCount;
        }

        private float GetBarStep()
        {
            return (Layout.DicEtcByName[BarReachName].Y - GetBarHeight()) / (ArrayEntryFlag.Length - ShownRowCount);
        }

        public void Draw(CustomSpriteBatch g)
        {
            if (Step == Steps.Page || Step == Steps.PageLeaving)
            {
                DrawPage(g);
            }
            else
            {
                DrawList(g);
            }

            float Cover = 0f;
            if (IsFadeOut)
            {
                Cover = FadeTime / (float)FadeLength;
            }
            else if (FadeLength > 0)
            {
                Cover = 1f - FadeTime / (float)FadeLength;
            }

            if (Cover > 0f)
            {
                Interface.BeginMenu(g, false, Rectangle.Empty);
                Interface.FillBox(g, 0, 0, BrightSky2Interface.ScreenWidth, BrightSky2Interface.MenuHeight, Color.Black * Cover);
                g.End();
            }
        }

        private void DrawList(CustomSpriteBatch g)
        {
            Interface.BeginMenu(g, false, Rectangle.Empty);
            Painter.DrawForm(g, Layout.DicFormByName[BoardFormName], new Vector2(0f, BoardTop));
            DrawBar(g);
            g.End();

            Point ListPlace = GetBoardPlace(ListPlaceName);
            Point ClipPlace = GetBoardPlace(ClipPlaceName);
            Rectangle Clip = Rectangle.Intersect(new Rectangle(ClipPlace.X, ClipPlace.Y, ClipWidth, ClipHeight), PageSource);
            if (Clip.Height > 0)
            {
                Interface.BeginMenu(g, false, Clip);
                for (int E = 0; E < ArrayEntryFlag.Length; ++E)
                {
                    int Top = ListPlace.Y + E * RowHeight - (int)ListShift;
                    if (Top > Clip.Top - RowHeight && Top < Clip.Bottom)
                    {
                        DrawEntry(g, E, ListPlace.X, Top);
                    }
                }

                g.End();
            }

            Interface.BeginMenu(g, false, Rectangle.Empty);
            DrawHelp(g);
            if (Step == Steps.List || Step == Steps.Opening)
            {
                Window.DrawSelectCursor(g, ListPlace.X - HandShift, ListPlace.Y + (int)HandPlace, HandTime, FullAlpha);
            }

            g.End();
        }

        private void DrawBar(CustomSpriteBatch g)
        {
            int Top = GetBoardPlace(BarPlaceName).Y + (int)BarShift;
            int MiddleHeight = (int)GetBarHeight() - BarEndHeight * 2;
            int[] ArrayHeight = { BarEndHeight, MiddleHeight, BarEndHeight };
            for (int B = 0; B < ArrayBarPicture.Length; ++B)
            {
                Rectangle Source;
                Texture2D Sheet = Painter.GetPicture(ArrayBarPicture[B], out Source);
                if (Sheet != null)
                {
                    g.Draw(Sheet, new Rectangle(BarLeft, Top, Source.Width, ArrayHeight[B]), Source, Color.White);
                }

                Top += ArrayHeight[B];
            }
        }

        private void DrawEntry(CustomSpriteBatch g, int Entry, int X, int Y)
        {
            string NumberText = (Entry + 1).ToString();
            string NameText = Messages.GetText(MessageUnknown);
            int Red = FullAlpha;
            int Green = FullAlpha;
            int Blue = FullAlpha;
            if (IsKnown(Entry))
            {
                NameText = Messages.GetText(MessageFirstEntry + Entry);
                if (DarkCloud2HelpContent.IsPicture(Entry))
                {
                    Red = 0x60;
                    Green = 0xE0;
                    Blue = 0xE0;
                }
            }

            int NumberLeft = X + Interface.Font.GetTextWidth(NumberRoom) - Interface.Font.GetTextWidth(NumberText);
            Interface.Font.DrawText(g, NumberText, NumberLeft, Y, Red, Green, Blue, FullAlpha);
            Interface.Font.DrawText(g, NameText, X + Interface.Font.GetTextWidth(NameGap), Y, Red, Green, Blue, FullAlpha);
        }

        private void DrawHelp(CustomSpriteBatch g)
        {
            string[] ArrayLine = Messages.GetText(MessageHelp).Replace(ButtonWord, CancelKeyName + ButtonWord).Split('\n');
            int TextWidth = 0;
            foreach (string ActiveLine in ArrayLine)
            {
                TextWidth = Math.Max(TextWidth, Interface.Font.GetTextWidth(ActiveLine));
            }

            Point Place = GetBoardPlace(HelpPlaceName);
            Window.DrawVersatile4(g, new Rectangle(Place.X, Place.Y, TextWidth + HelpWidthOver, ArrayLine.Length * MessageFont.LineHeight + HelpHeightOver), 1f, FullAlpha);
            for (int L = 0; L < ArrayLine.Length; ++L)
            {
                Interface.Font.DrawPlainText(g, ArrayLine[L], Place.X + HelpTextLeft, Place.Y + HelpTextTop + L * MessageFont.LineHeight, HelpShade, HelpShade,
                    HelpShade, FullAlpha);
            }
        }

        private void DrawPage(CustomSpriteBatch g)
        {
            if (ArrayOpenPage == null)
            {
                Movies.Draw(g);
                return;
            }

            DarkCloud2MoviePlayer.DrawPicture(g, ArrayOpenPage[Page]);

            // Both buttons' names come before their colons.
            string[] ArrayPart = ActionCommandWindow.Fill(Messages.GetText(MessagePicture), string.Empty, string.Empty, Page + 1, ArrayOpenPage.Length).Split(':');
            string LineText = ConfirmKeyName + ":" + ArrayPart[1] + CancelKeyName + ":" + ArrayPart[2];
            int LineTop = BrightSky2Interface.MenuHeight - PageLineRise;
            Interface.BeginMenu(g, false, Rectangle.Empty);
            Interface.FillBox(g, PageLineLeft, LineTop, PageLineLeft + PageLineWidth, LineTop + PageLineHeight, Color.Black * 0.5f);
            Interface.Font.DrawText(g, LineText, PageTextLeft, BrightSky2Interface.MenuHeight - PageTextRise, FullAlpha, FullAlpha, FullAlpha, FullAlpha);
            g.End();
        }
    }
}
