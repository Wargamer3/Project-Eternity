using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Max's inventions (CMenuInvent, invent.cfg): the cards of those he made up, which are made there from the bag's materials, and the board where three
    /// ideas, photos or lines of the idea book, are put together for a new one. The photo menu opened from the camera is the same board with the photographer's
    /// record beside it.
    /// </summary>
    public class InventionMenu
    {
        public enum MenuResults { None, Closed, Invented }

        private enum Pages { Cards, Photos, BookArrow, BookButton, BookTab, BookList, AlbumButton, Album }

        private enum Steps
        {
            Closed, Browse, Commands, Zoom, AskPhoto, Notice, AskWrite, Writing, Written, AskErase, AskInvent, Thinking, Result, ResultNotice, Make, Making, Closing
        }

        /// <summary>
        /// The commands on a photo (INVENT_CMD), by their number in the command window's list.
        /// </summary>
        private const int CommandEnlarge = 400;
        private const int CommandDelete = 401;
        private const int CommandToAlbum = 402;
        private const int CommandToBoard = 403;
        private const int CommandDeleteUseless = 404;
        private const int CommandPick = 405;
        private const int CommandDeleteAll = 406;
        private static readonly int[] ArrayThinkCommand = { CommandPick, CommandEnlarge, CommandDelete, CommandDeleteUseless, CommandDeleteAll };
        private static readonly int[] ArrayBoardCommand = { CommandEnlarge, CommandDelete, CommandToAlbum, CommandDeleteUseless, CommandDeleteAll };
        private static readonly int[] ArrayAlbumCommand = { CommandEnlarge, CommandDelete, CommandToBoard, CommandDeleteUseless, CommandDeleteAll };

        private const int SoundCursor = 0;
        private const int SoundDecide = 1;
        private const int SoundWindow = 2;
        private const int SoundCancel = 5;
        private const int SoundPick = 12;
        private const int SoundErase = 13;
        private const int SoundWrite = 0x20;
        private const int SoundWritten = 0x21;

        private const int MessageAskInvent = 604;
        private const int MessageInvented = 607;
        private const int MessageFailed = 608;
        private const int MessageMakeTitle = 609;
        private const int MessageLacking = 610;
        private const int MessageMade = 611;
        private const int MessageClose = 613;
        private const int MessageKnown = 614;
        private const int MessageNoRoom = 616;
        private const int MessageCards = 617;
        private const int MessagePickMore = 618;
        private const int MessageInventHelp = 619;
        private const int MessageAskWrite = 621;
        private const int MessageWritten = 622;
        private const int MessageNothingNew = 623;
        private const int MessageAskErase = 624;
        private const int MessageErased = 625;
        private const int MessageMaximum = 626;
        private const int MessageAskDelete = 650;
        private const int MessageDeleted = 651;
        private const int MessageAskDeleteUseless = 652;
        private const int MessageDeletedUseless = 653;
        private const int MessageAskDeleteAll = 654;
        private const int MessageDeletedAll = 655;
        private const int MessageAskToBoard = 656;
        private const int MessageAskToAlbum = 672;
        private const int MessageAskDeleteUselessAlbum = 680;
        private const int MessageDeletedUselessAlbum = 681;
        private const int MessageAskDeleteAllAlbum = 682;
        private const int MessageDeletedAllAlbum = 683;
        private const int MessageRecord = 700;

        /// <summary>
        /// The forms and parts of invent.cfg.
        /// </summary>
        private const string BoardFormName = "ネタ板";
        private const string BookFormName = "ネタ帳";
        private const string BalloonFormName = "吹出し0";
        private const string LightBalloonFormName = "吹出し1";
        private const string DarkBalloonFormName = "吹出し2";
        private const string AlbumButtonFormName = "Album_sw";
        private const string AlbumFormName = "Album_Big";
        private const string RecordFormName = "recbrd";
        private const string CardFormName = "カードリスト";
        private const string BackFormName = "inv_bg";
        private const string TitleFormName = "写真の確認タイトル";
        private static readonly string[] ArrayNameFormName = { "neta0name", "neta1name", "neta2name" };
        private static readonly string[] ArraySlidingForm = { BoardFormName, BookFormName, BalloonFormName, CardFormName, "neta0name", "neta1name", "neta2name" };
        private const string InAction = "中へ";
        private const string OutAction = "外へ";
        private const string EndAction = "終了";
        private const string CloseAction = "惜しい";
        private const string BalloonStandAction = "0";
        private const string BalloonThinkAction = "1";
        private const string BalloonCloseAction = "2";
        private const string PhotoTitlePart = "pictTitle";
        private const string IdeaTitlePart = "title";
        private const string ArrowPart = "↑";
        private const string ArrowBasePart = "ネタ帳矢印基本";
        private const string BookPlacePart = "ネタ帳位置";
        private const string BookTabPart = "コルク";
        private const string PhotoCountPart = "nownum";
        private const string PhotoLimitPart = "maxnum";
        private const string BoardNamePart = "msgbrd";
        private const string AlbumNamePart = "msgpos";
        private const string AlbumCursorPart = "cur";
        private const string AlbumButtonHandPart = "cur5";
        private const string BalloonMiddlePart = "o";
        private const string IdeaNamePart = "msg";
        private const string LightPicture = "光雲";
        private const string AlbumFirstPhotoPart = "cur0";
        private static readonly string[] ArrayBoardBarPart = { "bar0", "bar1", "bar2" };
        private static readonly string[] ArrayAlbumBarPart = { "c0", "c1", "c2" };
        private static readonly string[] ArraySheetName = { BrightSky2Content.InventionPictureName, BrightSky2Content.InventionSecondPictureName,
            BrightSky2Content.InventionBackPictureName, BrightSky2Content.InventionCloudPictureName, BrightSky2Content.InventionLightCloudPictureName, "item0",
            VillageMenuBoards.MaterialSheetName };

        private const int BoardShownRows = 3;
        private const int BoardColumnWidth = 88;
        private static readonly Vector2 BoardFirstPhoto = new Vector2(8f, 110f);
        private const int BoardClipTop = 112;
        private const int BoardClipHeight = 163;
        private const int BoardBarLeft = 189;
        private const int BoardBarTop = 112;
        private const int BoardBarReach = 141;
        private const int BoardBarMiddleHeight = 23;
        private const int AlbumShownRows = 5;
        private const int AlbumColumnWidth = 80;
        private const int AlbumClipTop = 8;
        private const int AlbumClipHeight = 268;
        private const int AlbumBarLeft = 212;
        private const int AlbumBarTop = 22;
        private const int AlbumBarReach = 202;
        private const int AlbumBarMiddleHeight = 38;
        private const int BarEndHeight = 6;
        private const int BarWidth = 8;
        private const int ArrowFrames = 60;
        private const float ArrowReach = 6f;

        private const float FadeStep = 1f / 16f;
        private const int CloseFrames = 24;
        private const int ThinkFrames = 0x7C;
        private const int SuccessVoiceFrame = 240;
        private const int FailureVoiceFrame = 120;
        private const int SuccessMessageFrame = 140;
        private const int FailureMessageFrame = 105;
        private const int SuccessEndFrame = 280;
        private const int FailureEndFrame = 210;
        private static readonly int[] ArraySuccessVoice = { 8500190, 8500180 };
        private const int FailureVoice = 8500200;
        private const int MakeFrames = 0x70;
        private const int WriteFrames = 60;
        private const float WriteAcrossRate = 26f;
        private const float WriteUpRate = 12f;
        private const float WriteDistance = 14f;
        private const float WriteFadeStep = 5f / 128f;
        private const float ZoomStep = 0.025f;
        private const int MakeBoardTop = 40;
        private const int CursorYes = 0;
        private const int CursorNo = 1;
        private const int EnergyPackItem = 0xA5;
        private const int EnergyPackFlag = 13;
        private const int LureRodFlag = 0x30;
        private const int HiddenNameShare = 4;
        private const int BlinkFrames = 60;
        private static readonly Color PickNameColor = new Color(TextRed, TextGreen, TextBlue);
        private static readonly Color MissingDarkColor = new Color(0x30, 0x30, 0x30);
        private static readonly Color MissingRedColor = new Color(0x7F, 0x22, 0x22);
        private const int FullAlpha = 128;
        private const string SelectKeyName = "S";
        private const string GaijiSheetName = "gaiji";
        private const int DescriptionMessageBase = 10000;
        private const int TextMargin = 16;
        private const int TextRed = 0x6B;
        private const int TextGreen = 0x6A;
        private const int TextBlue = 0x68;
        private const int NameDrop = 5;
        private const int HandLeft = -40;
        private const int HandDrop = 10;
        private const int BookHiddenLeft = -200;
        private const int RecordFirstValue = 4;

        /// <summary>
        /// The width of each number of the record, in digits.
        /// </summary>
        private static readonly int[] ArrayRecordDigits = { 5, 5, 5, 3, 4 };
        private const float LightSway = 0.1f;
        private const float LightFadeStep = 0.04f;
        private const int LightSwayFrames = 60;
        private static readonly Vector2 HelpPlace = new Vector2(336f, 14f);
        private static readonly Vector2 CardTextPlace = new Vector2(40f, 316f);

        private readonly GraphicsDevice Device;
        private readonly BrightSky2Interface Interface;
        private readonly MessageWindow Window;
        private readonly ActionCommandWindow Commands;
        private readonly MenuMessageBank Messages;
        private readonly ActionItemMenu Board;
        private readonly DarkCloud2PartyGoods Party;
        private readonly PartyBag Bag;
        private readonly DarkCloud2ItemTable ItemTable;
        private readonly PhotoRecord Record;
        private readonly InventionTables Tables;
        private readonly PhotoNames Names;
        private readonly MenuLayout Layout;
        private readonly MenuFormPainter Painter;
        private readonly PhotoPainter Photos;
        private readonly VillageMenuBoards MaterialBoards;
        private readonly InventionCards Cards;
        private readonly IdeaBookPage Book;
        private readonly InventionCircle Circle;
        private readonly PhotoBoard CarriedPhotos;
        private readonly PhotoBoard AlbumPhotos;
        private readonly InventionBack Back;
        private readonly List<InventionPick> ListWritten;
        private readonly Dictionary<string, Vector2> DicFormPosition;
        private readonly Dictionary<string, string> DicFormGoal;
        private readonly Random Randomizer;

        private Pages Page;
        private Steps Step;
        private int StepFrames;
        private int UpdateCount;
        private bool HasAlbum;
        private bool IsAlbumOpen;
        private float Opacity;
        private float WrittenOpacity;
        private float ZoomScale;
        private Photo ZoomedPhoto;
        private int PhotoCommand;
        private int SortMode;
        private int MadeItem;
        private int MakeCount;
        private int MaximumCount;
        private int MakeCursor;
        private InventionRecipe Invention;
        private CharacterModel InventedModel;
        private int CloseIdea;
        private int MissingPick;

        /// <summary>
        /// Max, given by the screen before the menu opens.
        /// </summary>
        public InventionStage Stage;

        /// <summary>
        /// The menu was opened from the camera: only the photos.
        /// </summary>
        public bool IsPhotoMenu;

        /// <summary>
        /// The system's sounds the update asks for.
        /// </summary>
        public readonly List<int> ListSound;

        public InventionMenu(GraphicsDevice Device, BrightSky2Interface Interface, MessageWindow Window, ActionCommandWindow Commands, MenuMessageBank Messages,
            ActionItemMenu Board, DarkCloud2PartyGoods Party, PartyBag Bag, DarkCloud2ItemTable ItemTable, PhotoRecord Record, InventionTables Tables, PhotoNames Names,
            List<string> ListLoadError)
        {
            this.Device = Device;
            this.Interface = Interface;
            this.Window = Window;
            this.Commands = Commands;
            this.Messages = Messages;
            this.Board = Board;
            this.Party = Party;
            this.Bag = Bag;
            this.ItemTable = ItemTable;
            this.Record = Record;
            this.Tables = Tables;
            this.Names = Names;
            Layout = new MenuLayout();
            string MenuPath = BrightSky2Content.DataPath + BrightSky2Content.MenuDataFolder;
            string[] ArrayScriptName = { BrightSky2Content.CommonMenuScriptName, BrightSky2Content.InventionMenuScriptName };
            foreach (string ScriptName in ArrayScriptName)
            {
                if (File.Exists(MenuPath + ScriptName))
                {
                    Layout.AddScript(System.Text.CodePagesEncodingProvider.Instance.GetEncoding(932).GetString(File.ReadAllBytes(MenuPath + ScriptName)));
                }
                else
                {
                    ListLoadError.Add("Missing " + MenuPath + ScriptName);
                }
            }

            Painter = new MenuFormPainter(Interface, Layout);
            foreach (string SheetName in ArraySheetName)
            {
                Painter.AddSheet(SheetName, BrightSky2Interface.LoadSheet(Device, BrightSky2Content.GetTexturePath(BrightSky2Content.MenuTextureFolder, SheetName),
                    ListLoadError));
            }

            Photos = new PhotoPainter(Device, Interface, Painter, BrightSky2Interface.LoadSheet(Device,
                BrightSky2Content.GetTexturePath(BrightSky2Content.InterfaceTextureFolder, GaijiSheetName), ListLoadError));
            MaterialBoards = new VillageMenuBoards(Interface, Painter);
            Cards = new InventionCards(Interface, Painter, Record, ItemTable);
            Book = new IdeaBookPage(Interface, Painter, Photos, Tables);
            Circle = new InventionCircle();
            CarriedPhotos = new PhotoBoard(Record.ArrayPhoto, BoardShownRows, BoardColumnWidth);
            AlbumPhotos = new PhotoBoard(Record.ArrayAlbum, AlbumShownRows, AlbumColumnWidth);
            Back = new InventionBack(Interface);
            ListWritten = new List<InventionPick>();
            DicFormPosition = new Dictionary<string, Vector2>();
            DicFormGoal = new Dictionary<string, string>();
            Randomizer = new Random();
            ListSound = new List<int>();
            Stage = null;
            IsPhotoMenu = false;
            Page = Pages.Cards;
            Step = Steps.Closed;
            StepFrames = 0;
            UpdateCount = 0;
            HasAlbum = false;
            IsAlbumOpen = false;
            Opacity = 0f;
            WrittenOpacity = 0f;
            ZoomScale = PhotoPainter.BoardScale;
            ZoomedPhoto = null;
            PhotoCommand = CommandEnlarge;
            SortMode = 0;
            MadeItem = 0;
            MakeCount = 1;
            MaximumCount = 1;
            MakeCursor = CursorNo;
            Invention = null;
            InventedModel = null;
            CloseIdea = Photo.NoSubject;
            MissingPick = Photo.NoSubject;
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
        /// The item of the invention the ideas just led to.
        /// </summary>
        public int InventedItem
        {
            get
            {
                return Invention.ItemNumber;
            }
        }

        /// <summary>
        /// The model of the invention, given while Max thinks.
        /// </summary>
        public void SetInventedModel(CharacterModel NewInventedModel)
        {
            InventedModel = NewInventedModel;
        }

        public void Open(bool IsPhotoMenu)
        {
            this.IsPhotoMenu = IsPhotoMenu;
            HasAlbum = Party.GetCount(DarkCloud2ItemTable.ItemPhotoAlbum) > 0;
            IsAlbumOpen = false;
            ListSound.Clear();
            Circle.Clear();
            CarriedPhotos.Reset();
            AlbumPhotos.Reset();
            Back.Clear();
            Opacity = 0f;
            foreach (string FormName in ArraySlidingForm)
            {
                DicFormPosition[FormName] = Layout.GetForm(FormName).StartPosition;
            }

            SetForms(OutAction);
            DicFormPosition[BoardFormName] = GetGoalPosition(BoardFormName, InAction);
            DicFormGoal[BalloonFormName] = BalloonStandAction;
            DicFormGoal[CardFormName] = InAction;
            Board.OpenShop();
            Stage.ShowItem(null, null);
            Step = Steps.Browse;
            StepFrames = 0;
            if (IsPhotoMenu)
            {
                Page = Pages.Photos;
                Stage.SetPose(InventionStage.Poses.Camera, HasAlbum);
            }
            else
            {
                Page = Pages.Cards;
                Stage.SetPose(InventionStage.Poses.Stand, HasAlbum);
            }
        }

        /// <summary>
        /// The names out, the board in.
        /// </summary>
        private void SetForms(string NameAction)
        {
            DicFormGoal[BoardFormName] = InAction;
            DicFormGoal[BookFormName] = OutAction;
            foreach (string FormName in ArrayNameFormName)
            {
                DicFormGoal[FormName] = NameAction;
            }
        }

        private Vector2 GetGoalPosition(string FormName, string ActionName)
        {
            Vector4 Action = Layout.GetForm(FormName).DicActionByName[ActionName];
            return new Vector2(Action.X, Action.Y);
        }

        private void SetStep(Steps NewStep)
        {
            Step = NewStep;
            StepFrames = 0;
        }

        private bool IsOnCards()
        {
            return Page == Pages.Cards;
        }

        private bool IsOnBook()
        {
            return Page == Pages.BookTab || Page == Pages.BookList;
        }

        private Vector2 GetPartPlace(string FormName, string PartName)
        {
            Vector2 FormPosition;
            if (!DicFormPosition.TryGetValue(FormName, out FormPosition))
            {
                FormPosition = Layout.GetForm(FormName).StartPosition;
            }

            return FormPosition + Painter.GetPartPlace(Layout.GetForm(FormName).GetPart(PartName));
        }

        private Vector2 GetFirstAlbumPhoto()
        {
            return GetPartPlace(AlbumFormName, AlbumFirstPhotoPart) - new Vector2(2f, 2f);
        }

        /// <summary>
        /// A tick of Max's motion.
        /// </summary>
        public void StepStage(ActionSounds Sounds)
        {
            Stage.StepCharacter(Sounds);
        }

        /// <summary>
        /// One frame of the menu.
        /// </summary>
        public MenuResults Update(VillageMenuPad Pad, ActionSounds Sounds)
        {
            ListSound.Clear();
            ++UpdateCount;
            ++StepFrames;
            StepForms();
            switch (Step)
            {
                case Steps.Browse:
                    UpdatePage(Pad);
                    break;

                case Steps.Commands:
                    UpdateCommands(Pad);
                    break;

                case Steps.Zoom:
                    UpdateZoom(Pad);
                    break;

                case Steps.AskPhoto:
                    UpdatePhotoAsk(Pad);
                    break;

                case Steps.Notice:
                    if (UpdateWindow(Pad) == ActionCommandWindow.WindowResults.Closed)
                    {
                        ListSound.Add(SoundDecide);
                        SetStep(Steps.Browse);
                    }
                    break;

                case Steps.AskWrite:
                case Steps.Writing:
                case Steps.Written:
                case Steps.AskErase:
                    UpdateWriting(Pad);
                    break;

                case Steps.AskInvent:
                    return UpdateInventAsk(Pad, Sounds);

                case Steps.Thinking:
                    if (StepFrames >= ThinkFrames)
                    {
                        ShowResult(Sounds);
                    }
                    break;

                case Steps.Result:
                    UpdateResult(Sounds);
                    break;

                case Steps.ResultNotice:
                    if (UpdateWindow(Pad) == ActionCommandWindow.WindowResults.Closed)
                    {
                        LeaveResult();
                    }
                    break;

                case Steps.Make:
                    UpdateMake(Pad, Sounds);
                    break;

                case Steps.Making:
                    if (StepFrames >= MakeFrames)
                    {
                        Party.GiveItem(MadeItem, MakeCount);
                        OpenNotice(ActionCommandWindow.Fill(Messages.GetText(MessageMade), ItemTable.GetName(MadeItem), MakeCount));
                    }
                    break;

                case Steps.Closing:
                    if (StepFrames >= CloseFrames)
                    {
                        Step = Steps.Closed;
                        return MenuResults.Closed;
                    }
                    break;
            }

            return MenuResults.None;
        }

        private void StepForms()
        {
            float GoalOpacity = 1f;
            if (Step == Steps.Closing)
            {
                GoalOpacity = 0f;
            }

            Opacity = MathHelper.Clamp(Opacity + Math.Sign(GoalOpacity - Opacity) * FadeStep, 0f, 1f);
            foreach (string FormName in ArraySlidingForm)
            {
                Vector4 Action = Layout.GetForm(FormName).DicActionByName[DicFormGoal[FormName]];
                Vector2 Position = DicFormPosition[FormName];
                Position.X += (Action.X - Position.X) / Action.Z;
                Position.Y += (Action.Y - Position.Y) / Action.W;
                DicFormPosition[FormName] = Position;
            }

            Painter.SwayFrames = UpdateCount;
            Photos.Step();
            Cards.Step();
            Book.Step();
            CarriedPhotos.Step();
            AlbumPhotos.Step();
            Circle.Step(GetPartPlace(BalloonFormName, BalloonMiddlePart), Step == Steps.Thinking);
            Back.Step();
            Stage.StepFrame();
            Board.StepBoard(Bag.WeaponCount + ActionItemMenu.GetBoardItems(Bag).Count);
            if (Step == Steps.Zoom)
            {
                ZoomScale = Math.Min(PhotoPainter.LargeScale, ZoomScale + ZoomStep);
            }
            else if (ZoomedPhoto != null)
            {
                ZoomScale -= ZoomStep;
                if (ZoomScale <= PhotoPainter.BoardScale)
                {
                    ZoomScale = PhotoPainter.BoardScale;
                    ZoomedPhoto = null;
                }
            }
        }

        private ActionCommandWindow.WindowResults UpdateWindow(VillageMenuPad Pad)
        {
            ActionCommandWindow.WindowResults Result = Commands.Update(Pad.IsUpPressed, Pad.IsDownPressed, Pad.IsLeftPressed, Pad.IsRightPressed, Pad.IsConfirmPressed,
                Pad.IsCancelPressed);
            if (Result == ActionCommandWindow.WindowResults.Cursor)
            {
                ListSound.Add(SoundCursor);
            }

            return Result;
        }

        private void OpenNotice(string Text)
        {
            Commands.OpenNotice(Text);
            SetStep(Steps.Notice);
        }

        private void GoToPage(Pages NewPage)
        {
            Page = NewPage;
            ListSound.Add(SoundCursor);
        }

        private void UpdatePage(VillageMenuPad Pad)
        {
            switch (Page)
            {
                case Pages.Cards:
                    UpdateCards(Pad);
                    break;

                case Pages.Photos:
                    UpdateCarriedPhotos(Pad);
                    break;

                case Pages.Album:
                    UpdateAlbum(Pad);
                    break;

                case Pages.AlbumButton:
                    if (Pad.IsLeftPressed)
                    {
                        GoToPage(Pages.Photos);
                    }
                    else if (Pad.IsConfirmPressed)
                    {
                        OpenAlbum();
                    }
                    else if (Pad.IsCancelPressed)
                    {
                        LeaveIdeas();
                    }
                    break;

                case Pages.BookArrow:
                    if (Pad.IsUpPressed)
                    {
                        GoToPage(Pages.BookButton);
                    }
                    else if (Pad.IsDownPressed)
                    {
                        GoToPage(Pages.Photos);
                    }
                    else if (Pad.IsConfirmPressed)
                    {
                        AskWriting();
                    }
                    else if (Pad.IsCancelPressed)
                    {
                        LeaveIdeas();
                    }
                    break;

                case Pages.BookButton:
                    if (Pad.IsDownPressed)
                    {
                        GoToPage(Pages.BookArrow);
                    }
                    else if (Pad.IsConfirmPressed)
                    {
                        OpenBook();
                    }
                    else if (Pad.IsCancelPressed)
                    {
                        LeaveIdeas();
                    }
                    break;

                case Pages.BookTab:
                    if (Pad.IsDownPressed)
                    {
                        GoToPage(Pages.BookList);
                    }
                    else if (Pad.IsConfirmPressed || Pad.IsCancelPressed)
                    {
                        CloseBook();
                    }
                    break;

                case Pages.BookList:
                    UpdateBook(Pad);
                    break;
            }
        }

        private void UpdateCards(VillageMenuPad Pad)
        {
            int OldCursor = Cards.Cursor;
            Cards.Move(Pad);
            if (Cards.Cursor != OldCursor)
            {
                ListSound.Add(SoundCursor);
            }

            if (Pad.IsConfirmPressed || Pad.IsSquarePressed)
            {
                ListSound.Add(SoundDecide);
                if (Cards.SelectedInvention == 0)
                {
                    Page = Pages.Photos;
                    SetForms(InAction);
                }
                else
                {
                    OpenMake(Cards.SelectedInvention);
                }
            }
            else if (Pad.IsCancelPressed)
            {
                DicFormGoal[CardFormName] = EndAction;
                StartClosing();
            }
        }

        private void StartClosing()
        {
            ListSound.Add(SoundCancel);
            SetStep(Steps.Closing);
        }

        private void UpdateCarriedPhotos(VillageMenuPad Pad)
        {
            switch (CarriedPhotos.Move(Pad))
            {
                case PhotoBoard.MoveResults.Moved:
                    ListSound.Add(SoundCursor);
                    break;

                case PhotoBoard.MoveResults.OutUp:
                    if (!IsAlbumOpen)
                    {
                        GoToPage(Pages.BookArrow);
                    }
                    break;

                case PhotoBoard.MoveResults.OutRight:
                    if (IsAlbumOpen)
                    {
                        AlbumPhotos.Cursor = (AlbumPhotos.TopRow + CarriedPhotos.Cursor / PhotoBoard.ColumnCount - CarriedPhotos.TopRow) * PhotoBoard.ColumnCount;
                        GoToPage(Pages.Album);
                    }
                    else if (HasAlbum)
                    {
                        GoToPage(Pages.AlbumButton);
                    }
                    break;
            }

            if (Pad.IsConfirmPressed)
            {
                OpenPhotoCommands(CarriedPhotos.Selected);
            }
            else if (Pad.IsSquarePressed && !IsPhotoMenu && !IsAlbumOpen)
            {
                if (Circle.IsFull)
                {
                    AskInvent();
                }
                else
                {
                    PickPhoto();
                }
            }
            else if (Pad.IsPageDownPressed)
            {
                SortPhotos(CarriedPhotos.ArraySlot);
            }
            else if (Pad.IsCancelPressed)
            {
                LeaveIdeas();
            }
        }

        private void UpdateAlbum(VillageMenuPad Pad)
        {
            PhotoBoard.MoveResults Result = AlbumPhotos.Move(Pad);
            if (Result == PhotoBoard.MoveResults.Moved)
            {
                ListSound.Add(SoundCursor);
            }
            else if (Result == PhotoBoard.MoveResults.OutLeft)
            {
                int Row = Math.Min(BoardShownRows - 1, AlbumPhotos.Cursor / PhotoBoard.ColumnCount - AlbumPhotos.TopRow);
                CarriedPhotos.Cursor = (CarriedPhotos.TopRow + Row) * PhotoBoard.ColumnCount + 1;
                GoToPage(Pages.Photos);
            }

            if (Pad.IsConfirmPressed)
            {
                OpenPhotoCommands(AlbumPhotos.Selected);
            }
            else if (Pad.IsPageDownPressed)
            {
                SortPhotos(AlbumPhotos.ArraySlot);
            }
            else if (Pad.IsCancelPressed)
            {
                LeaveIdeas();
            }
        }

        private void OpenAlbum()
        {
            ListSound.Add(SoundDecide);
            Circle.Clear();
            RefreshThought();
            IsAlbumOpen = true;
            SetForms(OutAction);
            Page = Pages.Album;
        }

        /// <summary>
        /// Cancel on the board: the last idea of the balloon goes back, or the album closes, or the menu goes back to the cards.
        /// </summary>
        private void LeaveIdeas()
        {
            if (Circle.TakeBack())
            {
                ListSound.Add(SoundCancel);
                RefreshThought();
            }
            else if (IsAlbumOpen)
            {
                ListSound.Add(SoundCancel);
                IsAlbumOpen = false;
                Page = Pages.Photos;
                if (!IsPhotoMenu)
                {
                    SetForms(InAction);
                }
            }
            else if (IsPhotoMenu)
            {
                StartClosing();
            }
            else
            {
                ListSound.Add(SoundCancel);
                SetForms(OutAction);
                Page = Pages.Cards;
            }
        }

        private void RefreshThought()
        {
            if (IsPhotoMenu)
            {
                return;
            }

            if (Circle.ListPick.Count > 0)
            {
                Stage.SetPose(InventionStage.Poses.Idea, HasAlbum);
            }
            else
            {
                Stage.SetPose(InventionStage.Poses.Stand, HasAlbum);
            }
        }

        private void PickPhoto()
        {
            Photo PickedPhoto = CarriedPhotos.Selected;
            if (PickedPhoto == null || Circle.IsFull || Circle.HasPhoto(PickedPhoto))
            {
                ListSound.Add(SoundCancel);
                return;
            }

            PickedPhoto.IsNew = false;
            Vector2 Home = CarriedPhotos.GetCursorPlace(DicFormPosition[BoardFormName] + BoardFirstPhoto);
            Pick(new InventionPick(PickedPhoto, PickedPhoto.Subject.IdeaNumber, Names.GetName(PickedPhoto), Home));
        }

        private void Pick(InventionPick NewPick)
        {
            Circle.Add(NewPick);
            ListSound.Add(SoundPick);
            if (Circle.ListPick.Count == 1)
            {
                RefreshThought();
            }
        }

        /// <summary>
        /// The boards in another order each time: by idea, place, person then monster.
        /// </summary>
        private void SortPhotos(Photo[] ArraySlot)
        {
            if (Circle.ListPick.Count > 0)
            {
                ListSound.Add(SoundCancel);
                return;
            }

            ListSound.Add(SoundDecide);
            PhotoRecord.SubjectKinds SubjectKind = PhotoRecord.SubjectKinds.Idea;
            if (SortMode == 2)
            {
                SubjectKind = PhotoRecord.SubjectKinds.Person;
            }
            else if (SortMode == 3)
            {
                SubjectKind = PhotoRecord.SubjectKinds.Monster;
            }

            PhotoRecord.Sort(ArraySlot, SubjectKind, SortMode == 1);
            SortMode = (SortMode + 1) % 4;
        }

        private void OpenBook()
        {
            ListSound.Add(SoundDecide);
            Book.Refresh(Record);
            DicFormGoal[BookFormName] = InAction;
            DicFormGoal[BoardFormName] = OutAction;
            Page = Pages.BookTab;
        }

        private void CloseBook()
        {
            ListSound.Add(SoundDecide);
            DicFormGoal[BookFormName] = OutAction;
            DicFormGoal[BoardFormName] = InAction;
            Page = Pages.BookButton;
        }

        private void UpdateBook(VillageMenuPad Pad)
        {
            int OldCursor = Book.Cursor;
            if (!Book.Move(Pad))
            {
                GoToPage(Pages.BookTab);
                return;
            }

            if (Book.Cursor != OldCursor)
            {
                ListSound.Add(SoundCursor);
            }

            if (Pad.IsSquarePressed && Circle.IsFull)
            {
                AskInvent();
            }
            else if (Pad.IsConfirmPressed || Pad.IsSquarePressed)
            {
                PhotoIdea PickedIdea = Book.Selected;
                if (IsPhotoMenu || PickedIdea == null || Circle.IsFull || Circle.HasBookIdea(PickedIdea.Number))
                {
                    ListSound.Add(SoundCancel);
                    return;
                }

                Vector2 Home = Book.GetCursorPlace(DicFormPosition[BookFormName]) + new Vector2(BoardColumnWidth * 2f, 0f);
                Pick(new InventionPick(null, PickedIdea.Number, PickedIdea.Name, Home));
            }
            else if (Pad.IsCancelPressed)
            {
                if (Circle.TakeBack())
                {
                    ListSound.Add(SoundCancel);
                    RefreshThought();
                }
                else
                {
                    CloseBook();
                }
            }
        }

        /// <summary>
        /// BootExtendCommand.
        /// </summary>
        private void OpenPhotoCommands(Photo SelectedPhoto)
        {
            if (SelectedPhoto == null || Circle.HasPhoto(SelectedPhoto))
            {
                ListSound.Add(SoundCancel);
                return;
            }

            SelectedPhoto.IsNew = false;
            int[] ArrayCommand = ArrayThinkCommand;
            if (Page == Pages.Album)
            {
                ArrayCommand = ArrayAlbumCommand;
            }
            else if (IsPhotoMenu || IsAlbumOpen)
            {
                ArrayCommand = ArrayBoardCommand;
            }

            List<DarkCloud2ItemCommand> ListCommand = new List<DarkCloud2ItemCommand>();
            foreach (int ActiveCommand in ArrayCommand)
            {
                if (ActiveCommand == CommandToAlbum && !HasAlbum)
                {
                    continue;
                }

                DarkCloud2ItemCommand NewCommand = new DarkCloud2ItemCommand(ActiveCommand);
                NewCommand.IsGrey = !IsAllowed(ActiveCommand);
                ListCommand.Add(NewCommand);
            }

            ListSound.Add(SoundWindow);
            Vector2 CursorPlace = GetCursorPlace();
            Commands.OpenCommands(ListCommand, (int)CursorPlace.X, (int)CursorPlace.Y);
            SetStep(Steps.Commands);
        }

        private bool IsAllowed(int Command)
        {
            switch (Command)
            {
                case CommandPick:
                    return !Circle.IsFull;

                case CommandToAlbum:
                    return PhotoRecord.GetFreeSlot(Record.ArrayAlbum) != PhotoRecord.NoSlot;

                case CommandToBoard:
                    return PhotoRecord.GetFreeSlot(Record.ArrayPhoto) != PhotoRecord.NoSlot;

                case CommandDeleteAll:
                case CommandDeleteUseless:
                    return Circle.ListPick.Count == 0;

                default:
                    return true;
            }
        }

        private PhotoBoard GetActiveBoard()
        {
            if (Page == Pages.Album)
            {
                return AlbumPhotos;
            }

            return CarriedPhotos;
        }

        private void UpdateCommands(VillageMenuPad Pad)
        {
            switch (UpdateWindow(Pad))
            {
                case ActionCommandWindow.WindowResults.Chosen:
                    StartCommand(Commands.Chosen.Number);
                    break;

                case ActionCommandWindow.WindowResults.Refused:
                    ListSound.Add(SoundCancel);
                    break;

                case ActionCommandWindow.WindowResults.Cancelled:
                    ListSound.Add(SoundCancel);
                    SetStep(Steps.Browse);
                    break;
            }
        }

        private void StartCommand(int Command)
        {
            PhotoCommand = Command;
            Commands.Close();
            Photo SelectedPhoto = GetActiveBoard().Selected;
            switch (Command)
            {
                case CommandPick:
                    SetStep(Steps.Browse);
                    PickPhoto();
                    return;

                case CommandEnlarge:
                    ListSound.Add(SoundDecide);
                    ZoomedPhoto = SelectedPhoto;
                    ZoomScale = PhotoPainter.BoardScale;
                    SetStep(Steps.Zoom);
                    return;
            }

            ListSound.Add(SoundDecide);
            Commands.OpenAsk(ActionCommandWindow.Fill(Messages.GetText(GetAskMessage(Command)), Names.GetName(SelectedPhoto), 0), CursorNo);
            SetStep(Steps.AskPhoto);
        }

        private int GetAskMessage(int Command)
        {
            switch (Command)
            {
                case CommandToAlbum:
                    return MessageAskToAlbum;

                case CommandToBoard:
                    return MessageAskToBoard;

                case CommandDeleteUseless:
                    if (Page == Pages.Album)
                    {
                        return MessageAskDeleteUselessAlbum;
                    }

                    return MessageAskDeleteUseless;

                case CommandDeleteAll:
                    if (Page == Pages.Album)
                    {
                        return MessageAskDeleteAllAlbum;
                    }

                    return MessageAskDeleteAll;

                default:
                    return MessageAskDelete;
            }
        }

        private void UpdateZoom(VillageMenuPad Pad)
        {
            if (Pad.IsConfirmPressed || Pad.IsCancelPressed || Pad.IsSquarePressed)
            {
                ListSound.Add(SoundCancel);
                SetStep(Steps.Browse);
            }
        }

        private void UpdatePhotoAsk(VillageMenuPad Pad)
        {
            switch (UpdateWindow(Pad))
            {
                case ActionCommandWindow.WindowResults.Yes:
                    ApplyPhotoCommand();
                    break;

                case ActionCommandWindow.WindowResults.No:
                case ActionCommandWindow.WindowResults.Cancelled:
                    ListSound.Add(SoundCancel);
                    SetStep(Steps.Browse);
                    break;
            }
        }

        private void ApplyPhotoCommand()
        {
            PhotoBoard ActiveBoard = GetActiveBoard();
            switch (PhotoCommand)
            {
                case CommandToAlbum:
                    ListSound.Add(SoundPick);
                    MovePhoto(ActiveBoard, Record.ArrayAlbum);
                    SetStep(Steps.Browse);
                    break;

                case CommandToBoard:
                    ListSound.Add(SoundPick);
                    MovePhoto(ActiveBoard, Record.ArrayPhoto);
                    SetStep(Steps.Browse);
                    break;

                case CommandDelete:
                    ListSound.Add(SoundErase);
                    string ErasedName = Names.GetName(ActiveBoard.Selected);
                    PhotoRecord.Erase(ActiveBoard.ArraySlot, ActiveBoard.Cursor);
                    OpenNotice(ActionCommandWindow.Fill(Messages.GetText(MessageDeleted), ErasedName, 0));
                    break;

                case CommandDeleteUseless:
                    ListSound.Add(SoundErase);
                    ErasePhotos(ActiveBoard.ArraySlot, true);
                    OpenNotice(GetErasedText(MessageDeletedUseless, MessageDeletedUselessAlbum));
                    break;

                case CommandDeleteAll:
                    ListSound.Add(SoundErase);
                    ErasePhotos(ActiveBoard.ArraySlot, false);
                    OpenNotice(GetErasedText(MessageDeletedAll, MessageDeletedAllAlbum));
                    break;
            }
        }

        private string GetErasedText(int BoardMessage, int AlbumMessage)
        {
            if (Page == Pages.Album)
            {
                return Messages.GetText(AlbumMessage);
            }

            return Messages.GetText(BoardMessage);
        }

        private static void MovePhoto(PhotoBoard SourceBoard, Photo[] ArrayTarget)
        {
            ArrayTarget[PhotoRecord.GetFreeSlot(ArrayTarget)] = SourceBoard.Selected;
            SourceBoard.ArraySlot[SourceBoard.Cursor] = null;
        }

        private static void ErasePhotos(Photo[] ArraySlot, bool IsIdeaKept)
        {
            for (int P = 0; P < ArraySlot.Length; ++P)
            {
                if (ArraySlot[P] != null && !(IsIdeaKept && ArraySlot[P].Subject.HasIdea()))
                {
                    PhotoRecord.Erase(ArraySlot, P);
                }
            }
        }

        /// <summary>
        /// The arrow over the board: the ideas of the photos go in the idea book.
        /// </summary>
        private void AskWriting()
        {
            Circle.Clear();
            RefreshThought();
            ListWritten.Clear();
            for (int P = 0; P < Record.ArrayPhoto.Length; ++P)
            {
                Photo ActivePhoto = Record.ArrayPhoto[P];
                if (ActivePhoto != null && ActivePhoto.Subject.HasIdea() && !Record.ListBookIdea.Contains(ActivePhoto.Subject.IdeaNumber))
                {
                    Vector2 Place = CarriedPhotos.GetPhotoPlace(P, DicFormPosition[BoardFormName] + BoardFirstPhoto);
                    ListWritten.Add(new InventionPick(ActivePhoto, ActivePhoto.Subject.IdeaNumber, string.Empty, Place));
                }
            }

            if (ListWritten.Count == 0)
            {
                ListSound.Add(SoundCancel);
                OpenNotice(Messages.GetText(MessageNothingNew));
                return;
            }

            ListSound.Add(SoundDecide);
            Commands.OpenAsk(Messages.GetText(MessageAskWrite));
            SetStep(Steps.AskWrite);
        }

        /// <summary>
        /// PhotoNetaEnter.
        /// </summary>
        private void UpdateWriting(VillageMenuPad Pad)
        {
            if (Step == Steps.Writing)
            {
                StepWritten();
                return;
            }

            ActionCommandWindow.WindowResults Result = UpdateWindow(Pad);
            switch (Result)
            {
                case ActionCommandWindow.WindowResults.No:
                case ActionCommandWindow.WindowResults.Cancelled:
                    ListSound.Add(SoundCancel);
                    SetStep(Steps.Browse);
                    break;

                case ActionCommandWindow.WindowResults.Closed:
                    ListSound.Add(SoundDecide);
                    Commands.OpenAsk(Messages.GetText(MessageAskErase), CursorNo);
                    SetStep(Steps.AskErase);
                    break;

                case ActionCommandWindow.WindowResults.Yes:
                    if (Step == Steps.AskWrite)
                    {
                        ListSound.Add(SoundWrite);
                        WrittenOpacity = 1f;
                        SetStep(Steps.Writing);
                    }
                    else
                    {
                        EraseWritten();
                    }
                    break;
            }
        }

        private void StepWritten()
        {
            Vector2 Goal = GetPartPlace(BoardFormName, BookFormName) + new Vector2(WriteDistance, WriteDistance + 2f);
            bool IsArrived = true;
            foreach (InventionPick ActivePick in ListWritten)
            {
                Vector2 Way = Goal - ActivePick.Position;
                ActivePick.Position += new Vector2(Way.X / WriteAcrossRate, Way.Y / WriteUpRate);
                IsArrived &= Math.Abs(Way.Y) < WriteDistance;
            }

            if (IsArrived)
            {
                WrittenOpacity -= WriteFadeStep;
            }

            if (WrittenOpacity <= 0f && StepFrames >= WriteFrames)
            {
                Record.WriteIdeas();
                Record.ClearNew();
                ListSound.Add(SoundWritten);
                Commands.OpenNotice(Messages.GetText(MessageWritten));
                SetStep(Steps.Written);
            }
        }

        private void EraseWritten()
        {
            ListSound.Add(SoundDecide);
            foreach (InventionPick ActivePick in ListWritten)
            {
                PhotoRecord.Erase(Record.ArrayPhoto, Array.IndexOf(Record.ArrayPhoto, ActivePick.PickedPhoto));
            }

            ListWritten.Clear();
            OpenNotice(Messages.GetText(MessageErased));
        }

        private void AskInvent()
        {
            Invention = Tables.FindRecipe(Circle.GetIdeas());
            if (Invention != null && Record.ListInvention.Contains(Invention.ItemNumber))
            {
                ListSound.Add(SoundCancel);
                OpenNotice(ActionCommandWindow.Fill(Messages.GetText(MessageKnown), ItemTable.GetName(Invention.ItemNumber), 0));
                return;
            }

            ListSound.Add(SoundDecide);
            Commands.OpenAsk(Messages.GetText(MessageAskInvent));
            SetStep(Steps.AskInvent);
        }

        private MenuResults UpdateInventAsk(VillageMenuPad Pad, ActionSounds Sounds)
        {
            switch (UpdateWindow(Pad))
            {
                case ActionCommandWindow.WindowResults.No:
                case ActionCommandWindow.WindowResults.Cancelled:
                    ListSound.Add(SoundCancel);
                    SetStep(Steps.Browse);
                    break;

                case ActionCommandWindow.WindowResults.Yes:
                    Sounds.Play(BrightSky2Content.InventionThinkSoundBank, 0);
                    Stage.SetPose(InventionStage.Poses.Think, HasAlbum);
                    Back.Grow();
                    DicFormGoal[BalloonFormName] = BalloonThinkAction;
                    DicFormGoal[BookFormName] = OutAction;
                    DicFormGoal[BoardFormName] = InAction;
                    foreach (string FormName in ArrayNameFormName)
                    {
                        DicFormGoal[FormName] = OutAction;
                    }

                    SetStep(Steps.Thinking);
                    CloseIdea = Photo.NoSubject;
                    MissingPick = Photo.NoSubject;
                    if (Invention != null)
                    {
                        Record.ListInvention.Add(Invention.ItemNumber);
                        return MenuResults.Invented;
                    }

                    FindCloseIdea();
                    break;
            }

            return MenuResults.None;
        }

        /// <summary>
        /// The first invention still to be made up that two of the ideas lead to: the idea it lacks, and the one that does not belong.
        /// </summary>
        private void FindCloseIdea()
        {
            List<int> ListIdea = Circle.GetIdeas();
            foreach (InventionRecipe ActiveRecipe in Tables.ListRecipe)
            {
                if (Record.ListInvention.Contains(ActiveRecipe.ItemNumber) || ActiveRecipe.CountIdeas(ListIdea) != InventionRecipe.IdeaCount - 1)
                {
                    continue;
                }

                foreach (int NeededIdea in ActiveRecipe.ArrayIdea)
                {
                    if (!ListIdea.Contains(NeededIdea))
                    {
                        CloseIdea = NeededIdea;
                    }
                }

                for (int I = 0; I < ListIdea.Count; ++I)
                {
                    if (Array.IndexOf(ActiveRecipe.ArrayIdea, ListIdea[I]) < 0)
                    {
                        MissingPick = I;
                    }
                }

                return;
            }
        }

        private void ShowResult(ActionSounds Sounds)
        {
            SetStep(Steps.Result);
            DicFormGoal[BoardFormName] = OutAction;
            Back.SetSuccess(Invention != null);
            string SoundBank = BrightSky2Content.InventionFailureSoundBank;
            if (Invention != null)
            {
                SoundBank = BrightSky2Content.InventionSuccessSoundBank;
                Stage.SetPose(InventionStage.Poses.Success, HasAlbum);
                Stage.ShowItem(InventedModel, Invention);
            }
            else if (CloseIdea != Photo.NoSubject)
            {
                Stage.SetPose(InventionStage.Poses.Regret, HasAlbum);
                DicFormPosition[BalloonFormName] = GetGoalPosition(BalloonFormName, BalloonCloseAction);
                DicFormGoal[BalloonFormName] = BalloonCloseAction;
                Circle.Snap(GetPartPlace(BalloonFormName, BalloonMiddlePart));
                foreach (string FormName in ArrayNameFormName)
                {
                    Vector2 ClosePlace = GetGoalPosition(FormName, CloseAction);
                    DicFormPosition[FormName] = new Vector2(GetGoalPosition(FormName, OutAction).X, ClosePlace.Y);
                    DicFormGoal[FormName] = CloseAction;
                }
            }
            else
            {
                Stage.SetPose(InventionStage.Poses.Failure, HasAlbum);
            }

            Sounds.Play(SoundBank, 0);
        }

        private void UpdateResult(ActionSounds Sounds)
        {
            int VoiceFrame = FailureVoiceFrame;
            int MessageFrame = FailureMessageFrame;
            int EndFrame = FailureEndFrame;
            int Voice = FailureVoice;
            if (Invention != null)
            {
                VoiceFrame = SuccessVoiceFrame;
                MessageFrame = SuccessMessageFrame;
                EndFrame = SuccessEndFrame;
                Voice = ArraySuccessVoice[UpdateCount % ArraySuccessVoice.Length];
            }

            if (StepFrames == VoiceFrame)
            {
                Sounds.Play(BrightSky2Content.StoryVoiceBank, Voice);
            }

            if (StepFrames == MessageFrame)
            {
                Commands.OpenNotice(GetResultText());
            }

            if (StepFrames >= EndFrame)
            {
                SetStep(Steps.ResultNotice);
            }
        }

        private string GetResultText()
        {
            if (Invention != null)
            {
                return ActionCommandWindow.Fill(Messages.GetText(MessageInvented), ItemTable.GetName(Invention.ItemNumber), 0);
            }

            if (CloseIdea == Photo.NoSubject)
            {
                return Messages.GetText(MessageFailed);
            }

            // Only the start of the name is told.
            string IdeaName = Tables.GetIdea(CloseIdea).Name;
            int ShownLength = Math.Max(1, IdeaName.Length / HiddenNameShare);
            string HiddenName = IdeaName.Substring(0, ShownLength) + new string('.', IdeaName.Length - ShownLength);
            return ActionCommandWindow.Fill(Messages.GetText(MessageClose), HiddenName, 0);
        }

        private void LeaveResult()
        {
            ListSound.Add(SoundCancel);
            Stage.ShowItem(null, null);
            Back.Clear();
            SetForms(InAction);
            DicFormGoal[BalloonFormName] = BalloonStandAction;
            if (CloseIdea == Photo.NoSubject)
            {
                Circle.Clear();
            }

            CloseIdea = Photo.NoSubject;
            MissingPick = Photo.NoSubject;
            Page = Pages.Photos;
            RefreshThought();
            SetStep(Steps.Browse);
        }

        private void OpenMake(int ItemNumber)
        {
            DarkCloud2ItemInfo Info = ItemTable.GetInfo(ItemNumber);
            MadeItem = ItemNumber;
            Invention = Tables.GetRecipe(ItemNumber);
            MaximumCount = Info.Maximum - Party.GetCount(ItemNumber);
            if (MaximumCount <= 0)
            {
                OpenNotice(ActionCommandWindow.Fill(Messages.GetText(MessageMaximum), Info.Name, Info.Maximum));
                return;
            }

            if (Info.StackCount == 1)
            {
                MaximumCount = 1;
            }

            MakeCount = 1;
            MakeCursor = CursorNo;
            SetStep(Steps.Make);
        }

        /// <summary>
        /// IsMakeObject.
        /// </summary>
        private void UpdateMake(VillageMenuPad Pad, ActionSounds Sounds)
        {
            int NewCount = MathHelper.Clamp(MakeCount + Pad.GetCountStep(), 1, MaximumCount);
            if (Pad.IsUpPressed || Pad.IsDownPressed)
            {
                MakeCursor = CursorNo - MakeCursor;
                ListSound.Add(SoundCursor);
            }
            else if (NewCount != MakeCount)
            {
                MakeCount = NewCount;
                ListSound.Add(SoundCursor);
            }

            if (Pad.IsCancelPressed || (Pad.IsConfirmPressed && MakeCursor == CursorNo))
            {
                ListSound.Add(SoundCancel);
                SetStep(Steps.Browse);
                return;
            }

            if (!Pad.IsConfirmPressed)
            {
                return;
            }

            if (Invention.GetMakeCount(Bag, MakeCount) < MakeCount)
            {
                ListSound.Add(SoundCancel);
                OpenNotice(Messages.GetText(MessageLacking));
                return;
            }

            if (Party.GetRoom(MadeItem) <= 0)
            {
                ListSound.Add(SoundCancel);
                OpenNotice(Messages.GetText(MessageNoRoom));
                return;
            }

            foreach (VillageMaterial ActiveMaterial in Invention.ListMaterial)
            {
                Bag.RemoveItem(ActiveMaterial.ItemNumber, ActiveMaterial.Count * MakeCount);
            }

            if (MadeItem == EnergyPackItem)
            {
                Party.StoryEvents.SetFlag(EnergyPackFlag, 1);
            }
            else if (MadeItem == DarkCloud2ItemTable.ItemLureRod)
            {
                Party.StoryEvents.SetFlag(LureRodFlag, 1);
            }

            Sounds.Play(BrightSky2Content.InventionMakeSoundBank, 0);
            SetStep(Steps.Making);
        }

        /// <summary>
        /// CalcCursorPosition: what the hand points at.
        /// </summary>
        private Vector2 GetCursorPlace()
        {
            switch (Page)
            {
                case Pages.Cards:
                    return Cards.GetCursorPlace(DicFormPosition[CardFormName]);

                case Pages.Photos:
                    return CarriedPhotos.GetCursorPlace(DicFormPosition[BoardFormName] + BoardFirstPhoto);

                case Pages.Album:
                    return AlbumPhotos.GetCursorPlace(GetFirstAlbumPhoto());

                case Pages.AlbumButton:
                    return GetPartPlace(AlbumButtonFormName, AlbumCursorPart);

                case Pages.BookButton:
                    return GetPartPlace(BoardFormName, BookPlacePart);

                case Pages.BookArrow:
                    return GetPartPlace(BoardFormName, ArrowBasePart);

                case Pages.BookTab:
                    return GetPartPlace(BookFormName, BookTabPart);

                default:
                    return Book.GetCursorPlace(DicFormPosition[BookFormName]);
            }
        }

        public void Draw(CustomSpriteBatch g, GameTime gameTime, AlphaTestEffect ModelEffect, DungeonLighting Lighting)
        {
            if (!IsPhotoMenu)
            {
                Interface.BeginMenu(g, false, Rectangle.Empty);
                Interface.FillBox(g, 0, 0, BrightSky2Interface.ScreenWidth, BrightSky2Interface.MenuHeight, Color.Black);
                Painter.DrawForm(g, Layout.GetForm(BackFormName), Vector2.Zero);
                g.End();
            }

            Painter.Opacity = Opacity;
            if (IsOnCards())
            {
                DrawCards(g);
            }
            else
            {
                DrawIdeas(g, gameTime, ModelEffect, Lighting);
            }

            Painter.Opacity = 1f;
            if (Step == Steps.Browse || Step == Steps.Commands)
            {
                DrawHand(g);
            }

            Commands.Draw(g);
            if (Step == Steps.Closing && !IsPhotoMenu)
            {
                Interface.BeginMenu(g, false, Rectangle.Empty);
                Interface.FillBox(g, 0, 0, BrightSky2Interface.ScreenWidth, BrightSky2Interface.MenuHeight, Color.Black * (1f - Opacity));
                g.End();
            }
        }

        private void DrawCards(CustomSpriteBatch g)
        {
            Cards.Draw(g, DicFormPosition[CardFormName]);
            Board.DrawShopBoard(g, Party.GetBagWeapons(), Bag, ItemTable, false);
            Interface.BeginMenu(g, false, Rectangle.Empty);
            string CardText;
            int Selected = Cards.SelectedInvention;
            if (Selected == 0)
            {
                CardText = Messages.GetText(MessageCards).Replace("with .", "with X.");
            }
            else
            {
                CardText = Messages.GetText(DescriptionMessageBase + ItemTable.GetInfo(Selected).MessageNumber);
            }

            DrawTextWindow(g, CardText, (int)CardTextPlace.X, (int)CardTextPlace.Y);
            g.End();
            if (Step == Steps.Make)
            {
                Interface.BeginMenu(g, false, Rectangle.Empty);
                Interface.FillBox(g, 0, 0, BrightSky2Interface.ScreenWidth, BrightSky2Interface.MenuHeight, Color.Black * 0.5f);
                g.End();
                string TitleText = ActionCommandWindow.Fill(Messages.GetText(MessageMakeTitle), ItemTable.GetName(MadeItem), MakeCount);
                MaterialBoards.DrawMaterials(g, MakeBoardTop, Invention.ListMaterial, TitleText, MakeCount, MakeCursor, Bag, ItemTable);
                Interface.BeginMenu(g, false, Rectangle.Empty);
                Point AnswerPlace = MaterialBoards.ArrayAnswerPlace[MakeCursor];
                Window.DrawSelectCursor(g, AnswerPlace.X - 40, AnswerPlace.Y, UpdateCount, FullAlpha);
                g.End();
            }
        }

        private void DrawTextWindow(CustomSpriteBatch g, string Text, int X, int Y)
        {
            string[] ArrayLine = Text.TrimEnd('\n').Split('\n');
            int Width = 0;
            foreach (string ActiveLine in ArrayLine)
            {
                Width = Math.Max(Width, Interface.Font.GetTextWidth(ActiveLine));
            }

            Window.DrawVersatile1(g, new Rectangle(X, Y, Width + TextMargin * 2, ArrayLine.Length * MessageFont.LineHeight + TextMargin * 2), 1f, FullAlpha);
            for (int L = 0; L < ArrayLine.Length; ++L)
            {
                Interface.Font.DrawPlainText(g, ArrayLine[L], X + TextMargin, Y + TextMargin + L * MessageFont.LineHeight, TextRed, TextGreen, TextBlue, FullAlpha);
            }
        }

        private void DrawIdeas(CustomSpriteBatch g, GameTime gameTime, AlphaTestEffect ModelEffect, DungeonLighting Lighting)
        {
            bool IsResultShown = Step == Steps.Result || Step == Steps.ResultNotice;
            Interface.BeginMenu(g, false, Rectangle.Empty);
            Back.Draw(g);
            DrawBoard(g);
            DrawBalloon(g, IsResultShown);
            if (HasAlbum && !IsAlbumOpen && Step != Steps.Thinking && !IsResultShown)
            {
                DrawAlbumButton(g);
            }

            g.End();
            DrawBoardPhotos(g);
            DrawBook(g);
            Interface.BeginMenu(g, false, Rectangle.Empty);
            if (!IsResultShown || CloseIdea != Photo.NoSubject)
            {
                Circle.Draw(g, Photos, GetPickOpacity());
            }

            g.End();
            Stage.DrawItem(Device, gameTime, ModelEffect);
            if (IsAlbumOpen)
            {
                DrawAlbum(g);
            }
            else
            {
                if (IsPhotoMenu)
                {
                    DrawRecord(g);
                }

                Stage.DrawMax(Device, gameTime, ModelEffect, Lighting, Opacity);
            }

            Interface.BeginMenu(g, false, Rectangle.Empty);
            DrawPickNames(g);
            DrawBoardName(g);
            if (Step == Steps.Writing)
            {
                foreach (InventionPick ActivePick in ListWritten)
                {
                    Photos.DrawIdeaIcon(g, ActivePick.Position, WrittenOpacity);
                }
            }

            if (ZoomedPhoto != null)
            {
                Photos.DrawPhoto(g, ZoomedPhoto, GetActiveBoard().GetCursorPlace(GetActiveBoardOrigin()), ZoomScale, 1f);
            }

            if (!IsPhotoMenu && !IsAlbumOpen && Step != Steps.Thinking && !IsResultShown)
            {
                DrawHelp(g);
            }

            g.End();
        }

        private Vector2 GetActiveBoardOrigin()
        {
            if (Page == Pages.Album)
            {
                return GetFirstAlbumPhoto();
            }

            return DicFormPosition[BoardFormName] + BoardFirstPhoto;
        }

        /// <summary>
        /// The texts come and go with the boards they are on.
        /// </summary>
        private int GetTextAlpha()
        {
            return (int)(FullAlpha * Opacity);
        }

        /// <summary>
        /// The ideas fade while Max thinks.
        /// </summary>
        private float GetPickOpacity()
        {
            if (Step == Steps.Thinking)
            {
                return Math.Max(0f, 1f - StepFrames * 3f / FullAlpha);
            }

            return 1f;
        }

        private void DrawBoard(CustomSpriteBatch g)
        {
            Painter.ListHiddenPart.Clear();
            if (IsPhotoMenu)
            {
                Painter.ListHiddenPart.Add(IdeaTitlePart);
            }
            else
            {
                Painter.ListHiddenPart.Add(PhotoTitlePart);
            }

            float ArrowShift = ArrowReach * (float)Math.Sin(MathHelper.TwoPi * (UpdateCount % ArrowFrames) / ArrowFrames);
            MenuForm BoardForm = Layout.GetForm(BoardFormName);
            MenuFormPart Arrow = BoardForm.GetPart(ArrowPart);
            Painter.DicPlaceByPart[ArrowPart] = new Vector2(Arrow.X, Arrow.Y + ArrowShift);
            SetBar(BoardForm, ArrayBoardBarPart, BoardBarLeft, BoardBarTop + BoardBarReach * CarriedPhotos.ScrollRatio, BoardBarMiddleHeight);
            Painter.DicNumberByPart[PhotoCountPart] = PhotoRecord.CountPhotos(Record.ArrayPhoto);
            Painter.DicNumberByPart[PhotoLimitPart] = PhotoRecord.CarriedCount;
            Painter.DrawForm(g, BoardForm, DicFormPosition[BoardFormName]);
            Painter.DicPlaceByPart.Clear();
            Painter.DicNumberByPart.Clear();
            Painter.ListHiddenPart.Clear();
            if (IsPhotoMenu)
            {
                Painter.DrawForm(g, Layout.GetForm(TitleFormName), Layout.GetForm(TitleFormName).StartPosition);
            }
        }

        /// <summary>
        /// A scroll knob in three pieces.
        /// </summary>
        private void SetBar(MenuForm BarForm, string[] ArrayBarPart, float X, float Y, int MiddleHeight)
        {
            MenuFormPart Middle = BarForm.GetPart(ArrayBarPart[1]);
            Middle.Width = BarWidth;
            Middle.Height = MiddleHeight;
            Painter.DicPlaceByPart[ArrayBarPart[0]] = new Vector2(X, Y);
            Painter.DicPlaceByPart[ArrayBarPart[1]] = new Vector2(X, Y + BarEndHeight);
            Painter.DicPlaceByPart[ArrayBarPart[2]] = new Vector2(X, Y + BarEndHeight + MiddleHeight);
        }

        private void DrawBoardPhotos(CustomSpriteBatch g)
        {
            Vector2 BoardPosition = DicFormPosition[BoardFormName];
            Interface.BeginMenu(g, false, new Rectangle(0, (int)BoardPosition.Y + BoardClipTop, BrightSky2Interface.ScreenWidth, BoardClipHeight));
            CarriedPhotos.Draw(g, Photos, BoardPosition + BoardFirstPhoto, Circle, Opacity);
            g.End();
        }

        private void DrawBalloon(CustomSpriteBatch g, bool IsResultShown)
        {
            if (IsPhotoMenu || IsAlbumOpen)
            {
                return;
            }

            if (IsResultShown && Invention != null)
            {
                DrawLightBalloon(g);
                return;
            }

            if (IsResultShown && CloseIdea == Photo.NoSubject)
            {
                MenuForm DarkForm = Layout.GetForm(DarkBalloonFormName);
                Painter.DrawForm(g, DarkForm, DarkForm.StartPosition);
                Back.DrawScribble(g, DarkForm.StartPosition, Randomizer);
                return;
            }

            if (Step == Steps.Thinking)
            {
                Painter.Opacity = Math.Max(0f, 1f - StepFrames * 2f / FullAlpha);
            }

            Painter.DrawForm(g, Layout.GetForm(BalloonFormName), DicFormPosition[BalloonFormName]);
            Painter.Opacity = Opacity;
        }

        /// <summary>
        /// The shining cloud of a success, its size swaying.
        /// </summary>
        private void DrawLightBalloon(CustomSpriteBatch g)
        {
            Rectangle Source;
            Texture2D Sheet = Painter.GetPicture(LightPicture, out Source);
            MenuForm LightForm = Layout.GetForm(LightBalloonFormName);
            float Scale = 1f + LightSway * (float)Math.Sin(MathHelper.TwoPi * StepFrames / LightSwayFrames);
            int Width = (int)(Source.Width * Scale);
            int Height = (int)(Source.Height * Scale);
            Vector2 Center = LightForm.StartPosition + new Vector2(Source.Width / 2f, Source.Height / 2f);
            Color LightColor = Color.White * Math.Min(1f, StepFrames * LightFadeStep);
            if (Step == Steps.ResultNotice)
            {
                LightColor = Color.White;
            }

            g.Draw(Sheet, new Rectangle((int)Center.X - Width / 2, (int)Center.Y - Height / 2, Width, Height), Source, LightColor);
        }

        private void DrawAlbumButton(CustomSpriteBatch g)
        {
            Painter.ListHiddenPart.Clear();
            if (Page != Pages.AlbumButton)
            {
                Painter.ListHiddenPart.Add(AlbumButtonHandPart);
            }

            MenuForm ButtonForm = Layout.GetForm(AlbumButtonFormName);
            Painter.DrawForm(g, ButtonForm, ButtonForm.StartPosition);
            Painter.ListHiddenPart.Clear();
        }

        private void DrawAlbum(CustomSpriteBatch g)
        {
            MenuForm AlbumForm = Layout.GetForm(AlbumFormName);
            Interface.BeginMenu(g, false, Rectangle.Empty);
            SetBar(AlbumForm, ArrayAlbumBarPart, AlbumBarLeft, AlbumBarTop + AlbumBarReach * AlbumPhotos.ScrollRatio, AlbumBarMiddleHeight);
            Painter.DrawForm(g, AlbumForm, AlbumForm.StartPosition);
            Painter.DicPlaceByPart.Clear();
            g.End();
            Interface.BeginMenu(g, false, new Rectangle(0, (int)AlbumForm.StartPosition.Y + AlbumClipTop, BrightSky2Interface.ScreenWidth, AlbumClipHeight));
            AlbumPhotos.Draw(g, Photos, GetFirstAlbumPhoto(), Circle, Opacity);
            g.End();
            Photo SelectedPhoto = AlbumPhotos.Selected;
            if (SelectedPhoto != null)
            {
                Vector2 NamePlace = GetPartPlace(AlbumFormName, AlbumNamePart);
                Interface.BeginMenu(g, false, Rectangle.Empty);
                Photos.DrawTitle(g, SelectedPhoto, Names.GetName(SelectedPhoto), (int)NamePlace.X, (int)NamePlace.Y + NameDrop);
                g.End();
            }
        }

        private void DrawBook(CustomSpriteBatch g)
        {
            Vector2 BookPosition = DicFormPosition[BookFormName];
            if (BookPosition.X < BookHiddenLeft)
            {
                return;
            }

            Interface.BeginMenu(g, false, Rectangle.Empty);
            Painter.DrawForm(g, Layout.GetForm(BookFormName), BookPosition);
            g.End();
            Book.Draw(g, BookPosition);
        }

        /// <summary>
        /// UpdataRecordBoard: the pictures taken, the ideas and scoops among them, the score and the level.
        /// </summary>
        private void DrawRecord(CustomSpriteBatch g)
        {
            Interface.BeginMenu(g, false, Rectangle.Empty);
            MenuForm RecordForm = Layout.GetForm(RecordFormName);
            Painter.DrawForm(g, RecordForm, RecordForm.StartPosition);
            int[] ArrayValue = { Record.ShutterCount, Record.CountPhotographed(false), Record.CountPhotographed(true), Record.GetExperience(), Record.GetLevel() };
            string[] ArrayLine = Messages.GetText(MessageRecord).Split('\n');
            for (int L = 0; L < ArrayLine.Length; ++L)
            {
                string LineText = ArrayLine[L];
                Vector2 LinePlace = GetPartPlace(RecordFormName, "n" + L);
                if (L >= RecordFirstValue && L < RecordFirstValue + ArrayValue.Length)
                {
                    LineText = ArrayValue[L - RecordFirstValue].ToString(System.Globalization.CultureInfo.InvariantCulture);
                    LinePlace.X += Interface.Font.GetTextWidth("0") * ArrayRecordDigits[L - RecordFirstValue] - Interface.Font.GetTextWidth(LineText);
                }

                Interface.Font.DrawPlainText(g, LineText, (int)LinePlace.X, (int)LinePlace.Y, TextRed, TextGreen, TextBlue, GetTextAlpha());
            }

            g.End();
        }

        private void DrawPickNames(CustomSpriteBatch g)
        {
            if (IsPhotoMenu || IsAlbumOpen)
            {
                return;
            }

            for (int P = 0; P < ArrayNameFormName.Length; ++P)
            {
                Vector2 FormPosition = DicFormPosition[ArrayNameFormName[P]];
                if (P >= Circle.ListPick.Count || FormPosition.X >= BrightSky2Interface.ScreenWidth)
                {
                    continue;
                }

                Painter.DrawForm(g, Layout.GetForm(ArrayNameFormName[P]), FormPosition);
                Vector2 NamePlace = GetPartPlace(ArrayNameFormName[P], IdeaNamePart);
                Color NameColor = PickNameColor;
                if (P == MissingPick && UpdateCount % BlinkFrames < BlinkFrames / 2)
                {
                    NameColor = MissingDarkColor;
                }
                else if (P == MissingPick)
                {
                    NameColor = MissingRedColor;
                }

                Interface.Font.DrawText(g, Circle.ListPick[P].Name, (int)NamePlace.X, (int)NamePlace.Y, NameColor.R, NameColor.G, NameColor.B, GetTextAlpha());
            }
        }

        private void DrawBoardName(CustomSpriteBatch g)
        {
            Photo SelectedPhoto = CarriedPhotos.Selected;
            if (SelectedPhoto == null || Circle.HasPhoto(SelectedPhoto))
            {
                return;
            }

            Vector2 NamePlace = GetPartPlace(BoardFormName, BoardNamePart);
            Photos.DrawTitle(g, SelectedPhoto, Names.GetName(SelectedPhoto), (int)NamePlace.X, (int)NamePlace.Y + NameDrop);
        }

        /// <summary>
        /// How many ideas are left to choose, or the key that puts the three together.
        /// </summary>
        private void DrawHelp(CustomSpriteBatch g)
        {
            string HelpText = Messages.GetText(MessageInventHelp).Replace(" button", SelectKeyName + " button");
            int MissingCount = InventionRecipe.IdeaCount - Circle.ListPick.Count;
            if (MissingCount > 0)
            {
                HelpText = SelectKeyName + ":" + ActionCommandWindow.Fill(Messages.GetText(MessagePickMore), string.Empty, MissingCount);
            }

            string[] ArrayLine = HelpText.Split('\n');
            for (int L = 0; L < ArrayLine.Length; ++L)
            {
                Interface.Font.DrawText(g, ArrayLine[L], (int)HelpPlace.X, (int)HelpPlace.Y + L * MessageFont.LineHeight, 0x80, 0x80, 0x80, GetTextAlpha());
            }
        }

        private void DrawHand(CustomSpriteBatch g)
        {
            Interface.BeginMenu(g, false, Rectangle.Empty);
            Vector2 HandPlace = GetCursorPlace() + new Vector2(HandLeft, HandDrop);
            Window.DrawSelectCursor(g, (int)HandPlace.X, (int)HandPlace.Y, UpdateCount, FullAlpha);
            g.End();
        }
    }
}
