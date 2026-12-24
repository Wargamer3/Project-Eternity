using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The Aquarium item's screen (MenuAquaKey, CAquarium::Step and CAquaMes in menu/menuaqua.cpp): the party's three tanks, one shown at a time, and the
    /// commands that feed, name, move and take out its fish.
    /// </summary>
    public class DarkCloud2AquariumMenu
    {
        public enum MenuResults { None, Closed }

        /// <summary>
        /// AQUA_MENU: the fades between the item menu, the tanks and the name board.
        /// </summary>
        private enum Stages { Closed, Opening, Active, Closing, LeavingTank, LeavingForName, Naming }

        /// <summary>
        /// AQUARIUM_MODE.
        /// </summary>
        private enum Modes { View, Command, FishInfo, FoodSelect, FoodPlace, FoodWait, NameGuide, NameSelect, NameBlocked, TakeOut, TakeOutNotice, MoveSelect, MoveTank, MoveNotice, SwitchTank }

        /// <summary>
        /// AQUA_EVENT: a birth, or the electric worm's shock.
        /// </summary>
        private enum Events { None, LoveWait, WhiteOut, WhiteIn, Message }

        private enum Commands { FishInfo, Feed, Name, TakeOut, Move, SwitchTank }

        private static readonly Commands[] ArrayFirstCommand = { Commands.FishInfo, Commands.Feed, Commands.Name, Commands.TakeOut, Commands.Move, Commands.SwitchTank };
        private static readonly Commands[] ArrayOtherCommand = { Commands.FishInfo, Commands.TakeOut, Commands.Move, Commands.SwitchTank };

        /// <summary>
        /// another_aquarium_Notbl: the two tanks a question about another one offers.
        /// </summary>
        private static readonly int[][] ArrayOtherTank = { new int[] { 1, 2 }, new int[] { 0, 2 }, new int[] { 0, 1 } };

        private const int MessageTitle = 0;
        private const int MessageCommands = 10;
        private const int MessageHelp = 50;
        private const int MessageFoodHelp = 52;
        private const int MessageNameSelect = 200;
        private const int MessageTakeOut = 210;
        private const int MessageMove = 220;
        private const int MessageBorn = 300;
        private const int MessageElectricStays = 301;
        private const int MessageNoRoom = 302;
        private const int MessageElectric = 303;
        private const int MessageSameSex = 304;
        private const int MessageNameGuide = 306;
        private const int MessageTooYoung = 307;
        private const int MessageNameBlocked = 313;
        private const int MessageFood = 800;
        private const int MessageSwitch = 900;
        private const int MessageMoveTank = 1000;

        private const int SoundCursor = 0;
        private const int SoundDecide = 1;
        private const int SoundCancel = 5;
        private const int SoundWindow = 0x13;
        private const int SoundParameterUp = 0x1E;

        private const int FadeFrames = 30;
        private const int WhiteFrames = 60;
        private const int WhiteBackFrames = 50;
        private const int LoveFrames = 60;
        private const int FoodFrames = 300;
        private const int NoticeFrames = 150;
        private const float CursorEase = 3f;

        private const int CommandLeft = 4;
        private const int CommandTop = 158;
        private const int HandLeft = 50;
        private const int HandRise = 12;
        private const int BoardLeft = BrightSky2Interface.ScreenWidth - 0x152;
        private const int BoardTop = 2;
        private const int HelpTop = BrightSky2Interface.MenuHeight - 0x28;
        private const int HelpLeftGap = 20;
        private const int HelpRightGap = 50;
        private const int FoodNameWidth = 176;
        private const int FullAlpha = 0x80;
        private static readonly Rectangle TitlePlace = new Rectangle(10, 6, 158, 66);
        private static readonly Vector2 GuideAnchor = new Vector2(0.5f, 0.83f);
        private static readonly Vector2 MiddleAnchor = new Vector2(0.5f, 0.5f);

        private const string ConfirmKeyName = "X";
        private const string CancelKeyName = "Z";

        private readonly GraphicsDevice Device;
        private readonly BrightSky2Interface Interface;
        private readonly MessageWindow Window;
        private readonly MenuMessageBank Messages;
        private readonly ActionCommandWindow Dialog;
        private readonly ActionCommandWindow FishNotice;
        private readonly PartyBag Bag;
        private readonly DarkCloud2ItemTable ItemTable;
        private readonly DarkCloud2Aquarium Aquarium;
        public readonly DarkCloud2FishModels Models;
        private readonly DarkCloud2AquariumView View;
        public readonly DarkCloud2FishBoard Board;
        private readonly DarkCloud2NameBoard NameBoard;

        /// <summary>
        /// The bait rows shown in the food question.
        /// </summary>
        private readonly List<DarkCloud2AquariumFood.FoodRow> ListShownFood;

        /// <summary>
        /// The presses since the last frame of the aquarium, which has one every second update.
        /// </summary>
        public readonly DarkCloud2AquariumPad Pad;

        /// <summary>
        /// The sounds to play: of the system's bank and of the aquarium's.
        /// </summary>
        public readonly List<int> ListSound;
        public readonly List<int> ListEffectSound;

        /// <summary>
        /// The day and the hour of the world, for the fish that change tank.
        /// </summary>
        public int Day;
        public float Hour;

        /// <summary>
        /// The bait whose model the screen has to give, 0 for none.
        /// </summary>
        public int FoodItem;

        private Stages Stage;
        private Modes Mode;
        private Events Event;
        private int EventTime;
        private int CommandCursor;
        private int SelectedFish;
        private int NextTank;
        private int FoodTime;
        private int NoticeTime;
        private int Time;
        private bool IsSecondUpdate;
        private bool IsHandShown;
        private bool IsHandPlaced;
        private Vector2 HandPlace;
        private string FirstName;
        private string SecondName;

        /// <summary>
        /// The cover over the picture: how much of it is left (or gone), and its colour.
        /// </summary>
        private Color FadeColor;
        private int FadeTime;
        private int FadeLength;
        private bool IsFadingOut;

        public bool IsOpen
        {
            get
            {
                return Stage != Stages.Closed;
            }
        }

        public DarkCloud2AquariumMenu(GraphicsDevice Device, ContentManager Content, BrightSky2Interface Interface, MessageWindow Window, PartyBag Bag,
            DarkCloud2ItemTable ItemTable, DarkCloud2NameBoard NameBoard, Random AquariumRandom, List<string> ListLoadError)
        {
            this.Device = Device;
            this.Interface = Interface;
            this.Window = Window;
            this.Bag = Bag;
            this.ItemTable = ItemTable;
            this.NameBoard = NameBoard;
            Messages = new MenuMessageBank(BrightSky2Content.DataPath + DarkCloud2AquariumContent.MessagePath, Interface.Font, false, ListLoadError);
            Dialog = new ActionCommandWindow(Interface, Window, ListLoadError);
            FishNotice = new ActionCommandWindow(Interface, Window, ListLoadError);
            Aquarium = new DarkCloud2Aquarium(AquariumRandom, ListLoadError);
            Models = new DarkCloud2FishModels(Device, Content, ListLoadError);
            View = new DarkCloud2AquariumView(Device, Models, ListLoadError);
            Board = new DarkCloud2FishBoard(Interface, View.Sheet);
            ListShownFood = new List<DarkCloud2AquariumFood.FoodRow>();
            Pad = new DarkCloud2AquariumPad();
            ListSound = Aquarium.ListSound;
            ListEffectSound = Aquarium.ListEffectSound;
            Day = 0;
            Hour = 0f;
            FoodItem = 0;
            Stage = Stages.Closed;
            Mode = Modes.View;
            Event = Events.None;
            EventTime = 0;
            CommandCursor = 0;
            SelectedFish = DarkCloud2Aquarium.NoFish;
            NextTank = DarkCloud2PartyFishing.TankFirst;
            FoodTime = 0;
            NoticeTime = 0;
            Time = 0;
            IsSecondUpdate = false;
            IsHandShown = false;
            IsHandPlaced = false;
            HandPlace = Vector2.Zero;
            FirstName = string.Empty;
            SecondName = string.Empty;
            FadeColor = Color.Black;
            FadeTime = 0;
            FadeLength = 1;
            IsFadingOut = false;
        }

        public void Open()
        {
            Stage = Stages.Opening;
            CommandCursor = 0;
            Pad.ClearPresses();
            IsSecondUpdate = false;
            View.ResetCamera();
            ShowTank(Bag.Fishing.ActiveTank);
            ListEffectSound.Add(DarkCloud2Aquarium.EffectOpen);
            StartFade(false, FadeFrames, Color.Black);
        }

        public void SetFoodModel(CharacterModel FoodModel)
        {
            View.FoodModel = FoodModel;
            FoodItem = 0;
        }

        private void ShowTank(int Tank)
        {
            Bag.Fishing.ActiveTank = Tank;
            Aquarium.Open(Bag, Tank);
            View.IsLoveShown = false;
            Event = Events.None;
            NoticeTime = 0;
            StartMode(Modes.View);
        }

        private void StartFade(bool IsOut, int Frames, Color NewFadeColor)
        {
            IsFadingOut = IsOut;
            FadeTime = 0;
            FadeLength = Frames;
            FadeColor = NewFadeColor;
        }

        private bool IsFadeOver()
        {
            return FadeTime >= FadeLength;
        }

        /// <summary>
        /// The aquarium has a frame every second update (SetMenuFrameRate), the name board one each.
        /// </summary>
        public MenuResults Update(VillageMenuPad MenuPad)
        {
            if (Stage == Stages.Naming)
            {
                UpdateNaming(MenuPad);
                return MenuResults.None;
            }

            IsSecondUpdate = !IsSecondUpdate;
            if (IsSecondUpdate)
            {
                return MenuResults.None;
            }

            ++Time;
            if (FadeTime < FadeLength)
            {
                ++FadeTime;
            }

            StepStage();
            Pad.ClearPresses();
            if (Stage == Stages.Closed)
            {
                return MenuResults.Closed;
            }

            return MenuResults.None;
        }

        private void StepStage()
        {
            Aquarium.IsCalm = Stage == Stages.Closing || Stage == Stages.LeavingTank || Stage == Stages.LeavingForName;
            if (Stage == Stages.Active)
            {
                View.MoveCamera(Pad, Mode == Modes.FoodPlace);
                if (Event == Events.None)
                {
                    StepMode();
                }
                else
                {
                    StepEvent();
                }
            }

            Aquarium.Step(ItemTable);
            View.Step(Aquarium);
            CheckAquarium();
            StepHand();
            if (!IsFadeOver() || Stage == Stages.Active)
            {
                return;
            }

            switch (Stage)
            {
                case Stages.Opening:
                    Stage = Stages.Active;
                    break;

                case Stages.Closing:
                    Stage = Stages.Closed;
                    break;

                case Stages.LeavingTank:
                    ShowTank(NextTank);
                    StartFade(false, FadeFrames, Color.Black);
                    Stage = Stages.Opening;
                    break;

                case Stages.LeavingForName:
                    PartyBagSlot NamedSlot = Aquarium.ArrayFish[SelectedFish].Slot;
                    NameBoard.Open(DarkCloud2Aquarium.GetFishName(NamedSlot, ItemTable), ItemTable.GetInfo(NamedSlot.ItemNumber).Name);
                    Stage = Stages.Naming;
                    break;
            }
        }

        /// <summary>
        /// The name given is the fish's for good; the tank is loaded again after the board.
        /// </summary>
        private void UpdateNaming(VillageMenuPad MenuPad)
        {
            DarkCloud2NameBoard.BoardResults Result = NameBoard.Update(MenuPad);
            ListSound.AddRange(NameBoard.ListSound);
            NameBoard.ListSound.Clear();
            if (Result == DarkCloud2NameBoard.BoardResults.None)
            {
                return;
            }

            if (Result == DarkCloud2NameBoard.BoardResults.Named)
            {
                Aquarium.ArrayFish[SelectedFish].Data.Name = NameBoard.Name;
            }

            ShowTank(Bag.Fishing.ActiveTank);
            StartFade(false, FadeFrames, Color.Black);
            Stage = Stages.Opening;
        }

        /// <summary>
        /// What the last frame brought to the fish: a message over one, a death, a birth or a shock.
        /// </summary>
        private void CheckAquarium()
        {
            if (NoticeTime > 0)
            {
                --NoticeTime;
            }

            if (Aquarium.MessageNumber != DarkCloud2Aquarium.MessageNone)
            {
                Vector2 Place = GetScreenPlace(Aquarium.MessagePosition);
                FishNotice.OpenNotice(ActionCommandWindow.Fill(Messages.GetText(Aquarium.MessageNumber), Aquarium.MessageName, 0),
                    new Vector2(Place.X / BrightSky2Interface.ScreenWidth, (Place.Y + MessageFont.LineHeight) / BrightSky2Interface.MenuHeight));
                NoticeTime = NoticeFrames;
                Aquarium.MessageNumber = DarkCloud2Aquarium.MessageNone;
            }

            if (Aquarium.IsFishLost)
            {
                Aquarium.IsFishLost = false;
                FollowLoss();
            }

            if (Event != Events.None)
            {
                return;
            }

            if (Aquarium.LoveFirst != DarkCloud2Aquarium.NoFish)
            {
                View.StartLove();
                Event = Events.LoveWait;
                EventTime = 0;
            }
            else if (Aquarium.ElectricFish != DarkCloud2Aquarium.NoFish)
            {
                FirstName = DarkCloud2Aquarium.GetFishName(Aquarium.ArrayFish[Aquarium.ElectricFish].Slot, ItemTable);
                StartWhite(WhiteFrames);
            }
        }

        /// <summary>
        /// A fish died: the hand goes to another one, and without any the commands close.
        /// </summary>
        private void FollowLoss()
        {
            if (SelectedFish == DarkCloud2Aquarium.NoFish || Aquarium.ArrayFish[SelectedFish] != null)
            {
                return;
            }

            SelectNextFish(1);
            if (SelectedFish == DarkCloud2Aquarium.NoFish)
            {
                StartMode(Modes.View);
            }
            else if (Mode == Modes.MoveTank)
            {
                StartMode(Modes.MoveSelect);
            }
        }

        private void StartWhite(int Frames)
        {
            StartMode(Modes.View);
            StartFade(true, Frames, Color.White);
            Event = Events.WhiteOut;
        }

        private void StepEvent()
        {
            switch (Event)
            {
                case Events.LoveWait:
                    ++EventTime;
                    if (EventTime > LoveFrames)
                    {
                        StartWhite(FadeFrames);
                    }
                    break;

                case Events.WhiteOut:
                    if (IsFadeOver())
                    {
                        ChangeFish();
                        StartFade(false, WhiteBackFrames, Color.White);
                        Event = Events.WhiteIn;
                    }
                    break;

                case Events.WhiteIn:
                    if (IsFadeOver())
                    {
                        ShowEventMessage();
                        Event = Events.Message;
                    }
                    break;

                case Events.Message:
                    if (Pad.IsConfirmPressed || Pad.IsCancelPressed)
                    {
                        ListSound.Add(SoundDecide);
                        Event = Events.None;
                        Aquarium.LoveFirst = DarkCloud2Aquarium.NoFish;
                        Aquarium.ElectricFish = DarkCloud2Aquarium.NoFish;
                        StartMode(Modes.View);
                    }
                    break;
            }
        }

        private void ChangeFish()
        {
            if (Aquarium.LoveFirst != DarkCloud2Aquarium.NoFish)
            {
                FirstName = DarkCloud2Aquarium.GetFishName(Aquarium.ArrayFish[Aquarium.LoveFirst].Slot, ItemTable);
                SecondName = DarkCloud2Aquarium.GetFishName(Aquarium.ArrayFish[Aquarium.LoveSecond].Slot, ItemTable);
                Aquarium.Combine();
                View.IsLoveShown = false;
                return;
            }

            int ShockedFish = Aquarium.ElectricFish;
            Aquarium.ReloadFish();
            Aquarium.ElectricFish = ShockedFish;
        }

        private void ShowEventMessage()
        {
            if (Aquarium.LoveFirst == DarkCloud2Aquarium.NoFish)
            {
                Dialog.OpenNotice(ActionCommandWindow.Fill(Messages.GetText(MessageElectric), FirstName, 0), MiddleAnchor);
                return;
            }

            string ChildName = DarkCloud2Aquarium.GetFishName(Aquarium.ArrayFish[Aquarium.LoveFirst].Slot, ItemTable);
            Dialog.OpenNotice(FillThree(Messages.GetText(MessageBorn), FirstName, SecondName, ChildName), MiddleAnchor);
            ListSound.Add(SoundParameterUp);
        }

        private static string FillThree(string Message, string Name, string OtherName, string ThirdName)
        {
            return ActionCommandWindow.Fill(Message, Name, OtherName, 0, 0).Replace(ActionCommandWindow.ThirdNamePlace.ToString(), ThirdName);
        }

        private Commands[] GetCommands()
        {
            if (Aquarium.Tank == DarkCloud2PartyFishing.TankFirst)
            {
                return ArrayFirstCommand;
            }

            return ArrayOtherCommand;
        }

        /// <summary>
        /// The windows of a mode, and what starts with it.
        /// </summary>
        private void StartMode(Modes NewMode)
        {
            Mode = NewMode;
            Dialog.Close();
            IsHandShown = false;
            switch (Mode)
            {
                case Modes.Command:
                    List<DarkCloud2ItemCommand> ListCommand = new List<DarkCloud2ItemCommand>();
                    foreach (string ActiveLine in Messages.GetText(MessageCommands + Aquarium.Tank).Split('\n'))
                    {
                        ListCommand.Add(new DarkCloud2ItemCommand(ListCommand.Count, ActiveLine));
                    }

                    Dialog.OpenCommandsAt(ListCommand, CommandLeft, CommandTop, CommandCursor);
                    break;

                case Modes.FishInfo:
                    IsHandShown = true;
                    break;

                case Modes.FoodSelect:
                    Aquarium.Food = null;
                    View.IsDropLineShown = false;
                    OpenFoodList();
                    break;

                case Modes.FoodPlace:
                    View.IsDropLineShown = true;
                    break;

                case Modes.FoodWait:
                    View.IsDropLineShown = false;
                    Aquarium.Food.Drop(Aquarium.AquariumRandom);
                    FoodTime = FoodFrames;
                    break;

                case Modes.NameGuide:
                    Dialog.OpenNotice(Messages.GetText(MessageNameGuide), GuideAnchor);
                    break;

                case Modes.NameSelect:
                    Dialog.OpenNotice(Messages.GetText(MessageNameSelect), GuideAnchor);
                    IsHandShown = true;
                    break;

                case Modes.NameBlocked:
                    Dialog.OpenNotice(Messages.GetText(MessageNameBlocked), GuideAnchor);
                    break;

                case Modes.TakeOut:
                    Dialog.OpenNotice(Messages.GetText(MessageTakeOut), GuideAnchor);
                    IsHandShown = true;
                    break;

                case Modes.MoveSelect:
                    Dialog.OpenNotice(Messages.GetText(MessageMove), GuideAnchor);
                    IsHandShown = true;
                    break;

                case Modes.MoveTank:
                    Dialog.OpenChoice(Messages.GetText(MessageMoveTank + Aquarium.Tank), 1, 2, 0, MiddleAnchor, true);
                    break;

                case Modes.SwitchTank:
                    Dialog.OpenChoice(Messages.GetText(MessageSwitch + Aquarium.Tank), 1, 2, 0, MiddleAnchor, true);
                    break;
            }
        }

        /// <summary>
        /// A notice about the fish chosen, and what comes after it.
        /// </summary>
        private void StartNotice(Modes NoticeMode, string Text)
        {
            StartMode(NoticeMode);
            Dialog.OpenNotice(Text, MiddleAnchor);
            ListSound.Add(SoundCancel);
        }

        /// <summary>
        /// SetQuestionId's bait list: each bait with how many the party has; the electric worm only when it has one.
        /// </summary>
        private void OpenFoodList()
        {
            ListShownFood.Clear();
            string Text = Messages.GetText(MessageFood).Split('\n')[0];
            foreach (DarkCloud2AquariumFood.FoodRow ActiveRow in DarkCloud2AquariumFood.ArrayFood)
            {
                int Count = Bag.GetCount(ActiveRow.ItemNumber);
                if (ActiveRow.ItemNumber == DarkCloud2AquariumFood.ItemElectricWorm && Count == 0)
                {
                    continue;
                }

                string Name = ItemTable.GetInfo(ActiveRow.ItemNumber).Name;
                while (Interface.Font.GetTextWidth(Name) < FoodNameWidth)
                {
                    Name += " ";
                }

                Text += "\n" + Name + "x" + Count.ToString().PadLeft(3);
                ListShownFood.Add(ActiveRow);
            }

            Dialog.OpenChoice(Text, 1, ListShownFood.Count, 0, MiddleAnchor, true);
        }

        private void StepMode()
        {
            if (Pad.IsAnyPressed())
            {
                NoticeTime = 0;
            }

            switch (Mode)
            {
                case Modes.View:
                    if (Pad.IsCancelPressed)
                    {
                        ListSound.Add(SoundCancel);
                        StartFade(true, FadeFrames, Color.Black);
                        Stage = Stages.Closing;
                    }
                    else if (Pad.IsMenuPressed || Pad.IsConfirmPressed)
                    {
                        ListSound.Add(SoundWindow);
                        StartMode(Modes.Command);
                    }
                    break;

                case Modes.Command:
                    StepCommand();
                    break;

                case Modes.FishInfo:
                    ReadFishChoice();
                    if (Pad.IsCancelPressed)
                    {
                        ReturnToCommands();
                    }
                    break;

                case Modes.FoodSelect:
                    StepFoodSelect();
                    break;

                case Modes.FoodPlace:
                    StepFoodPlace();
                    break;

                case Modes.FoodWait:
                    StepFoodWait();
                    break;

                case Modes.NameGuide:
                    StepNotice(Modes.NameSelect, SoundDecide);
                    break;

                case Modes.NameSelect:
                    StepNameSelect();
                    break;

                case Modes.NameBlocked:
                    StepNotice(Modes.NameSelect, SoundCancel);
                    break;

                case Modes.TakeOut:
                    StepTakeOut();
                    break;

                case Modes.TakeOutNotice:
                    StepNotice(Modes.TakeOut, SoundDecide);
                    break;

                case Modes.MoveSelect:
                    StepMoveSelect();
                    break;

                case Modes.MoveTank:
                    StepMoveTank();
                    break;

                case Modes.MoveNotice:
                    StepNotice(Modes.MoveTank, SoundDecide);
                    break;

                case Modes.SwitchTank:
                    StepSwitchTank();
                    break;
            }
        }

        private void StepNotice(Modes NextMode, int Sound)
        {
            if (Pad.IsConfirmPressed || Pad.IsCancelPressed)
            {
                ListSound.Add(Sound);
                StartMode(NextMode);
            }
        }

        private void ReturnToCommands()
        {
            ListSound.Add(SoundWindow);
            StartMode(Modes.Command);
        }

        private ActionCommandWindow.WindowResults UpdateDialog()
        {
            ActionCommandWindow.WindowResults Result = Dialog.Update(Pad.IsUpPressed, Pad.IsDownPressed, Pad.IsLeftPressed, Pad.IsRightPressed, Pad.IsConfirmPressed,
                Pad.IsCancelPressed);
            if (Result == ActionCommandWindow.WindowResults.Cursor)
            {
                ListSound.Add(SoundCursor);
            }

            return Result;
        }

        private void StepCommand()
        {
            ActionCommandWindow.WindowResults Result = UpdateDialog();
            CommandCursor = Dialog.Cursor;
            if (Result == ActionCommandWindow.WindowResults.Cancelled)
            {
                ListSound.Add(SoundCancel);
                StartMode(Modes.View);
                return;
            }

            if (Result != ActionCommandWindow.WindowResults.Chosen)
            {
                return;
            }

            Commands Chosen = GetCommands()[CommandCursor];
            if (Chosen != Commands.Feed && Chosen != Commands.SwitchTank && !SelectFirstFish())
            {
                ListSound.Add(SoundCancel);
                StartMode(Modes.Command);
                return;
            }

            ListSound.Add(SoundDecide);
            switch (Chosen)
            {
                case Commands.FishInfo:
                    StartMode(Modes.FishInfo);
                    break;

                case Commands.Feed:
                    StartMode(Modes.FoodSelect);
                    break;

                case Commands.Name:
                    StartMode(Modes.NameGuide);
                    break;

                case Commands.TakeOut:
                    StartMode(Modes.TakeOut);
                    break;

                case Commands.Move:
                    StartMode(Modes.MoveSelect);
                    break;

                case Commands.SwitchTank:
                    StartMode(Modes.SwitchTank);
                    break;
            }
        }

        /// <summary>
        /// InitSelFish: the hand on the tank's first fish, false without any.
        /// </summary>
        private bool SelectFirstFish()
        {
            IsHandPlaced = false;
            SelectedFish = DarkCloud2Aquarium.NoFish;
            SelectNextFish(1);
            return SelectedFish != DarkCloud2Aquarium.NoFish;
        }

        private void SelectNextFish(int Side)
        {
            int Place = SelectedFish;
            if (Place == DarkCloud2Aquarium.NoFish && Side < 0)
            {
                Place = 0;
            }

            SelectedFish = DarkCloud2Aquarium.NoFish;
            for (int F = 0; F < DarkCloud2Aquarium.PlaceCount; ++F)
            {
                Place = (Place + Side + DarkCloud2Aquarium.PlaceCount) % DarkCloud2Aquarium.PlaceCount;
                if (Aquarium.ArrayFish[Place] != null)
                {
                    SelectedFish = Place;
                    return;
                }
            }
        }

        private void ReadFishChoice()
        {
            int Side = 0;
            if (Pad.IsRightPressed)
            {
                Side = 1;
            }
            else if (Pad.IsLeftPressed)
            {
                Side = -1;
            }

            if (Side == 0)
            {
                return;
            }

            int OldFish = SelectedFish;
            SelectNextFish(Side);
            if (SelectedFish != OldFish)
            {
                ListSound.Add(SoundCursor);
            }
        }

        private void StepFoodSelect()
        {
            ActionCommandWindow.WindowResults Result = UpdateDialog();
            if (Result == ActionCommandWindow.WindowResults.Cancelled)
            {
                ReturnToCommands();
                return;
            }

            if (Result != ActionCommandWindow.WindowResults.Chosen)
            {
                return;
            }

            int FoodCursor = Dialog.Cursor;
            DarkCloud2AquariumFood.FoodRow Row = ListShownFood[FoodCursor];
            if (Bag.GetCount(Row.ItemNumber) <= 0)
            {
                ListSound.Add(SoundCancel);
                OpenFoodList();
                Dialog.Cursor = FoodCursor;
                return;
            }

            ListSound.Add(SoundDecide);
            Aquarium.Food = new DarkCloud2AquariumFood(Row);
            FoodItem = Row.ItemNumber;
            View.FoodModel = null;
            StartMode(Modes.FoodPlace);
        }

        private void StepFoodPlace()
        {
            Vector2 Move = View.GetGroundMove(Pad.StickX, Pad.StickY);
            Aquarium.Food.Carry(Move.X, Move.Y);
            if (Pad.IsCancelPressed)
            {
                ListSound.Add(SoundCancel);
                StartMode(Modes.FoodSelect);
            }
            else if (Pad.IsConfirmPressed)
            {
                ListSound.Add(SoundDecide);
                StartMode(Modes.FoodWait);
            }
        }

        private void StepFoodWait()
        {
            --FoodTime;
            if (Aquarium.Food != null && Aquarium.Food.ShownPosition.Y <= DarkCloud2AquariumFood.SunkHeight && (Pad.IsConfirmPressed || Pad.IsCancelPressed))
            {
                ListSound.Add(SoundCancel);
                Aquarium.Food = null;
            }

            if (FoodTime <= 0)
            {
                Aquarium.Food = null;
            }

            if (Aquarium.Food == null)
            {
                StartMode(Modes.View);
            }
        }

        private void StepNameSelect()
        {
            ReadFishChoice();
            if (Pad.IsCancelPressed)
            {
                ReturnToCommands();
                return;
            }

            if (!Pad.IsConfirmPressed)
            {
                return;
            }

            if (Aquarium.ArrayFish[SelectedFish].Data.IsNamed)
            {
                ListSound.Add(SoundCancel);
                StartMode(Modes.NameBlocked);
                return;
            }

            ListSound.Add(SoundDecide);
            int NamedFish = SelectedFish;
            StartMode(Modes.View);
            SelectedFish = NamedFish;
            StartFade(true, FadeFrames, Color.Black);
            Stage = Stages.LeavingForName;
        }

        private void StepTakeOut()
        {
            ReadFishChoice();
            if (Pad.IsCancelPressed)
            {
                ReturnToCommands();
                return;
            }

            if (!Pad.IsConfirmPressed)
            {
                return;
            }

            DarkCloud2AquariumFish Selected = Aquarium.ArrayFish[SelectedFish];
            int Empty = Bag.GetEmptySlot();
            if (Selected.Data.HasFlag(DarkCloud2Fish.FlagElectric))
            {
                StartNotice(Modes.TakeOutNotice, Messages.GetText(MessageElectricStays));
            }
            else if (Empty < 0)
            {
                StartNotice(Modes.TakeOutNotice, Messages.GetText(MessageNoRoom));
            }
            else
            {
                Aquarium.RemoveFish(SelectedFish);
                Bag.ArraySlot[Empty].Swap(Selected.Slot);
                ContinueWithFish(Modes.TakeOut);
            }
        }

        /// <summary>
        /// A fish left the tank: the next one is chosen, or the commands are back.
        /// </summary>
        private void ContinueWithFish(Modes NextMode)
        {
            if (SelectFirstFish())
            {
                ListSound.Add(SoundDecide);
                StartMode(NextMode);
            }
            else
            {
                ReturnToCommands();
            }
        }

        private void StepMoveSelect()
        {
            ReadFishChoice();
            if (Pad.IsCancelPressed)
            {
                ReturnToCommands();
                return;
            }

            if (!Pad.IsConfirmPressed)
            {
                return;
            }

            if (Aquarium.ArrayFish[SelectedFish].Data.HasFlag(DarkCloud2Fish.FlagElectric))
            {
                StartMode(Modes.MoveSelect);
                StartNotice(Modes.TakeOutNotice, Messages.GetText(MessageElectricStays));
                return;
            }

            ListSound.Add(SoundDecide);
            StartMode(Modes.MoveTank);
        }

        private void StepMoveTank()
        {
            ActionCommandWindow.WindowResults Result = UpdateDialog();
            if (Result == ActionCommandWindow.WindowResults.Cancelled)
            {
                ListSound.Add(SoundCancel);
                StartMode(Modes.MoveSelect);
                return;
            }

            if (Result != ActionCommandWindow.WindowResults.Chosen)
            {
                return;
            }

            int Tank = ArrayOtherTank[Aquarium.Tank][Dialog.Cursor];
            DarkCloud2AquariumFish Selected = Aquarium.ArrayFish[SelectedFish];
            if (Tank == DarkCloud2PartyFishing.TankBreed && !Bag.Fishing.CanBreed(Selected.Data))
            {
                StartNotice(Modes.MoveNotice, Messages.GetText(MessageSameSex + (int)Selected.Data.Sex));
                return;
            }

            if (Tank == DarkCloud2PartyFishing.TankBreed && Selected.Data.BreedFeedsLeft > 0)
            {
                StartNotice(Modes.MoveNotice, ActionCommandWindow.Fill(Messages.GetText(MessageTooYoung), string.Empty, Selected.Data.BreedFeedsLeft));
                return;
            }

            PartyBagSlot Place = Bag.Fishing.GetEmptyPlace(Tank);
            if (Place == null)
            {
                ListSound.Add(SoundCancel);
                StartMode(Modes.MoveTank);
                return;
            }

            Aquarium.RemoveFish(SelectedFish);
            DarkCloud2PartyFishing.MoveFish(Selected.Slot, Place, Day, Hour);
            ContinueWithFish(Modes.MoveSelect);
        }

        private void StepSwitchTank()
        {
            ActionCommandWindow.WindowResults Result = UpdateDialog();
            if (Result == ActionCommandWindow.WindowResults.Cancelled)
            {
                ReturnToCommands();
                return;
            }

            if (Result != ActionCommandWindow.WindowResults.Chosen)
            {
                return;
            }

            ListSound.Add(SoundDecide);
            NextTank = ArrayOtherTank[Aquarium.Tank][Dialog.Cursor];
            CommandCursor = 0;
            StartMode(Modes.View);
            StartFade(true, FadeFrames, Color.Black);
            Stage = Stages.LeavingTank;
        }

        private Vector2 GetScreenPlace(Vector3 Position)
        {
            Vector3 Screen = BrightSky2Interface.ProjectToScreen(Position, View.View, View.Projection);
            return new Vector2(Screen.X, Screen.Y * BrightSky2Interface.MenuHeight / BrightSky2Interface.ScreenHeight);
        }

        /// <summary>
        /// SelFishSetCursor: the hand follows the fish chosen.
        /// </summary>
        private void StepHand()
        {
            if (!IsHandShown || SelectedFish == DarkCloud2Aquarium.NoFish)
            {
                return;
            }

            Vector2 Goal = GetScreenPlace(Aquarium.ArrayFish[SelectedFish].Position) - new Vector2(HandLeft, HandRise);
            if (IsHandPlaced)
            {
                HandPlace += (Goal - HandPlace) / CursorEase;
            }
            else
            {
                HandPlace = Goal;
                IsHandPlaced = true;
            }
        }

        public void Draw(CustomSpriteBatch g, GameTime gameTime, AlphaTestEffect ModelEffect)
        {
            if (Stage == Stages.Naming)
            {
                NameBoard.Draw(g);
                return;
            }

            View.Draw(gameTime, ModelEffect, Aquarium);
            Interface.BeginMenu(g, false, Rectangle.Empty);
            DrawTitle(g);
            if (IsHandShown && SelectedFish != DarkCloud2Aquarium.NoFish)
            {
                PartyBagSlot Slot = Aquarium.ArrayFish[SelectedFish].Slot;
                Board.Draw(g, BoardLeft, BoardTop, Slot.Fish, DarkCloud2Aquarium.GetFishName(Slot, ItemTable));
                Window.DrawSelectCursor(g, (int)HandPlace.X, (int)HandPlace.Y, 2 * Time, FullAlpha);
            }

            DrawHelp(g);
            g.End();
            Dialog.Draw(g);
            if (NoticeTime > 0)
            {
                FishNotice.Draw(g);
            }

            float Cover = FadeTime / (float)FadeLength;
            if (!IsFadingOut)
            {
                Cover = 1f - Cover;
            }

            if (Cover > 0f)
            {
                Interface.BeginMenu(g, false, Rectangle.Empty);
                Interface.FillBox(g, 0, 0, BrightSky2Interface.ScreenWidth, BrightSky2Interface.MenuHeight, FadeColor * Cover);
                g.End();
            }
        }

        /// <summary>
        /// The tank's name on its plate.
        /// </summary>
        private void DrawTitle(CustomSpriteBatch g)
        {
            Interface.FillBox(g, TitlePlace.X + 10, TitlePlace.Y + 12, TitlePlace.Right - 8, TitlePlace.Bottom - 10, new Color(0, 255, 255) * 0.125f);
            Interface.DrawStretch(g, View.Sheet, TitlePlace.X, TitlePlace.Y, 36, TitlePlace.Height, 170, 0, 36, 76, Color.White);
            Interface.DrawStretch(g, View.Sheet, TitlePlace.X + 36, TitlePlace.Y, TitlePlace.Width - 72, TitlePlace.Height, 206, 0, 14, 76, Color.White);
            Interface.DrawStretch(g, View.Sheet, TitlePlace.Right - 36, TitlePlace.Y, 36, TitlePlace.Height, 220, 0, 36, 76, Color.White);
            string Title = Messages.GetText(MessageTitle + Aquarium.Tank);
            Interface.Font.DrawText(g, Title, TitlePlace.Center.X - Interface.Font.GetTextWidth(Title) / 2, TitlePlace.Center.Y - MessageFont.CellHeight / 2 + 2, FullAlpha,
                FullAlpha, FullAlpha, FullAlpha);
        }

        /// <summary>
        /// SetCtrlHelpId: the two buttons of the mode, on each side of the middle.
        /// </summary>
        private void DrawHelp(CustomSpriteBatch g)
        {
            if (Stage == Stages.LeavingTank || Stage == Stages.LeavingForName || Event != Events.None)
            {
                return;
            }

            int HelpNumber = MessageHelp;
            if (Mode == Modes.FoodPlace)
            {
                HelpNumber = MessageFoodHelp;
            }
            else if (Mode != Modes.View)
            {
                return;
            }

            string[] ArrayLine = Messages.GetText(HelpNumber).Split('\n');
            string LeftText = ConfirmKeyName + ArrayLine[0].Substring(ArrayLine[0].IndexOf(':'));
            string RightText = CancelKeyName + ArrayLine[1].Substring(ArrayLine[1].IndexOf(':'));
            int Middle = BrightSky2Interface.ScreenWidth / 2;
            Interface.Font.DrawText(g, LeftText, Middle - Interface.Font.GetTextWidth(LeftText) - HelpLeftGap, HelpTop, FullAlpha, FullAlpha, FullAlpha, FullAlpha);
            Interface.Font.DrawText(g, RightText, Middle + HelpRightGap, HelpTop, FullAlpha, FullAlpha, FullAlpha, FullAlpha);
        }

        public void Dispose()
        {
            View.Dispose();
        }
    }
}
