using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The Manuals page (menu_manual.cpp: InitMenuManual, MenuManualKey, MenuManualDraw), which the dungeon, town and edit menus open once Toan has
    /// the Manual: four subjects, each with its entries, and each entry a row of full screen pictures (manual/m{n}.pac) with their messages
    /// (manual.bin). Cross goes in and turns the pages, Square or L1 turns them back, Circle goes out.
    /// </summary>
    public class ManualPage
    {
        private enum Modes { Closed, Select, Opening, SlideIn, Reading, Closing }

        public const string ItemName = "Manual";
        public const string MessagePath = "commenu/manual.bin";
        public const string PicturePrefix = "manual_";
        public const string CursorSheetName = "mncursor";
        public const int CategoryCount = 4;

        /// <summary>
        /// The pictures an entry's first pack holds; the others are in its second.
        /// </summary>
        public const int FirstPackPictureCount = 3;

        private const int CategoryLevel = -2;
        private const int EntryLevel = -1;
        private const int ReadingLevel = 0;
        private const int TransitionTicks = 32;
        private const int PictureWidth = 640;
        private const int PictureHeight = 448;
        private const int PictureBrightness = 100;
        private const int PictureSnap = 3;
        private const int CategoryMessage = 100;
        private const int MessagesPerCategory = 1000;
        private const int FirstEntryMessage = 1000;
        private const int FirstReadingMessage = 1100;
        private const int MessagesPerEntry = 10;
        private const int ListTextX = 0x86;

        /// <summary>
        /// The subjects' window is made for nine rows and centres its own (MenuClsMes::SetBuffInfo gave EastKingMsgCls 9 rows).
        /// </summary>
        private const int CategoryTextY = 0x46 + 0x16 * (9 - CategoryCount) / 2;
        private const int EntryTextY = 0xEE;
        private const int WindowMarginX = 0x10;
        private const int WindowMarginY = 0xE;
        private const int WindowAlpha = 100;
        private const int DimTextAlpha = 0x50;
        private const int HandU = 0x60;
        private const int HandV = 0x60;
        private const int HandSize = 0x20;
        private const int HandShiftX = 0xC;
        private const int HandShiftY = 4;

        /// <summary>
        /// GetPos_AbsPosSet at the bottom: the part of the screen the reading window is set in.
        /// </summary>
        private const int AreaMargin = 0x10;
        private const int AreaWidth = 0x260;
        private const int AreaHeight = 0x1A0;
        private const int ArrowU = 0x40;
        private const int ArrowSize = 0x20;
        private const int PreviousArrowX = 0x40;
        private const int NextArrowX = 0x222;
        private const int ArrowY = 0x106 * BrightSkyInterface.ScreenHeight / PictureHeight;
        private const int NextButtons = ShopBoardMenu.PadR1 | ShopBoardMenu.PadCross | ShopBoardMenu.PadRight;
        private const int PreviousButtons = ShopBoardMenu.PadL1 | ShopBoardMenu.PadSquare | ShopBoardMenu.PadLeft;

        /// <summary>
        /// ManualTgaNum: the pictures of each subject's entries.
        /// </summary>
        private static readonly int[][] ArrayPictureCount = { new int[] { 2, 6, 4, 1, 2 }, new int[] { 1, 5, 3, 3, 3 }, new int[] { 3, 4, 3, 1 },
            new int[] { 2, 1, 5 } };

        /// <summary>
        /// The message that goes on over the picture before it, by subject, entry and message.
        /// </summary>
        private static readonly int[][] ArrayKeptPicture = { new int[] { 0, 4, 1 }, new int[] { 1, 1, 5 }, new int[] { 2, 3, 1 } };

        /// <summary>
        /// The menu sound the last tick asked for, SaveBoardMenu.NoSound for none.
        /// </summary>
        public int SoundToPlay;

        /// <summary>
        /// manual.bin, given by the screen.
        /// </summary>
        public byte[] ArrayMessage;

        private readonly BrightSkyInterface Interface;
        private readonly List<Texture2D> ListPicture;
        private List<string> ListReadingPage;
        private GraphicsDevice Device;
        private Texture2D CursorSheet;
        private Modes Mode;
        private int Level;
        private int Category;
        private int Entry;
        private int CategoryRow;
        private int EntryRow;
        private int CategoryHandY;
        private int EntryHandY;
        private int MessagePage;
        private int MessageScreen;
        private int PicturePage;
        private int PictureOffset;
        private int TransitionCount;

        public ManualPage(BrightSkyInterface Interface)
        {
            this.Interface = Interface;
            SoundToPlay = SaveBoardMenu.NoSound;
            ArrayMessage = null;
            ListPicture = new List<Texture2D>();
            ListReadingPage = new List<string>();
            Device = null;
            CursorSheet = null;
            Mode = Modes.Closed;
            Level = CategoryLevel;
            Category = 0;
            Entry = 0;
            CategoryRow = -1;
            EntryRow = -1;
            CategoryHandY = 0;
            EntryHandY = 0;
            MessagePage = 0;
            MessageScreen = 0;
            PicturePage = 0;
            PictureOffset = 0;
            TransitionCount = 0;
        }

        public static int GetEntryCount(int Category)
        {
            return ArrayPictureCount[Category].Length;
        }

        public static int GetPictureCount(int Category, int Entry)
        {
            return ArrayPictureCount[Category][Entry];
        }

        /// <summary>
        /// The disc's name of a picture: a letter by subject, then its entry and its place, such as a_2_5.
        /// </summary>
        public static string GetPictureName(int Category, int Entry, int Picture)
        {
            return (char)('a' + Category) + "_" + (Entry + 1) + "_" + (Picture + 1);
        }

        /// <summary>
        /// Whether the page has begun to close, which brings the menu's icons back.
        /// </summary>
        public bool IsClosing
        {
            get
            {
                return Mode == Modes.Closing || Mode == Modes.Closed;
            }
        }

        public bool IsOpen
        {
            get
            {
                return Mode != Modes.Closed;
            }
        }

        public bool IsReading
        {
            get
            {
                return Mode == Modes.Reading;
            }
        }

        /// <summary>
        /// The place of the picture the page shows or slides to among its entry's.
        /// </summary>
        public int ShownPicture
        {
            get
            {
                return PicturePage;
            }
        }

        /// <summary>
        /// InitMenuManual: the subjects, the hand on the first.
        /// </summary>
        public void Open(GraphicsDevice Device, List<string> ListLoadError)
        {
            this.Device = Device;
            if (Device != null)
            {
                CursorSheet = Interface.GetCharacterSheet(Device, CursorSheetName, ListLoadError);
            }

            Mode = Modes.Select;
            Level = CategoryLevel;
            Category = 0;
            Entry = 0;
            CategoryRow = -1;
            EntryRow = -1;
            CategoryHandY = 0;
            EntryHandY = 0;
            TransitionCount = 0;
            ListPicture.Clear();
            ListReadingPage.Clear();
            SoundToPlay = SaveBoardMenu.NoSound;
        }

        public void Close()
        {
            Mode = Modes.Closed;
        }

        /// <summary>
        /// MenuManualKey: a tick with the pressed keys as ShopBoardMenu pad bits. The count of the transitions is the game's, never set back after
        /// a reading, so later readings open and the page closes without its wait.
        /// </summary>
        public void Update(int PadBits)
        {
            switch (Mode)
            {
                case Modes.Select:
                    UpdateSelect(PadBits);
                    break;

                case Modes.Opening:
                    CategoryRow = -1;
                    EntryRow = -1;
                    ++TransitionCount;
                    LoadNextPicture();
                    if (AreImagesReady() && TransitionCount > TransitionTicks)
                    {
                        Mode = Modes.SlideIn;
                        TransitionCount = 0;
                    }
                    break;

                case Modes.SlideIn:
                    ++TransitionCount;
                    if (TransitionCount > TransitionTicks)
                    {
                        Mode = Modes.Reading;
                        MakeReadingMessage();
                    }
                    break;

                case Modes.Reading:
                    UpdateReading(PadBits);
                    break;

                case Modes.Closing:
                    ++TransitionCount;
                    if (TransitionCount > TransitionTicks)
                    {
                        Mode = Modes.Closed;
                    }
                    break;
            }

            CategoryHandY = EaseHand(CategoryHandY, CategoryRow);
            EntryHandY = EaseHand(EntryHandY, EntryRow);
            int Distance = -PicturePage * PictureWidth - PictureOffset;
            PictureOffset += Distance / 4;
            if (Math.Abs(Distance) <= PictureSnap)
            {
                PictureOffset = -PicturePage * PictureWidth;
            }
        }

        private static int EaseHand(int HandY, int Row)
        {
            if (Row < 0)
            {
                return 0;
            }

            return (HandY + GaijiFont.ManualStyle.CharHeight * Row) / 2;
        }

        private void UpdateSelect(int PadBits)
        {
            int Step = 0;
            if ((PadBits & ShopBoardMenu.PadUp) != 0)
            {
                --Step;
                SoundToPlay = DungeonSoundNumbers.MenuCursor;
            }

            if ((PadBits & ShopBoardMenu.PadDown) != 0)
            {
                ++Step;
                SoundToPlay = DungeonSoundNumbers.MenuCursor;
            }

            if (Level == CategoryLevel)
            {
                Category = (Category + Step + CategoryCount) % CategoryCount;
                CategoryRow = Category;
                EntryRow = -1;
            }
            else
            {
                Entry = (Entry + Step + GetEntryCount(Category)) % GetEntryCount(Category);
                EntryRow = Entry;
            }

            if ((PadBits & ShopBoardMenu.PadCross) != 0)
            {
                SoundToPlay = DungeonSoundNumbers.MenuConfirm;
                ++Level;
                if (Level == ReadingLevel)
                {
                    StartReading();
                    return;
                }

                EntryRow = 0;
            }
            else if ((PadBits & ShopBoardMenu.PadCircle) != 0)
            {
                SoundToPlay = DungeonSoundNumbers.MenuRefuse;
                if (Level == CategoryLevel)
                {
                    Mode = Modes.Closing;
                    return;
                }

                Level = CategoryLevel;
                Entry = 0;
            }
        }

        private void StartReading()
        {
            Mode = Modes.Opening;
            MessagePage = 0;
            MessageScreen = 0;
            PicturePage = 0;
            PictureOffset = 0;
            ListPicture.Clear();
        }

        /// <summary>
        /// The entry's pictures are read one a tick while the page waits, so that no tick is long.
        /// </summary>
        private void LoadNextPicture()
        {
            if (AreImagesReady())
            {
                return;
            }

            Texture2D NewPicture = null;
            if (Device != null)
            {
                NewPicture = Interface.GetCharacterSheet(Device, PicturePrefix + GetPictureName(Category, Entry, ListPicture.Count), new List<string>());
            }

            ListPicture.Add(NewPicture);
        }

        private bool AreImagesReady()
        {
            return ListPicture.Count >= GetPictureCount(Category, Entry);
        }

        private void UpdateReading(int PadBits)
        {
            if ((PadBits & NextButtons) != 0)
            {
                SoundToPlay = DungeonSoundNumbers.MenuConfirm;
                if (MessageScreen < ListReadingPage.Count - 1)
                {
                    ++MessageScreen;
                    return;
                }

                ++MessagePage;
                if (!IsPictureKept())
                {
                    ++PicturePage;
                }

                if (PicturePage >= GetPictureCount(Category, Entry))
                {
                    StopReading();
                    return;
                }

                MakeReadingMessage();
            }
            else if ((PadBits & PreviousButtons) != 0)
            {
                SoundToPlay = DungeonSoundNumbers.MenuRefuse;
                if (IsPictureKept())
                {
                    --MessagePage;
                    MakeReadingMessage();
                }
                else if (PicturePage > 0)
                {
                    --MessagePage;
                    --PicturePage;
                    MakeReadingMessage();
                }
            }
            else if ((PadBits & ShopBoardMenu.PadCircle) != 0)
            {
                SoundToPlay = DungeonSoundNumbers.MenuRefuse;
                StopReading();
            }
        }

        private void StopReading()
        {
            Level = EntryLevel;
            Mode = Modes.Select;
        }

        /// <summary>
        /// Whether the message now shown stays over the picture of the one before.
        /// </summary>
        private bool IsPictureKept()
        {
            foreach (int[] ActiveMessage in ArrayKeptPicture)
            {
                if (ActiveMessage[0] == Category && ActiveMessage[1] == Entry && ActiveMessage[2] == MessagePage)
                {
                    return true;
                }
            }

            return false;
        }

        private void MakeReadingMessage()
        {
            MessageScreen = 0;
            ListReadingPage = ReadPages(Category * MessagesPerCategory + FirstReadingMessage + (Entry + 1) * MessagesPerEntry + MessagePage);
        }

        /// <summary>
        /// A message as its pages, their lines parted by line breaks and their colour codes written as GaijiFont's marks. A colour goes on until the
        /// next, over the lines and the pages (clut_now).
        /// </summary>
        private List<string> ReadPages(int MessageNumber)
        {
            if (ArrayMessage == null)
            {
                return new List<string>();
            }

            short[] ArrayCode = MonsterScript.ReadMessageCodes(ArrayMessage, 0, MessageNumber);
            if (ArrayCode == null)
            {
                return new List<string>();
            }

            return DungeonEventMessage.GetColoredPages(ArrayCode);
        }

        /// <summary>
        /// MenuManualDraw: the pictures side by side, their arrows, then the windows.
        /// </summary>
        public void Draw(CustomSpriteBatch g)
        {
            if (Mode == Modes.Closed || Mode == Modes.Closing)
            {
                return;
            }

            if (Mode != Modes.Select && AreImagesReady())
            {
                DrawPictures(g);
            }

            if (Mode == Modes.Reading)
            {
                DrawReadingMessage(g);
            }
            else if (Mode == Modes.Select)
            {
                int CategoryAlpha = BrightSkyInterface.FullIntensity;
                if (Level == EntryLevel)
                {
                    CategoryAlpha = DimTextAlpha;
                }

                DrawList(g, CategoryMessage, CategoryTextY, CategoryRow, CategoryHandY, CategoryAlpha);
                if (Level == EntryLevel)
                {
                    DrawList(g, Category * MessagesPerCategory + FirstEntryMessage, EntryTextY, EntryRow, EntryHandY, BrightSkyInterface.FullIntensity);
                }
            }
        }

        private void DrawPictures(CustomSpriteBatch g)
        {
            Color PictureColor = BrightSkyInterface.GetColor(PictureBrightness, PictureBrightness, PictureBrightness, BrightSkyInterface.FullIntensity);
            for (int P = 0; P < ListPicture.Count; ++P)
            {
                int X = PictureOffset + P * PictureWidth;
                if (ListPicture[P] != null && X > -PictureWidth && X < PictureWidth)
                {
                    g.Draw(ListPicture[P], new Rectangle(X, 0, BrightSkyInterface.ScreenWidth, BrightSkyInterface.ScreenHeight),
                        new Rectangle(0, 0, PictureWidth, PictureHeight), PictureColor);
                }
            }

            if (CursorSheet == null)
            {
                return;
            }

            if (PicturePage > 0)
            {
                Interface.DrawSprite(g, CursorSheet, PreviousArrowX, ArrowY, ArrowU, 0, ArrowSize, ArrowSize);
            }

            if (PicturePage < ListPicture.Count - 1)
            {
                Interface.DrawSprite(g, CursorSheet, NextArrowX, ArrowY, ArrowU, ArrowSize, ArrowSize, ArrowSize);
            }
        }

        /// <summary>
        /// A window with the rows to choose from (ClsMes::DrawMesWin with a cursor_row): the hand's row in the window's gold, the others at twice
        /// it, and the hand easing to its row.
        /// </summary>
        private void DrawList(CustomSpriteBatch g, int MessageNumber, int TextY, int Row, int HandY, int Alpha)
        {
            List<string> ListPage = ReadPages(MessageNumber);
            if (ListPage.Count == 0)
            {
                return;
            }

            GaijiTextStyle Style = GaijiFont.ManualStyle;
            DrawMessageWindow(g, ListPage, ListTextX, TextY);
            string[] ArrayLine = ListPage[0].Split('\n');
            for (int L = 0; L < ArrayLine.Length; ++L)
            {
                Interface.DrawText(g, ArrayLine[L], ListTextX, TextY + L * Style.CharHeight, Style, Style.DefaultColor, Alpha, Row >= 0 && L != Row);
            }

            if (Row >= 0)
            {
                Interface.DrawSprite(g, Interface.GaijiSheet, ListTextX - HandShiftX, TextY + HandY - HandShiftY, HandU, HandV, HandSize, HandSize,
                    BrightSkyInterface.GetAlpha(Alpha));
            }
        }

        /// <summary>
        /// The reading window, as wide and high as the largest of its message's pages, centred at the bottom of the screen (MES_POS_BOTTOM). Its
        /// place follows the picture, which the 480 lines of Bright Sky's screen stretch.
        /// </summary>
        private void DrawReadingMessage(CustomSpriteBatch g)
        {
            if (MessageScreen >= ListReadingPage.Count)
            {
                return;
            }

            Point TextSize = GetTextSize(ListReadingPage);
            int WindowWidth = TextSize.X + WindowMarginX * 2;
            int WindowHeight = TextSize.Y + WindowMarginY * 2;
            int WindowX = AreaMargin + AreaWidth / 2 - WindowWidth / 2;
            int WindowY = (AreaMargin + AreaHeight) * BrightSkyInterface.ScreenHeight / PictureHeight - WindowHeight;
            if (WindowHeight < AreaHeight / 3)
            {
                WindowY = (AreaMargin + AreaHeight * 5 / 6) * BrightSkyInterface.ScreenHeight / PictureHeight - WindowHeight / 2;
            }

            DrawMessageWindow(g, ListReadingPage, WindowX + WindowMarginX, WindowY + WindowMarginY);
            Interface.DrawText(g, ListReadingPage[MessageScreen], WindowX + WindowMarginX, WindowY + WindowMarginY, GaijiFont.ManualStyle,
                BrightSkyInterface.FullIntensity);
        }

        private void DrawMessageWindow(CustomSpriteBatch g, List<string> ListPage, int TextX, int TextY)
        {
            Point TextSize = GetTextSize(ListPage);
            Interface.DrawWindow(g, TextX - WindowMarginX, TextY - WindowMarginY, TextSize.X + WindowMarginX * 2, TextSize.Y + WindowMarginY * 2, WindowAlpha);
        }

        /// <summary>
        /// NeedMesWinWH: the widest line and the most lines of a message's pages.
        /// </summary>
        private Point GetTextSize(List<string> ListPage)
        {
            Point TextSize = Point.Zero;
            foreach (string ActivePage in ListPage)
            {
                TextSize.X = Math.Max(TextSize.X, Interface.Font.MeasureWidth(ActivePage, GaijiFont.ManualStyle));
                TextSize.Y = Math.Max(TextSize.Y, ActivePage.Split('\n').Length * GaijiFont.ManualStyle.CharHeight);
            }

            return TextSize;
        }
    }
}
