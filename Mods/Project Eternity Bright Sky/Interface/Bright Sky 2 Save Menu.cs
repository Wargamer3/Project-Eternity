using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The save menu's list of files (CSaveMenuClass, save.cfg): three of the thirteen show at once, each with its time, its place and its chapter. The screen
    /// writes or reads the chosen one when Update asks for it, then tells how it went.
    /// </summary>
    public class BrightSky2SaveMenu
    {
        public enum Modes { Closed, Save, Load, LoadFish }

        public enum MenuResults { None, Closed, Write, Read }

        private enum Steps { FileSelect, Ask, Access, Notice }

        public const int SoundCursor = 0;
        public const int SoundDecide = 1;
        private const int SoundCancel = 5;

        private const int MessageSaveAsk = 3006;
        private const int MessageSaveDone = 3008;
        private const int MessageSaveFailed = 3009;
        private const int MessageOverwriteAsk = 3012;
        private const int MessageLoadFailed = 3014;
        private const int MessageLoadAsk = 3040;
        private const int MessageSaving = 3080;
        private const int MessageLoading = 3081;
        private const int MessageSaveTitle = 3101;
        private const int MessageLoadTitle = 3102;
        private const int MessageUnusedFile = 3111;
        private const int MessageContinue = 3130;
        private const int MessageSaveAdventure = 3131;
        private const int MessageFishAsk = 5033;
        private const int MessageNoFish = 5034;
        private const int ChoiceNo = 1;

        /// <summary>
        /// How long the message of a file being written or read stays before it is done.
        /// </summary>
        private const int AccessFrames = 30;

        private const int ShownFileCount = 3;
        private const int FileDrop = 80;
        private const int ListLeft = 20;
        private const int ListTop = 164;
        private const float SlideRate = 4f;
        private static readonly Rectangle ListClip = new Rectangle(0, 142, 480, 238);

        /// <summary>
        /// The places of a file's texts from its plate.
        /// </summary>
        private const int NumberLeft = 18;
        private const int NumberTop = 18;
        private const int TimeLeft = 22;
        private const int TimeTop = 42;
        private const int PlaceCenter = 0x11A;
        private const int PlaceTop = 11;
        private const int ChapterCenter = PlaceCenter + 13;
        private const int ChapterTop = 42;
        private const int UnusedCenter = PlaceCenter - 4;
        private const int UnusedTop = 24;
        private const int UnderlineLeft = 120;
        private const int UnderlineTop = 34;
        private const int PlateShadow = 3;
        private const int TimeCharacterCount = 6;

        private const int BackSize = 256;
        private const int BarPieceHeight = 10;
        private const int BarLeft = 481;
        private const int BarTop = 140;
        private const int BarInset = 8;
        private const int BarStart = 6;
        private const int BarLength = 250;
        private const int HandLeft = 3;
        private const int HandTop = 168;
        private const int FormShadow = 4;
        private static readonly Point TitlePlace = new Point(0, 70);
        private static readonly Point TitleTextPlace = new Point(256, 93);
        private static readonly Point LabelPlace = new Point(18, 18);
        private static readonly Point LabelTextPlace = new Point(106, 30);

        private static readonly Rectangle BackSource = new Rectangle(256, 256, BackSize, BackSize);
        private static readonly Rectangle TitleSource = new Rectangle(0, 0, 512, 64);
        private static readonly Rectangle LabelSource = new Rectangle(0, 358, 180, 48);
        private static readonly Rectangle PlateSource = new Rectangle(0, 66, 458, 74);
        private static readonly Rectangle UnderlineSource = new Rectangle(0, 140, 330, 6);
        private static readonly Rectangle BarBaseSource = new Rectangle(234, 246, 22, 266);
        private static readonly Rectangle BarTopSource = new Rectangle(226, 482, 8, BarPieceHeight);
        private static readonly Rectangle BarMiddleSource = new Rectangle(226, 492, 8, BarPieceHeight);
        private static readonly Rectangle BarBottomSource = new Rectangle(226, 502, 8, BarPieceHeight);

        private const int FullAlpha = 128;
        private const int TextRed = 0x6B;
        private const int TextGreen = 0x6A;
        private const int TextBlue = 0x68;

        private readonly BrightSky2Interface Interface;
        private readonly MessageWindow Window;
        private readonly ActionCommandWindow Commands;
        private readonly MenuMessageBank Messages;
        private readonly Texture2D Sheet;
        private BrightSky2SaveFile[] ArrayFile;
        private Modes Mode;
        private Steps Step;
        private int Cursor;
        private int FirstShown;
        private float ListPosition;
        private float BarPosition;
        private int CursorTime;
        private int AccessTime;
        private bool IsDone;

        /// <summary>
        /// The system's sounds the update asks for.
        /// </summary>
        public readonly List<int> ListSound;

        /// <summary>
        /// The fish of the file asked for, when it is opened for them.
        /// </summary>
        public readonly List<PartyBagSlot> ListFish;
        private DarkCloud2ItemTable ItemTable;

        public BrightSky2SaveMenu(GraphicsDevice Device, BrightSky2Interface Interface, MessageWindow Window, ActionCommandWindow Commands, MenuMessageBank Messages,
            List<string> ListLoadError)
        {
            this.Interface = Interface;
            this.Window = Window;
            this.Commands = Commands;
            this.Messages = Messages;
            Sheet = BrightSky2Interface.LoadSheet(Device, BrightSky2Content.GetTexturePath(BrightSky2Content.MenuTextureFolder, BrightSky2Content.SaveMenuPictureName),
                ListLoadError);
            ListSound = new List<int>();
            ListFish = new List<PartyBagSlot>();
            ItemTable = null;
            ArrayFile = null;
            Mode = Modes.Closed;
            Step = Steps.FileSelect;
            Cursor = 0;
            FirstShown = 0;
            ListPosition = 0f;
            BarPosition = 0f;
            CursorTime = 0;
            AccessTime = 0;
            IsDone = false;
        }

        public bool IsOpen
        {
            get
            {
                return Mode != Modes.Closed;
            }
        }

        /// <summary>
        /// The file to write or read.
        /// </summary>
        public int Slot
        {
            get
            {
                return Cursor;
            }
        }

        /// <summary>
        /// The menu opens on the file last written.
        /// </summary>
        public void Open(Modes NewMode)
        {
            Mode = NewMode;
            Step = Steps.FileSelect;
            ArrayFile = BrightSky2SaveFile.ReadAll();
            Cursor = Math.Max(0, BrightSky2SaveFile.GetNewestSlot(ArrayFile));
            FirstShown = Math.Min(Math.Max(0, Cursor - 1), BrightSky2SaveFile.FileCount - ShownFileCount);
            ListPosition = GetListGoal();
            BarPosition = GetBarGoal();
            CursorTime = 0;
            ListSound.Clear();
        }

        /// <summary>
        /// SAVE_MENU_MODE_GYORACE_LOAD: a file is only read for its fish.
        /// </summary>
        public void OpenFish(DarkCloud2ItemTable ItemTable)
        {
            this.ItemTable = ItemTable;
            Open(Modes.LoadFish);
        }

        public void Close()
        {
            Mode = Modes.Closed;
            Commands.Close();
        }

        private float GetListGoal()
        {
            return ListTop - FirstShown * FileDrop;
        }

        private static int GetBarHeight()
        {
            return BarLength * ShownFileCount / BrightSky2SaveFile.FileCount;
        }

        private float GetBarGoal()
        {
            return BarStart + (BarLength - GetBarHeight()) * FirstShown / (float)(BrightSky2SaveFile.FileCount - ShownFileCount);
        }

        public MenuResults Update(VillageMenuPad Pad)
        {
            ListSound.Clear();
            ++CursorTime;
            ListPosition += (GetListGoal() - ListPosition) / SlideRate;
            BarPosition += (GetBarGoal() - BarPosition) / SlideRate;
            switch (Step)
            {
                case Steps.FileSelect:
                    return UpdateFileSelect(Pad);

                case Steps.Ask:
                    UpdateAsk(Pad);
                    return MenuResults.None;

                case Steps.Access:
                    ++AccessTime;
                    if (AccessTime < AccessFrames)
                    {
                        return MenuResults.None;
                    }

                    if (Mode == Modes.Save)
                    {
                        return MenuResults.Write;
                    }

                    return MenuResults.Read;

                default:
                    return UpdateNotice(Pad);
            }
        }

        private MenuResults UpdateFileSelect(VillageMenuPad Pad)
        {
            int NewCursor = Math.Min(Math.Max(0, Cursor + Pad.GetLineStep(ShownFileCount)), BrightSky2SaveFile.FileCount - 1);
            if (NewCursor != Cursor)
            {
                Cursor = NewCursor;
                FirstShown = Math.Min(Math.Max(FirstShown, Cursor - ShownFileCount + 1), Cursor);
                ListSound.Add(SoundCursor);
            }

            if (Pad.IsCancelPressed)
            {
                ListSound.Add(SoundCancel);
                Close();
                return MenuResults.Closed;
            }

            if (!Pad.IsConfirmPressed)
            {
                return MenuResults.None;
            }

            if (Mode != Modes.Save && !ArrayFile[Cursor].IsPresent)
            {
                ListSound.Add(SoundCancel);
                return MenuResults.None;
            }

            ListSound.Add(SoundDecide);
            if (Mode == Modes.LoadFish)
            {
                AskFish();
                return MenuResults.None;
            }

            int AskMessage = MessageLoadAsk;
            if (Mode == Modes.Save)
            {
                AskMessage = MessageSaveAsk;
                if (ArrayFile[Cursor].IsPresent)
                {
                    AskMessage = MessageOverwriteAsk;
                }
            }

            Step = Steps.Ask;
            Commands.OpenAsk(ActionCommandWindow.Fill(Messages.GetText(AskMessage), string.Empty, Cursor + 1), ChoiceNo);
            return MenuResults.None;
        }

        /// <summary>
        /// Tells how many fish the file has before it is loaded.
        /// </summary>
        private void AskFish()
        {
            ListFish.Clear();
            ListFish.AddRange(new BrightSky2SavedParty(BrightSky2SaveFile.ReadGameData(Cursor)).GetFish(ItemTable));
            if (ListFish.Count == 0)
            {
                IsDone = false;
                Step = Steps.Notice;
                Commands.OpenNotice(ActionCommandWindow.Fill(Messages.GetText(MessageNoFish), string.Empty, Cursor + 1));
                return;
            }

            Step = Steps.Ask;
            Commands.OpenAsk(ActionCommandWindow.Fill(Messages.GetText(MessageFishAsk), string.Empty, string.Empty, Cursor + 1, ListFish.Count), ChoiceNo);
        }

        private ActionCommandWindow.WindowResults UpdateWindow(VillageMenuPad Pad)
        {
            return Commands.Update(false, false, Pad.IsLeftPressed, Pad.IsRightPressed, Pad.IsConfirmPressed, Pad.IsCancelPressed);
        }

        private void UpdateAsk(VillageMenuPad Pad)
        {
            switch (UpdateWindow(Pad))
            {
                case ActionCommandWindow.WindowResults.Cursor:
                    ListSound.Add(SoundCursor);
                    break;

                case ActionCommandWindow.WindowResults.No:
                    ListSound.Add(SoundCancel);
                    Step = Steps.FileSelect;
                    break;

                case ActionCommandWindow.WindowResults.Yes:
                    int AccessMessage = MessageLoading;
                    if (Mode == Modes.Save)
                    {
                        AccessMessage = MessageSaving;
                    }

                    ListSound.Add(SoundDecide);
                    Step = Steps.Access;
                    AccessTime = 0;
                    Commands.OpenNotice(Messages.GetText(AccessMessage));
                    break;
            }
        }

        /// <summary>
        /// How the writing or the reading the update asked for went.
        /// </summary>
        public void EndAccess(bool IsDone)
        {
            this.IsDone = IsDone;
            int ResultMessage = MessageLoadFailed;
            if (Mode == Modes.Save)
            {
                ResultMessage = MessageSaveFailed;
                if (IsDone)
                {
                    ResultMessage = MessageSaveDone;
                }
            }

            ArrayFile = BrightSky2SaveFile.ReadAll();
            Step = Steps.Notice;
            Commands.OpenNotice(Messages.GetText(ResultMessage));
        }

        private MenuResults UpdateNotice(VillageMenuPad Pad)
        {
            if (UpdateWindow(Pad) != ActionCommandWindow.WindowResults.Closed)
            {
                return MenuResults.None;
            }

            ListSound.Add(SoundDecide);
            Step = Steps.FileSelect;
            if (!IsDone)
            {
                return MenuResults.None;
            }

            Close();
            return MenuResults.Closed;
        }

        /// <summary>
        /// The tiled background alone, which the title's menu shares.
        /// </summary>
        public void DrawBack(CustomSpriteBatch g)
        {
            Interface.BeginMenu(g, false, Rectangle.Empty);
            for (int Y = 0; Y < BrightSky2Interface.MenuHeight; Y += BackSize)
            {
                for (int X = 0; X < BrightSky2Interface.ScreenWidth; X += BackSize)
                {
                    DrawPicture(g, BackSource, X, Y, BackSize, 0);
                }
            }

            g.End();
        }

        public void Draw(CustomSpriteBatch g)
        {
            DrawBack(g);
            Interface.BeginMenu(g, false, ListClip);
            for (int F = 0; F < BrightSky2SaveFile.FileCount; ++F)
            {
                DrawFile(g, ArrayFile[F], (int)Math.Round(ListPosition) + F * FileDrop);
            }

            g.End();
            Interface.BeginMenu(g, false, Rectangle.Empty);
            int TitleMessage = MessageLoadTitle;
            int LabelMessage = MessageContinue;
            if (Mode == Modes.Save)
            {
                TitleMessage = MessageSaveTitle;
                LabelMessage = MessageSaveAdventure;
            }

            DrawPicture(g, TitleSource, TitlePlace.X, TitlePlace.Y, TitleSource.Height, FormShadow);
            DrawPicture(g, LabelSource, LabelPlace.X, LabelPlace.Y, LabelSource.Height, FormShadow);
            DrawCentered(g, Messages.GetText(TitleMessage), TitleTextPlace.X, TitleTextPlace.Y);
            DrawCentered(g, Messages.GetText(LabelMessage), LabelTextPlace.X, LabelTextPlace.Y);
            DrawBar(g);
            if (Step == Steps.FileSelect)
            {
                Window.DrawSelectCursor(g, HandLeft, HandTop + (Cursor - FirstShown) * FileDrop, CursorTime, FullAlpha);
            }

            g.End();
            Commands.Draw(g);
        }

        private void DrawBar(CustomSpriteBatch g)
        {
            DrawPicture(g, BarBaseSource, BarLeft, BarTop, BarBaseSource.Height, FormShadow);
            int Left = BarLeft + BarInset;
            int Top = BarTop + (int)Math.Round(BarPosition);
            int MiddleHeight = GetBarHeight() - BarPieceHeight * 2;
            DrawPicture(g, BarTopSource, Left, Top, BarPieceHeight, 0);
            DrawPicture(g, BarMiddleSource, Left, Top + BarPieceHeight, MiddleHeight, 0);
            DrawPicture(g, BarBottomSource, Left, Top + BarPieceHeight + MiddleHeight, BarPieceHeight, 0);
        }

        private void DrawFile(CustomSpriteBatch g, BrightSky2SaveFile ShownFile, int Top)
        {
            if (Top + PlateSource.Height < ListClip.Top || Top > ListClip.Bottom)
            {
                return;
            }

            DrawPicture(g, PlateSource, ListLeft, Top, PlateSource.Height, PlateShadow);
            string[] ArrayLine = ActionCommandWindow.Fill(Messages.GetText(MessageUnusedFile), string.Empty, ShownFile.Slot + 1).Split('\n');
            DrawText(g, ArrayLine[0], ListLeft + NumberLeft, Top + NumberTop);
            if (!ShownFile.IsPresent)
            {
                DrawCentered(g, ArrayLine[1], ListLeft + UnusedCenter, Top + UnusedTop);
                return;
            }

            DrawPicture(g, UnderlineSource, ListLeft + UnderlineLeft, Top + UnderlineTop, UnderlineSource.Height, 0);
            DrawText(g, ShownFile.GetTimeText().PadLeft(TimeCharacterCount), ListLeft + TimeLeft, Top + TimeTop);
            DrawCentered(g, ShownFile.PlaceName, ListLeft + PlaceCenter, Top + PlaceTop);
            DrawCentered(g, Messages.GetText(ShownFile.GetChapterMessage()), ListLeft + ChapterCenter, Top + ChapterTop);
        }

        private void DrawPicture(CustomSpriteBatch g, Rectangle Source, int X, int Y, int Height, int Shadow)
        {
            if (Sheet == null)
            {
                return;
            }

            if (Shadow > 0)
            {
                g.Draw(Sheet, new Rectangle(X + Shadow, Y + Shadow, Source.Width, Height), Source, BrightSkyInterface.GetColor(0, 0, 0, FullAlpha / 3));
            }

            g.Draw(Sheet, new Rectangle(X, Y, Source.Width, Height), Source, Color.White);
        }

        private void DrawText(CustomSpriteBatch g, string Text, int X, int Y)
        {
            Interface.Font.DrawText(g, Text, X, Y, TextRed, TextGreen, TextBlue, FullAlpha);
        }

        private void DrawCentered(CustomSpriteBatch g, string Text, int CenterX, int Y)
        {
            DrawText(g, Text, CenterX - Interface.Font.GetTextWidth(Text) / 2, Y);
        }
    }
}
