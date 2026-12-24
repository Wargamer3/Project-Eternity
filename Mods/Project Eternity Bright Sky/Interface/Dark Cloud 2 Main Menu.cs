using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The menu Triangle opens (CMenuInter of menu/menumain.cpp): the scene in the lens of the main frame, the six pages at its left, the place's name and the
    /// time of day. The frame slides away for the pages that have their own back and comes back once they close.
    /// </summary>
    public class DarkCloud2MainMenu
    {
        public enum Pages { None, Item, Character, Make, WorldMap, FloorMap, Options, Help }

        /// <summary>
        /// MENU_MAIN_FRAME_: how the frame moves.
        /// </summary>
        private enum FrameModes { Opening, Closing, SlidingLeft, SlidingBack, LeavingRight, ReturningRight, Resting }

        private enum Steps { Closed, Opening, Select, Notice, FadingOut, Page, Returning, Closing }

        /// <summary>
        /// GetMenuMainIconChar: the form of each page's name.
        /// </summary>
        private static readonly string[] ArrayFormName = { string.Empty, "mi0", "mi2", "mi3", "mi4", "mi9", "mi5", "mi6" };
        private const string NamePart = "mi0";
        private const string UnknownPart = "mi1";

        /// <summary>
        /// baseposoffset_tbl and actposoffsettbl1 for these pages, then basepos, farleft, xyoffset and actpos of the American game.
        /// </summary>
        private static readonly int[] ArrayRestOffset = { 0, -40, -20, -4, 0, 0, 0, 0 };
        private static readonly Point[] ArrayTitleOffset = { Point.Zero, new Point(40, 3), new Point(-12, 0), Point.Zero, Point.Zero, Point.Zero, new Point(0, -5), new Point(0, -5) };
        private const int NameTop = 84;
        private const int NameStep = 38;
        private const int NameAwayX = 44 - 260;
        private const int TitleX = 44;
        private const int TitleY = 16;
        private const float NameArcX = 170f;
        private const float NameArcReach = 110f;
        private const float NameArcStart = 0.44879895f;
        private const float NameArcStep = 0.35298797f;
        private const float NameRate = 4f;
        private const float CharacterNameRateY = 12f;
        private const int NameHandShift = 42;
        private const float PulseStep = MathHelper.Pi / 40f;
        private const float PulseReach = 0.25f;

        private const string AreaFormName = "areaboard";
        private const string TimeFormName = "timeboard";
        private const string InAction = "中へ";
        private const string OutAction = "外へ";
        private const int AreaNameMiddle = 122;
        private const int AreaNameTop = 7;
        private const string DayPart = "日間";
        private const string HourPart = "時";
        private const string MinutePart = "分";
        private const string FuturePart = "未来";
        private const string MorningPart = "AM";
        private const string AfternoonPart = "PM";
        private const string ColonPart = ";";
        private const int DayLimit = 9999;

        private const string CursorFormName = "cursor0";
        private const string CursorPartName = "cursor0";
        private const float CursorRate = 2.6f;
        private const int CursorShadow = 3;
        private static readonly Rectangle HandSource = new Rectangle(62, 1, 40, 24);

        private const string FrameSheetName = "bg16";
        private const string CommonSheetName = "mnmain";
        private static readonly Rectangle FrameSource = new Rectangle(0, 0, 704, 416);
        private const float FrameMiddleX = 350f;
        private const float FrameMiddleY = 208f;
        private const float OpenLensX = 256f;
        private const float ItemLensX = 158f;
        private const float CharacterLensX = 860f;
        private const float ProgressEnd = 10f;
        private const float SlideStep = 11.285714f;
        private const float SwingStart = MathHelper.Pi / 12f;
        private const float SwingStep = 0.08726647f;
        private const float SwingRate = 24f;

        /// <summary>
        /// The scene's picture in the lens, at the size the frame rests at.
        /// </summary>
        private const float PictureHeight = 320f;
        private const float PictureRatio = 1.23f;
        private const float PictureLeft = 198f;
        private const float OpenPictureLeft = 0.49f;
        private const float ClosePictureLeft = 0.55f;

        /// <summary>
        /// MenuMainFrameDraw's lights on the ring.
        /// </summary>
        private static readonly Rectangle GlowSource = new Rectangle(26, 8, 30, 18);
        private static readonly Rectangle SparkSource = new Rectangle(4, 10, 14, 14);
        private const float GlowOuter = 160f;
        private const float GlowInner = 120f;
        private const float SparkSize = 48f;
        private const float SparkRatio = 1.25f;

        private const int MessageFuture = 40;
        private const int MessageNoMove = 42;
        private const int MessageFutureNow = 46;
        private const float FadeStep = 1f / 40f;

        private const string TopicStart = "Fishing Contest: ";
        private const string RaceTopicStart = "Finny Frenzy: ";
        private const string TopicEnd = " hr(s). to go";
        private static readonly Rectangle TopicTitleSource = new Rectangle(0x66, 0, 0x28, 0xC);
        private static readonly Rectangle TopicPlace = new Rectangle(20, 36, 180, 24);
        private const int TopicTitlePlace = 22;
        private const int TopicTextTop = 0x26;
        private const int TopicTextStart = 30;
        private const int TopicTextEnd = 0xD2;
        private const int FullAlpha = 128;

        private const int SoundCursor = 0;
        private const int SoundDecide = 1;
        private const int SoundWindow = 0x13;
        private const int SoundPage = 2;
        private const int SoundCancel = 5;

        private readonly GraphicsDevice Device;
        private readonly BrightSky2Interface Interface;
        private readonly MessageWindow Window;
        private readonly MenuMessageBank Messages;
        private readonly MenuLayout Layout;
        private readonly MenuFormPainter Painter;
        private readonly Texture2D FrameSheet;
        private readonly Texture2D CommonSheet;
        private readonly BasicEffect GlowEffect;
        private readonly VertexPositionColorTexture[] ArrayGlowVertex;
        private readonly List<Pages> ListPage;
        private readonly Vector2[] ArrayNamePlace;
        public readonly List<int> ListSound;

        /// <summary>
        /// MenuCapture: the scene behind the menu, without the marks and the gauges.
        /// </summary>
        public RenderTarget2D PictureTarget;
        public bool IsPictureNeeded;

        /// <summary>
        /// The lens of the Item page: the scene in it gives way to the dark.
        /// </summary>
        public static readonly Color DarkLens = new Color(40, 30, 41);
        private const int LensDarkWait = 2;
        private const float LensDarkStep = 0.2f;
        private int LensDarkFrames;
        private float LensDarkness;

        private Steps Step;
        private FrameModes FrameMode;
        private float Progress;
        private float ProgressStep;
        private float LensX;
        private float Swing;
        private int Select;
        private Pages ActivePage;
        private bool AreNamesAway;
        private bool AreBoardsIn;
        private Vector2 AreaPlace;
        private Vector2 TimePlace;
        private Vector2 CursorPlace;
        private int Counter;
        private float Shade;
        private string NoticeText;
        private string TopicText;
        private int TopicX;
        private int TopicAlpha;

        /// <summary>
        /// What the party can open: the Make page with a camera, the Help with its receiver, the maps once the story lets the party move.
        /// </summary>
        public bool IsMakeKnown;
        public bool IsHelpKnown;
        public bool IsMoveKnown;
        public bool IsMoveLocked;
        public bool IsCharacterLocked;
        public bool IsInFuture;
        public bool IsFutureClosed;
        public string PlaceName;
        public int Day;
        public float Hour;

        public DarkCloud2MainMenu(GraphicsDevice Device, BrightSky2Interface Interface, MessageWindow Window, MenuMessageBank Messages, List<string> ListLoadError)
        {
            this.Device = Device;
            this.Interface = Interface;
            this.Window = Window;
            this.Messages = Messages;
            Layout = new MenuLayout();
            string ScriptPath = BrightSky2Content.DataPath + BrightSky2Content.MenuDataFolder + BrightSky2Content.CommonMenuScriptName;
            if (File.Exists(ScriptPath))
            {
                Layout.AddScript(System.Text.CodePagesEncodingProvider.Instance.GetEncoding(932).GetString(File.ReadAllBytes(ScriptPath)));
            }
            else
            {
                ListLoadError.Add("Missing " + ScriptPath);
            }

            FrameSheet = BrightSky2Interface.LoadSheet(Device, BrightSky2Content.GetTexturePath(BrightSky2Content.MenuTextureFolder, FrameSheetName), ListLoadError);
            CommonSheet = BrightSky2Interface.LoadSheet(Device, BrightSky2Content.GetTexturePath(BrightSky2Content.MenuTextureFolder, CommonSheetName), ListLoadError);
            Painter = new MenuFormPainter(Interface, Layout);
            Painter.AddSheet(CommonSheetName, CommonSheet);
            GlowEffect = new BasicEffect(Device);
            GlowEffect.TextureEnabled = true;
            GlowEffect.VertexColorEnabled = true;
            ArrayGlowVertex = new VertexPositionColorTexture[4];
            ListPage = new List<Pages>();
            ArrayNamePlace = new Vector2[ArrayFormName.Length];
            ListSound = new List<int>();
            PictureTarget = null;
            IsPictureNeeded = false;
            LensDarkFrames = 0;
            LensDarkness = 0f;
            Step = Steps.Closed;
            FrameMode = FrameModes.Resting;
            Progress = 0f;
            ProgressStep = 0f;
            LensX = FrameMiddleX;
            Swing = 0f;
            Select = 0;
            ActivePage = Pages.None;
            AreNamesAway = false;
            AreBoardsIn = false;
            AreaPlace = Vector2.Zero;
            TimePlace = Vector2.Zero;
            CursorPlace = Vector2.Zero;
            Counter = 0;
            Shade = 0f;
            NoticeText = string.Empty;
            TopicText = string.Empty;
            TopicX = 0;
            TopicAlpha = 0;
            IsMakeKnown = false;
            IsHelpKnown = false;
            IsMoveKnown = false;
            IsMoveLocked = false;
            IsCharacterLocked = false;
            IsInFuture = false;
            IsFutureClosed = false;
            PlaceName = string.Empty;
            Day = 0;
            Hour = 0f;
        }

        public bool IsOpen
        {
            get
            {
                return Step != Steps.Closed;
            }
        }

        /// <summary>
        /// Whether the frame has come to where the open page needs it.
        /// </summary>
        public bool IsFrameStill
        {
            get
            {
                return FrameMode == FrameModes.Resting;
            }
        }

        /// <summary>
        /// The page that is open, or that the frame comes back from.
        /// </summary>
        public Pages OpenedPage
        {
            get
            {
                return ActivePage;
            }
        }

        /// <summary>
        /// Whether the frame moves back from a page that closes.
        /// </summary>
        public bool IsReturning
        {
            get
            {
                return Step == Steps.Returning;
            }
        }

        public float LensPlace
        {
            get
            {
                return LensX;
            }
        }

        /// <summary>
        /// MenuInternInit for a town or a dungeon: the frame comes from the whole screen onto the scene.
        /// </summary>
        public void Open(bool IsInTown, bool IsCursorKept)
        {
            int LastSelect = 0;
            if (IsCursorKept)
            {
                LastSelect = Select;
            }

            ListPage.Clear();
            ListPage.Add(Pages.Item);
            ListPage.Add(Pages.Character);
            ListPage.Add(Pages.Make);
            if (IsInTown)
            {
                ListPage.Add(Pages.WorldMap);
            }
            else
            {
                ListPage.Add(Pages.FloorMap);
            }

            ListPage.Add(Pages.Options);
            ListPage.Add(Pages.Help);
            IsPictureNeeded = true;
            Step = Steps.Opening;
            FrameMode = FrameModes.Opening;
            Progress = 0f;
            ProgressStep = 0.7f;
            LensX = OpenLensX;
            Select = LastSelect;
            ActivePage = Pages.None;
            AreNamesAway = false;
            AreBoardsIn = false;
            AreaPlace = GetStart(AreaFormName);
            TimePlace = GetStart(TimeFormName);
            for (int N = 0; N < ListPage.Count; ++N)
            {
                ArrayNamePlace[(int)ListPage[N]] = new Vector2(NameAwayX - 44, NameTop + NameStep * N);
            }

            CursorPlace = GetCursorGoal();
            Counter = 0;
            Shade = 0f;
            TopicText = string.Empty;
            TopicAlpha = 0;
        }

        /// <summary>
        /// MakeMenuTopic: what goes on at the pond of Palm Brinks, for some hours more.
        /// </summary>
        public void SetTopic(DarkCloud2Tour.Tours RunningTour, int HoursLeft)
        {
            TopicText = string.Empty;
            if (RunningTour == DarkCloud2Tour.Tours.Contest)
            {
                TopicText = TopicStart + HoursLeft + TopicEnd;
            }
            else if (RunningTour == DarkCloud2Tour.Tours.Race)
            {
                TopicText = RaceTopicStart + HoursLeft + TopicEnd;
            }

            TopicX = TopicTextStart;
        }

        public void Close()
        {
            Step = Steps.Closed;
            IsPictureNeeded = false;
        }

        private Vector2 GetStart(string FormName)
        {
            MenuForm ActiveForm = Layout.GetForm(FormName);
            if (ActiveForm == null)
            {
                return Vector2.Zero;
            }

            return ActiveForm.StartPosition;
        }

        private Vector2 GetNameGoal(int Slot)
        {
            Pages NamedPage = ListPage[Slot];
            if (AreNamesAway && NamedPage == ActivePage)
            {
                Point Offset = ArrayTitleOffset[(int)NamedPage];
                return new Vector2(TitleX + Offset.X, TitleY + Offset.Y);
            }

            float Y = NameTop + NameStep * Slot;
            if (AreNamesAway)
            {
                return new Vector2(NameAwayX, Y);
            }

            return new Vector2((int)(ArrayRestOffset[(int)NamedPage] + NameArcX - NameArcReach * (float)Math.Sin(NameArcStart + NameArcStep * Slot)), Y);
        }

        private Vector2 GetCursorGoal()
        {
            return ArrayNamePlace[(int)ListPage[Select]] - new Vector2(NameHandShift, 0f);
        }

        private bool IsKnown(Pages NamedPage)
        {
            switch (NamedPage)
            {
                case Pages.Make:
                    return IsMakeKnown;

                case Pages.Help:
                    return IsHelpKnown;

                case Pages.WorldMap:
                case Pages.FloorMap:
                    return IsMoveKnown;
            }

            return true;
        }

        private static Vector2 MoveTo(Vector2 Place, Vector2 Goal, float RateX, float RateY)
        {
            Vector2 Next = new Vector2(Place.X + (Goal.X - Place.X) / RateX, Place.Y + (Goal.Y - Place.Y) / RateY);
            if (Math.Abs(Goal.X - Next.X) < 1f)
            {
                Next.X = Goal.X;
            }

            if (Math.Abs(Goal.Y - Next.Y) < 1f)
            {
                Next.Y = Goal.Y;
            }

            return Next;
        }

        private Vector2 SlideBoard(string FormName, Vector2 Place)
        {
            string ActionName = OutAction;
            if (AreBoardsIn)
            {
                ActionName = InAction;
            }

            MenuForm ActiveForm = Layout.GetForm(FormName);
            Vector4 Action;
            if (ActiveForm == null || !ActiveForm.DicActionByName.TryGetValue(ActionName, out Action))
            {
                return Place;
            }

            return MoveTo(Place, new Vector2(Action.X, Action.Y), Math.Max(1f, Action.Z), Math.Max(1f, Action.W));
        }

        /// <summary>
        /// MenuMainFrameStep.
        /// </summary>
        private void StepFrame()
        {
            switch (FrameMode)
            {
                case FrameModes.Opening:
                    Progress = Math.Min(ProgressEnd, Progress + ProgressStep);
                    if (Progress < 7.142857f)
                    {
                        ProgressStep = Math.Min(1.4f, ProgressStep + 0.3f);
                    }
                    else
                    {
                        ProgressStep = Math.Max(0.6f, ProgressStep - 0.3f);
                    }

                    LensX = OpenLensX + (FrameMiddleX - OpenLensX) * Progress / ProgressEnd;
                    EndFrameAt(Progress >= ProgressEnd);
                    break;

                case FrameModes.Closing:
                    Progress = Math.Max(0f, Progress - 1f);
                    LensX = OpenLensX + (FrameMiddleX - OpenLensX) * Progress / ProgressEnd;
                    EndFrameAt(Progress <= 0f);
                    break;

                case FrameModes.SlidingLeft:
                    LensX = Math.Max(ItemLensX, LensX - SlideStep);
                    EndFrameAt(LensX <= ItemLensX);
                    break;

                case FrameModes.SlidingBack:
                    LensX = Math.Min(FrameMiddleX, LensX + SlideStep);
                    EndFrameAt(LensX >= FrameMiddleX);
                    break;

                case FrameModes.LeavingRight:
                    Swing += SwingStep;
                    LensX = Math.Min(CharacterLensX, LensX + Math.Abs(SwingRate * (float)Math.Sin(Swing)));
                    EndFrameAt(LensX >= CharacterLensX);
                    break;

                case FrameModes.ReturningRight:
                    Swing += SwingStep;
                    LensX = Math.Max(FrameMiddleX, LensX - Math.Abs(SwingRate * (float)Math.Sin(Swing)));
                    EndFrameAt(LensX <= FrameMiddleX);
                    break;
            }
        }

        private void EndFrameAt(bool IsArrived)
        {
            if (IsArrived)
            {
                FrameMode = FrameModes.Resting;
            }
        }

        /// <summary>
        /// One frame of what the menu keeps moving, also while one of its pages is open.
        /// </summary>
        public void StepBack()
        {
            ++Counter;
            StepFrame();
            StepLens();
            for (int N = 0; N < ListPage.Count; ++N)
            {
                Vector2 Goal = GetNameGoal(N);
                float RateY = NameRate;
                if (ListPage[N] == Pages.Character && AreNamesAway && ActivePage == Pages.Character)
                {
                    RateY = CharacterNameRateY;
                }

                ArrayNamePlace[(int)ListPage[N]] = MoveTo(ArrayNamePlace[(int)ListPage[N]], Goal, NameRate, RateY);
            }

            AreaPlace = SlideBoard(AreaFormName, AreaPlace);
            TimePlace = SlideBoard(TimeFormName, TimePlace);
            CursorPlace = MoveTo(CursorPlace, GetCursorGoal(), CursorRate, CursorRate);
            StepTopic();
            if (Step == Steps.Returning && IsFrameStill)
            {
                Step = Steps.Select;
                ActivePage = Pages.None;
            }
        }

        private void StepLens()
        {
            if (ActivePage != Pages.Item || Step == Steps.Returning)
            {
                LensDarkFrames = 0;
                LensDarkness = Math.Max(0f, LensDarkness - LensDarkStep);
                return;
            }

            ++LensDarkFrames;
            if (LensDarkFrames > LensDarkWait)
            {
                LensDarkness = Math.Min(1f, LensDarkness + LensDarkStep);
            }
        }

        private void StepTopic()
        {
            if (AreBoardsIn && Step != Steps.Closing)
            {
                TopicAlpha = Math.Min(FullAlpha, TopicAlpha + 4);
            }
            else
            {
                TopicAlpha = Math.Max(0, TopicAlpha - 18);
            }

            --TopicX;
            if (TopicX < TopicTextStart - Interface.Font.GetTextWidth(TopicText))
            {
                TopicX = TopicTextEnd;
            }
        }

        /// <summary>
        /// One frame of the menu: gives the page to open now.
        /// </summary>
        public Pages Update(VillageMenuPad Pad, bool IsMenuKeyPressed)
        {
            ListSound.Clear();
            StepBack();
            if (Step != Steps.FadingOut)
            {
                Shade = Math.Max(0f, Shade - FadeStep);
            }

            switch (Step)
            {
                case Steps.Opening:
                    if (IsFrameStill)
                    {
                        Step = Steps.Select;
                        AreBoardsIn = true;
                    }
                    break;

                case Steps.Select:
                    return UpdateSelect(Pad, IsMenuKeyPressed);

                case Steps.Notice:
                    if (Pad.IsConfirmPressed || Pad.IsCancelPressed)
                    {
                        ListSound.Add(SoundDecide);
                        Step = Steps.Select;
                    }
                    break;

                case Steps.FadingOut:
                    Shade = Math.Min(1f, Shade + FadeStep);
                    if (Shade >= 1f)
                    {
                        Step = Steps.Page;
                        return ActivePage;
                    }
                    break;

                case Steps.Page:
                    // The page has closed on its own.
                    Return();
                    break;

                case Steps.Closing:
                    if (IsFrameStill)
                    {
                        Close();
                    }
                    break;
            }

            return Pages.None;
        }

        private Pages UpdateSelect(VillageMenuPad Pad, bool IsMenuKeyPressed)
        {
            if (Pad.IsCancelPressed)
            {
                ListSound.Add(SoundCancel);
                Step = Steps.Closing;
                FrameMode = FrameModes.Closing;
                AreNamesAway = true;
                AreBoardsIn = false;
                return Pages.None;
            }

            if (Pad.IsConfirmPressed || Pad.IsSquarePressed || IsMenuKeyPressed)
            {
                return Choose(ListPage[Select]);
            }

            int LastSelect = Select;
            if (Pad.IsUpPressed)
            {
                --Select;
            }
            else if (Pad.IsDownPressed)
            {
                ++Select;
            }

            Select = (Select + ListPage.Count) % ListPage.Count;
            if (Select != LastSelect)
            {
                ListSound.Add(SoundCursor);
                if (Math.Abs(Select - LastSelect) > 1)
                {
                    CursorPlace = GetCursorGoal();
                }
            }

            return Pages.None;
        }

        /// <summary>
        /// CMenuInter::PushOk.
        /// </summary>
        private Pages Choose(Pages ChosenPage)
        {
            bool IsMap = ChosenPage == Pages.WorldMap || ChosenPage == Pages.FloorMap;
            NoticeText = string.Empty;
            if (ChosenPage == Pages.WorldMap && IsInFuture)
            {
                NoticeText = Messages.GetText(MessageFuture);
                if (IsFutureClosed)
                {
                    NoticeText = Messages.GetText(MessageFutureNow);
                }
            }
            else if (IsMap && IsMoveKnown && IsMoveLocked)
            {
                NoticeText = Messages.GetText(MessageNoMove);
            }

            if (NoticeText != string.Empty || !IsKnown(ChosenPage) || (ChosenPage == Pages.Character && IsCharacterLocked))
            {
                ListSound.Add(SoundCancel);
                if (NoticeText != string.Empty)
                {
                    Step = Steps.Notice;
                }

                return Pages.None;
            }

            ListSound.Add(SoundWindow);
            ActivePage = ChosenPage;
            if (IsMap)
            {
                Step = Steps.FadingOut;
                return Pages.None;
            }

            ListSound.Add(SoundPage);
            Step = Steps.Page;
            AreNamesAway = true;
            AreBoardsIn = false;
            if (ChosenPage == Pages.Item)
            {
                FrameMode = FrameModes.SlidingLeft;
            }
            else if (ChosenPage == Pages.Character)
            {
                FrameMode = FrameModes.LeavingRight;
                Swing = SwingStart;
            }

            return ChosenPage;
        }

        /// <summary>
        /// The open page leaves: the frame and the names come back.
        /// </summary>
        public void Return()
        {
            Step = Steps.Returning;
            AreNamesAway = false;
            AreBoardsIn = true;
            Swing = SwingStart;
            if (ActivePage == Pages.Item)
            {
                FrameMode = FrameModes.SlidingBack;
            }
            else if (ActivePage == Pages.Character)
            {
                FrameMode = FrameModes.ReturningRight;
            }
        }

        /// <summary>
        /// The frame with the scene in its lens, Drop pixels under where it rests.
        /// </summary>
        public void DrawFrame(CustomSpriteBatch g, float Drop)
        {
            float Rate = Progress / ProgressEnd;
            float Scale = 1.5f - 0.5f * Rate;
            Vector2 Lens = new Vector2(LensX, FrameMiddleY + Drop);
            Color PictureColor = Color.White;
            Color FrameColor = Color.White;
            if (FrameMode == FrameModes.Opening || FrameMode == FrameModes.Closing)
            {
                FrameColor = Color.White * Rate;
                if (FrameMode == FrameModes.Opening)
                {
                    PictureColor = FrameColor;
                }
            }

            // Smoothed, unlike the menus' other pictures: the scene and the frame change size.
            g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, null, null, null, BrightSky2Interface.GetMenuMatrix(Device.Viewport));
            if (PictureTarget != null)
            {
                if (Step == Steps.Opening || Step == Steps.Closing)
                {
                    g.Draw(PictureTarget, new Rectangle(0, 0, BrightSky2Interface.ScreenWidth, BrightSky2Interface.MenuHeight), Color.White);
                }

                g.Draw(PictureTarget, GetPicturePlace(Lens, Scale), PictureColor);
                if (LensDarkness > 0f)
                {
                    Interface.FillBox(g, 0, 0, BrightSky2Interface.ScreenWidth, BrightSky2Interface.MenuHeight, DarkLens * LensDarkness);
                }
            }

            if (FrameSheet != null)
            {
                g.Draw(FrameSheet, new Rectangle((int)(Lens.X - FrameMiddleX * Scale), (int)(Lens.Y - FrameMiddleY * Scale), (int)(FrameSource.Width * Scale),
                    (int)(FrameSource.Height * Scale)), FrameSource, FrameColor);
            }

            g.End();
            DrawLights(g, Lens, Rate, Scale, FrameColor);
        }

        private Rectangle GetPicturePlace(Vector2 Lens, float Scale)
        {
            int Height = (int)(PictureHeight * Scale);
            int Width = (int)(PictureRatio * Height);
            Rectangle Place = new Rectangle((int)(Lens.X - PictureLeft * Scale), (int)(Lens.Y - PictureHeight * 0.5f * Scale), Width, Height);
            if (Step == Steps.Opening)
            {
                Place.X = (int)(Lens.X - OpenPictureLeft * Width);
            }
            else if (Step == Steps.Closing)
            {
                Place.X = (int)(Lens.X - ClosePictureLeft * Width);
            }

            if (Width > BrightSky2Interface.ScreenWidth)
            {
                Place.X = 0;
                Place.Width = BrightSky2Interface.ScreenWidth;
            }

            if (Height > BrightSky2Interface.MenuHeight)
            {
                Place.Y = 0;
                Place.Height = BrightSky2Interface.MenuHeight;
            }

            return Place;
        }

        private static Vector2 GetRingPoint(Vector2 Lens, float Radius, float Angle)
        {
            return Lens - new Vector2((float)Math.Cos(Angle), (float)Math.Sin(Angle)) * Radius;
        }

        /// <summary>
        /// The light along the ring and its spark, turned by the frame's coming.
        /// </summary>
        private void DrawLights(CustomSpriteBatch g, Vector2 Lens, float Rate, float Scale, Color LightColor)
        {
            if (CommonSheet == null)
            {
                return;
            }

            float Turn = MathHelper.PiOver4 * Rate;
            float Angle = Turn - MathHelper.Pi / 6f;
            float EndAngle = Angle + MathHelper.PiOver4;
            SetGlowVertex(0, GetRingPoint(Lens, GlowOuter * Scale, Angle), GlowSource.Left, GlowSource.Top, LightColor);
            SetGlowVertex(1, GetRingPoint(Lens, GlowInner * Scale, Angle - MathHelper.Pi / 12f), GlowSource.Left, GlowSource.Bottom, LightColor);
            SetGlowVertex(2, GetRingPoint(Lens, GlowOuter * Scale, EndAngle), GlowSource.Right, GlowSource.Top, LightColor);
            SetGlowVertex(3, GetRingPoint(Lens, GlowInner * Scale, EndAngle + 0.24166098f), GlowSource.Right, GlowSource.Bottom, LightColor);
            Viewport View = Device.Viewport;
            GlowEffect.Texture = CommonSheet;
            GlowEffect.World = BrightSky2Interface.GetMenuMatrix(View);
            GlowEffect.Projection = Matrix.CreateOrthographicOffCenter(0f, View.Width, View.Height, 0f, 0f, 1f);
            Device.BlendState = BlendState.Additive;
            Device.DepthStencilState = DepthStencilState.None;
            Device.RasterizerState = RasterizerState.CullNone;
            Device.SamplerStates[0] = SamplerState.LinearClamp;
            foreach (EffectPass ActivePass in GlowEffect.CurrentTechnique.Passes)
            {
                ActivePass.Apply();
                Device.DrawUserPrimitives(PrimitiveType.TriangleStrip, ArrayGlowVertex, 0, 2);
            }

            Vector2 SparkPlace = GetRingPoint(Lens, GlowOuter * Scale, Turn - 0.83775806f);
            float SparkSide = SparkSize * Scale;
            Interface.BeginMenu(g, true, Rectangle.Empty);
            g.Draw(CommonSheet, new Rectangle((int)SparkPlace.X, (int)SparkPlace.Y, (int)SparkSide, (int)(SparkRatio * SparkSide)), SparkSource, LightColor);
            g.End();
        }

        private void SetGlowVertex(int Index, Vector2 Place, int U, int V, Color LightColor)
        {
            ArrayGlowVertex[Index] = new VertexPositionColorTexture(new Vector3(Place, 0f), LightColor,
                new Vector2(U / (float)CommonSheet.Width, V / (float)CommonSheet.Height));
        }

        /// <summary>
        /// The menu under its pages: black and the frame.
        /// </summary>
        public void DrawBack(CustomSpriteBatch g, float Drop)
        {
            Interface.BeginMenu(g, false, Rectangle.Empty);
            Interface.FillBox(g, 0, 0, BrightSky2Interface.ScreenWidth, BrightSky2Interface.MenuHeight, Color.Black);
            g.End();
            DrawFrame(g, Drop);
        }

        /// <summary>
        /// The names of the pages, the one of the open page as the screen's title, with the place and the hour.
        /// </summary>
        public void DrawNames(CustomSpriteBatch g)
        {
            Interface.BeginMenu(g, false, Rectangle.Empty);
            for (int N = 0; N < ListPage.Count; ++N)
            {
                bool IsPulsing = N == Select && !AreNamesAway && Step != Steps.Opening;
                DrawName(g, ListPage[N], ArrayNamePlace[(int)ListPage[N]], IsPulsing);
            }

            DrawBoards(g);
            g.End();
        }

        private void DrawName(CustomSpriteBatch g, Pages NamedPage, Vector2 Place, bool IsPulsing)
        {
            Painter.ListHiddenPart.Clear();
            string ShownPart = NamePart;
            if (IsKnown(NamedPage))
            {
                Painter.ListHiddenPart.Add(UnknownPart);
            }
            else
            {
                Painter.ListHiddenPart.Add(NamePart);
                ShownPart = UnknownPart;
            }

            MenuForm NameForm = Layout.GetForm(ArrayFormName[(int)NamedPage]);
            Painter.DrawForm(g, NameForm, Place);
            Painter.ListHiddenPart.Clear();
            if (NameForm == null || !IsPulsing)
            {
                return;
            }

            MenuFormPart Part = NameForm.GetPart(ShownPart);
            Rectangle Source;
            Texture2D Sheet = Painter.GetPicture(Part.TextureName, out Source);
            if (Sheet != null)
            {
                float Pulse = PulseReach * Math.Abs((float)Math.Sin(Counter * PulseStep));
                int Light = (int)(255f * Pulse);
                g.Draw(Sheet, new Rectangle((int)Place.X + Part.X, (int)Place.Y + Part.Y, Source.Width, Source.Height), Source, new Color(Light, Light, Light, 0));
            }
        }

        /// <summary>
        /// The title of a page opened without the menu.
        /// </summary>
        public void DrawTitle(CustomSpriteBatch g, Pages TitledPage)
        {
            Point Offset = ArrayTitleOffset[(int)TitledPage];
            Interface.BeginMenu(g, false, Rectangle.Empty);
            DrawName(g, TitledPage, new Vector2(TitleX + Offset.X, TitleY + Offset.Y), false);
            g.End();
        }

        private void DrawBoards(CustomSpriteBatch g)
        {
            Painter.DrawForm(g, Layout.GetForm(AreaFormName), AreaPlace);
            int NameLeft = (int)AreaPlace.X + AreaNameMiddle - Interface.Font.GetTextWidth(PlaceName) / 2;
            Interface.Font.DrawText(g, PlaceName, NameLeft, (int)AreaPlace.Y + AreaNameTop, FullAlpha, FullAlpha, FullAlpha, FullAlpha);
            if (!IsMoveKnown)
            {
                return;
            }

            int ClockHour = (int)Hour;
            int ClockMinute = MathHelper.Clamp((int)(60f * (Hour - ClockHour)), 0, 59);
            Painter.DicNumberByPart[DayPart] = Math.Min(DayLimit, Day + 1);
            if (IsInFuture)
            {
                Painter.DicNumberByPart.Remove(HourPart);
                Painter.DicNumberByPart.Remove(MinutePart);
                Painter.ListHiddenPart.Add(MorningPart);
                Painter.ListHiddenPart.Add(AfternoonPart);
                Painter.ListHiddenPart.Add(ColonPart);
            }
            else
            {
                Painter.ListHiddenPart.Add(FuturePart);
                if (ClockHour >= 12)
                {
                    Painter.ListHiddenPart.Add(MorningPart);
                    ClockHour -= 12;
                }
                else
                {
                    Painter.ListHiddenPart.Add(AfternoonPart);
                }

                Painter.DicNumberByPart[HourPart] = ClockHour;
                Painter.DicNumberByPart[MinutePart] = ClockMinute;
            }

            Painter.DrawForm(g, Layout.GetForm(TimeFormName), TimePlace);
            Painter.ListHiddenPart.Clear();
        }

        /// <summary>
        /// The menu itself over its frame.
        /// </summary>
        public void DrawFront(CustomSpriteBatch g)
        {
            DrawNames(g);
            DrawTopic(g);
            Interface.BeginMenu(g, false, Rectangle.Empty);
            if (Step == Steps.Notice)
            {
                DrawNotice(g);
            }
            else if (Step == Steps.Select || Step == Steps.FadingOut)
            {
                DrawCursor(g);
            }

            if (Shade > 0f)
            {
                Interface.FillBox(g, 0, 0, BrightSky2Interface.ScreenWidth, BrightSky2Interface.MenuHeight, Color.Black * Shade);
            }

            g.End();
        }

        private void DrawNotice(CustomSpriteBatch g)
        {
            string[] ArrayLine = NoticeText.Split('\n');
            int TextWidth = 0;
            foreach (string ActiveLine in ArrayLine)
            {
                TextWidth = Math.Max(TextWidth, Interface.Font.GetTextWidth(ActiveLine));
            }

            int Width = TextWidth + MessageWindow.YesNoTextLeft * 2;
            int Height = ArrayLine.Length * MessageFont.LineHeight + MessageWindow.CornerHeight * 2;
            Rectangle Place = new Rectangle((BrightSky2Interface.ScreenWidth - Width) / 2, (BrightSky2Interface.MenuHeight - Height) / 2, Width, Height);
            Window.DrawVersatile1(g, Place, 1f, FullAlpha);
            for (int L = 0; L < ArrayLine.Length; ++L)
            {
                Interface.Font.DrawText(g, ArrayLine[L], Place.X + MessageWindow.YesNoTextLeft, Place.Y + MessageWindow.CornerHeight + L * MessageFont.LineHeight, FullAlpha,
                    FullAlpha, FullAlpha, FullAlpha);
            }
        }

        private void DrawCursor(CustomSpriteBatch g)
        {
            MenuForm CursorForm = Layout.GetForm(CursorFormName);
            if (CommonSheet == null || CursorForm == null)
            {
                return;
            }

            MenuFormPart Hand = CursorForm.GetPart(CursorPartName);
            Painter.SwayFrames = Counter;
            Vector2 Place = CursorPlace + Painter.GetPartPlace(Hand);
            Painter.SwayFrames = MenuFormPainter.NoSway;
            Rectangle HandPlace = new Rectangle((int)Place.X, (int)Place.Y, HandSource.Width, HandSource.Height);
            g.Draw(CommonSheet, new Rectangle(HandPlace.X + CursorShadow, HandPlace.Y + CursorShadow, HandPlace.Width, HandPlace.Height), HandSource, Color.Black * 0.33f);
            g.Draw(CommonSheet, HandPlace, HandSource, Color.White);
        }

        /// <summary>
        /// DrawMenuTopic: the news running from the right under its small title.
        /// </summary>
        private void DrawTopic(CustomSpriteBatch g)
        {
            if (TopicText == string.Empty || TopicAlpha <= 0 || IsInFuture)
            {
                return;
            }

            float Opacity = TopicAlpha / (float)FullAlpha;
            Interface.BeginMenu(g, false, Rectangle.Empty);
            if (CommonSheet != null)
            {
                g.Draw(CommonSheet, new Rectangle(TopicTitlePlace, TopicTitlePlace, TopicTitleSource.Width, TopicTitleSource.Height), TopicTitleSource, Color.White * Opacity);
            }

            Interface.FillBox(g, TopicPlace.Left - 2, TopicPlace.Top - 2, TopicPlace.Right + 2, TopicPlace.Bottom + 2, new Color(0x54, 0x44, 0x3C) * (0.6f * Opacity));
            g.End();
            Interface.BeginMenu(g, false, TopicPlace);
            Interface.Font.DrawText(g, TopicText, TopicX, TopicTextTop, FullAlpha, FullAlpha, FullAlpha, TopicAlpha);
            g.End();
        }
    }
}
