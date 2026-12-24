using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The menu of the title's Free Race (GyoraceMenu in menu/menuaqua.cpp): the fish are entered by their passwords or taken from a save, then up to six of
    /// them are made ready for the race.
    /// </summary>
    public class DarkCloud2FreeRaceMenu
    {
        public enum MenuResults { None, Started, Closed }

        private enum Steps
        {
            Commands, Full, NameFade, Name, Register, Tactics, Registered, Delete, DeleteAsk, DeleteRefused, CancelAsk, View, StartAsk, StartFade, LoadFade, Load,
            LoadedFade, Board, BoardAsk, BoardEntered, BoardLeaveAsk
        }

        private const int CommandPassword = 0;
        private const int CommandLoad = 1;
        private const int CommandRegister = 2;
        private const int CommandDelete = 3;
        private const int CommandCancelEntry = 4;
        private const int CommandView = 5;
        private const int CommandStart = 6;

        private const int MessageCancelAsk = 5010;
        private const int MessageEnterAsk = 5011;
        private const int MessageDeleteRefused = 5013;
        private const int MessageFull = 5014;
        private const int MessageRegistered = 5015;
        private const int MessageStartAsk = 5016;
        private const int MessageShownTactics = 5018;
        private const int MessageTactics = 5019;
        private const int MessageFirstTactics = 5020;
        private const int MessageCommands = 5030;
        private const int MessageLeaveAsk = 5036;
        private const int MessageDeleteAsk = 5105;
        private const int MessageEntered = 4114;

        /// <summary>
        /// Mitouroku: a place without a fish.
        /// </summary>
        private const string EmptyName = "  None";
        private const int ChoiceNo = 1;
        private const int SoundCursor = 0;
        private const int SoundDecide = 1;
        private const int SoundCancel = 5;

        private const int CloseFrames = 40;
        private const int NameBackFrames = 20;
        private const int LoadBackFrames = 30;

        private const int CommandLeft = 12;
        private const int CommandTop = 76;
        private const int EntrantTitleLeft = 278;
        private const int EntrantTitleTop = 30;
        private const int EntrantTitleWidth = 168;
        private const int EntrantLabelLeft = 305;
        private const int EntrantLabelTop = 42;
        private const int EntrantDrop = 24;
        private const int EntrantTextLeft = 278;
        private const int EntrantTextTop = 108;
        private const int EntrantLineLeft = 266;
        private const int EntrantLineTop = 126;
        private const int EntrantLineWidth = 220;
        private const int EntrantHandLeft = 240;
        private const int EntrantHandTop = 110;

        private const int ListTitleLeft = 13;
        private const int ListTitleTop = 26;
        private const int ListTitleWidth = 234;
        private const int ListLabelLeft = 28;
        private const int ListLabelTop = 40;
        private const int ShownRowCount = 9;
        private const int PageRowCount = 8;
        private const int LongMove = 3;
        private const int RowDrop = 26;
        private const int RowTop = 112;
        private const int RowTextLeft = 50;
        private const int RowLineLeft = 34;
        private const int RowLineTop = 21;
        private const int RowLineWidth = 186;
        private const int HandLeft = 12;
        private const int HandTop = 114;
        private const int BarHeight = 37;
        private const float BarStep = 4.125f;
        private const float ListRate = 3.5f;
        private const float HandRate = 3.6f;
        private const float BarRate = 4f;
        private const float SlideSnap = 3f;
        private const float BarSnap = 2f;

        private const int TacticsLeft = 224;
        private const int TacticsTop = 24;
        private const int TacticsTextLeft = 22;
        private const int TacticsTextTop = 20;
        private const int TacticsWidthOver = 44;
        private const int TacticsHeightOver = 36;
        private const int FishBoardLeft = 101;
        private const int FishBoardTop = 274;
        private const int FullAlpha = 128;

        private static readonly Rectangle EntrantPlace = new Rectangle(250, 82, 250, 190);
        private static readonly Rectangle EntrantLabelSource = new Rectangle(0, 158, 116, 24);
        private static readonly Rectangle ListPlace = new Rectangle(20, 84, 228, 280);
        private static readonly Rectangle ListLabelSource = new Rectangle(0, 210, 202, 26);
        private static readonly Rectangle LineClip = new Rectangle(20, 102, 264, 254);
        private static readonly Rectangle TextClip = new Rectangle(20, 109, 190, 235);
        private static readonly Vector2 MiddleAnchor = new Vector2(0.5f, 0.5f);

        private readonly BrightSky2Interface Interface;
        private readonly MessageWindow Window;
        private readonly MenuMessageBank Messages;
        private readonly SphedaTourFrame Frame;
        private readonly DarkCloud2NameBoard NameBoard;
        private readonly BrightSky2SaveMenu SaveMenu;
        private readonly ActionItemMenu Board;
        private readonly DarkCloud2FishBoard FishBoard;
        private readonly DarkCloud2ItemTable ItemTable;
        private readonly BrightSky2Extras Extras;
        private readonly DarkCloud2RaceRoster Roster;
        private readonly ActionCommandWindow CommandList;
        private readonly ActionCommandWindow Dialog;
        private readonly List<DarkCloud2ItemCommand> ListCommand;

        /// <summary>
        /// The fish of the save read last that were not entered yet.
        /// </summary>
        private readonly PartyBag LoadedBag;
        private readonly List<OwnedWeapon> ListNoWeapon;
        public readonly List<int> ListSound;
        private Steps Step;
        private int Command;
        private int FadeTime;
        private int FadeLength;
        private bool IsFadeOut;
        private int Selected;
        private int FirstShown;
        private float ListShift;
        private float BarPlace;
        private float HandPlace;
        private int HandTime;

        /// <summary>
        /// The place in the race the hand is on, or the one a fish was just put in.
        /// </summary>
        private int Entrant;
        public bool IsOpen;

        public DarkCloud2FreeRaceMenu(BrightSky2Interface Interface, MessageWindow Window, MenuMessageBank Messages, SphedaTourFrame Frame, DarkCloud2NameBoard NameBoard,
            BrightSky2SaveMenu SaveMenu, ActionItemMenu Board, DarkCloud2FishBoard FishBoard, DarkCloud2ItemTable ItemTable, BrightSky2Extras Extras,
            List<string> ListLoadError)
        {
            this.Interface = Interface;
            this.Window = Window;
            this.Messages = Messages;
            this.Frame = Frame;
            this.NameBoard = NameBoard;
            this.SaveMenu = SaveMenu;
            this.Board = Board;
            this.FishBoard = FishBoard;
            this.ItemTable = ItemTable;
            this.Extras = Extras;
            Roster = Extras.Roster;
            CommandList = new ActionCommandWindow(Interface, Window, ListLoadError);
            Dialog = new ActionCommandWindow(Interface, Window, ListLoadError);
            ListCommand = new List<DarkCloud2ItemCommand>();
            string[] ArrayCommandText = Messages.GetText(MessageCommands).Split('\n');
            for (int C = 0; C < ArrayCommandText.Length; ++C)
            {
                ListCommand.Add(new DarkCloud2ItemCommand(C, ArrayCommandText[C]));
            }

            LoadedBag = new PartyBag();
            ListNoWeapon = new List<OwnedWeapon>();
            ListSound = new List<int>();
            Step = Steps.Commands;
            Command = CommandPassword;
            FadeTime = 0;
            FadeLength = 0;
            IsFadeOut = false;
            Selected = 0;
            FirstShown = 0;
            ListShift = 0f;
            BarPlace = 0f;
            HandPlace = HandTop;
            HandTime = 0;
            Entrant = 0;
            IsOpen = false;
        }

        public void Open()
        {
            IsOpen = true;
            Command = CommandPassword;
            Selected = 0;
            FirstShown = 0;
            PlaceList();
            HandPlace = HandTop;
            Dialog.Close();
            StartFade(false, 0);
            OpenCommands();
        }

        private void OpenCommands()
        {
            Step = Steps.Commands;
            CommandList.OpenCommandsAt(ListCommand, CommandLeft, CommandTop, Command);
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

        private void Ask(Steps AskStep, string Text)
        {
            Step = AskStep;
            Dialog.OpenAsk(Text, ChoiceNo);
        }

        private void ShowNotice(Steps NoticeStep, string Text)
        {
            Step = NoticeStep;
            Dialog.OpenNotice(Text);
        }

        /// <summary>
        /// A menu's message with a fish's name in it.
        /// </summary>
        private string GetText(int MessageNumber, PartyBagSlot NamedFish)
        {
            return ActionCommandWindow.Fill(Messages.GetText(MessageNumber), GetName(NamedFish), 0);
        }

        /// <summary>
        /// The name of the fish of a place, which may be empty or null.
        /// </summary>
        private string GetName(PartyBagSlot NamedFish)
        {
            if (NamedFish == null || NamedFish.IsEmpty)
            {
                return EmptyName;
            }

            return DarkCloud2Aquarium.GetFishName(NamedFish, ItemTable);
        }

        public MenuResults Update(VillageMenuPad Pad)
        {
            ListSound.Clear();
            ++HandTime;
            FadeTime = Math.Min(FadeLength, FadeTime + 1);
            StepList();
            switch (Step)
            {
                case Steps.Commands:
                    return UpdateCommands(Pad);

                case Steps.NameFade:
                    if (IsFadeDone())
                    {
                        Step = Steps.Name;
                        NameBoard.OpenFish();
                    }
                    break;

                case Steps.Name:
                    UpdateName(Pad);
                    break;

                case Steps.Register:
                case Steps.Delete:
                    UpdateList(Pad);
                    break;

                case Steps.View:
                    UpdateView(Pad);
                    break;

                case Steps.StartFade:
                    if (IsFadeDone())
                    {
                        IsOpen = false;
                        return MenuResults.Started;
                    }
                    break;

                case Steps.LoadFade:
                    if (IsFadeDone())
                    {
                        Step = Steps.Load;
                        SaveMenu.OpenFish(ItemTable);
                    }
                    break;

                case Steps.Load:
                    UpdateLoad(Pad);
                    break;

                case Steps.LoadedFade:
                    if (IsFadeDone())
                    {
                        Step = Steps.Board;
                    }
                    break;

                case Steps.Board:
                    UpdateBoard(Pad);
                    break;

                default:
                    UpdateDialog(Pad);
                    break;
            }

            return MenuResults.None;
        }

        /// <summary>
        /// CalcMenu1: the list, its bar and the hand go a part of the way left on each frame.
        /// </summary>
        private void StepList()
        {
            ListShift = Slide(ListShift, FirstShown * RowDrop, ListRate, SlideSnap);
            BarPlace = Slide(BarPlace, FirstShown * BarStep, BarRate, BarSnap);
            HandPlace = Slide(HandPlace, HandTop + (Selected - FirstShown) * RowDrop, HandRate, SlideSnap);
        }

        private static float Slide(float Place, float Goal, float Rate, float Snap)
        {
            if (Math.Abs(Goal - Place) <= Snap)
            {
                return Goal;
            }

            return Place + (Goal - Place) / Rate;
        }

        /// <summary>
        /// The list is at once where it goes: after a page, and when it shows.
        /// </summary>
        private void PlaceList()
        {
            ListShift = FirstShown * RowDrop;
            BarPlace = FirstShown * BarStep;
        }

        private MenuResults UpdateCommands(VillageMenuPad Pad)
        {
            ActionCommandWindow.WindowResults Answer = CommandList.Update(Pad.IsUpPressed, Pad.IsDownPressed, false, false, Pad.IsConfirmPressed, Pad.IsCancelPressed);
            Command = CommandList.Cursor;
            if (Answer == ActionCommandWindow.WindowResults.Cursor)
            {
                ListSound.Add(SoundCursor);
            }
            else if (Answer == ActionCommandWindow.WindowResults.Cancelled)
            {
                ListSound.Add(SoundCancel);
                IsOpen = false;
                return MenuResults.Closed;
            }
            else if (Answer == ActionCommandWindow.WindowResults.Chosen)
            {
                // The commands stay on the screen under the questions.
                OpenCommands();
                RunCommand();
            }

            return MenuResults.None;
        }

        private void RunCommand()
        {
            int Sound = SoundDecide;
            switch (Command)
            {
                case CommandPassword:
                    if (Roster.GetEmptyPlace() == DarkCloud2RaceRoster.NoFish)
                    {
                        Sound = SoundCancel;
                        ShowNotice(Steps.Full, Messages.GetText(MessageFull));
                        break;
                    }

                    Step = Steps.NameFade;
                    StartFade(true, CloseFrames);
                    break;

                case CommandLoad:
                    Step = Steps.LoadFade;
                    StartFade(true, CloseFrames);
                    break;

                case CommandRegister:
                    Step = Steps.Register;
                    PlaceList();
                    break;

                case CommandDelete:
                    Step = Steps.Delete;
                    PlaceList();
                    break;

                case CommandCancelEntry:
                    if (!Roster.HasEntrant())
                    {
                        Sound = SoundCancel;
                        break;
                    }

                    Ask(Steps.CancelAsk, Messages.GetText(MessageCancelAsk));
                    break;

                case CommandView:
                    Step = Steps.View;
                    Entrant = 0;
                    break;

                case CommandStart:
                    if (!Roster.HasEntrant())
                    {
                        Sound = SoundCancel;
                        break;
                    }

                    Ask(Steps.StartAsk, Messages.GetText(MessageStartAsk));
                    break;
            }

            ListSound.Add(Sound);
        }

        private void UpdateName(VillageMenuPad Pad)
        {
            NameBoard.ListSound.Clear();
            DarkCloud2NameBoard.BoardResults Result = NameBoard.Update(Pad);
            ListSound.AddRange(NameBoard.ListSound);
            if (Result == DarkCloud2NameBoard.BoardResults.None)
            {
                return;
            }

            if (Result == DarkCloud2NameBoard.BoardResults.Named)
            {
                EnterFish(NameBoard.EnteredFish);
            }

            StartFade(false, NameBackFrames);
            OpenCommands();
        }

        /// <summary>
        /// Moves a fish to the first empty place of the list, which is kept at once.
        /// </summary>
        private void EnterFish(PartyBagSlot NewFish)
        {
            Roster.ArrayFish[Roster.GetEmptyPlace()].Swap(NewFish);
            Extras.Write();
        }

        private void UpdateList(VillageMenuPad Pad)
        {
            int OldSelected = Selected;
            Selected = MathHelper.Clamp(Selected + Pad.GetLineStep(PageRowCount), 0, DarkCloud2RaceRoster.FishCount - 1);
            FirstShown = MathHelper.Clamp(FirstShown, Selected - ShownRowCount + 1, Selected);
            if (Selected != OldSelected)
            {
                ListSound.Add(SoundCursor);
            }

            if (Math.Abs(Selected - OldSelected) > LongMove)
            {
                PlaceList();
            }

            if (Pad.IsCancelPressed)
            {
                ListSound.Add(SoundCancel);
                OpenCommands();
            }
            else if (Pad.IsConfirmPressed && Step == Steps.Register)
            {
                RegisterFish();
            }
            else if (Pad.IsConfirmPressed)
            {
                DeleteFish();
            }
        }

        private void RegisterFish()
        {
            Entrant = Roster.GetEntrantOf(DarkCloud2RaceRoster.NoFish);
            if (Entrant == DarkCloud2RaceRoster.NoFish || Roster.ArrayFish[Selected].IsEmpty || Roster.GetEntrantOf(Selected) != DarkCloud2RaceRoster.NoFish)
            {
                ListSound.Add(SoundCancel);
                return;
            }

            ListSound.Add(SoundDecide);
            Roster.ArrayEntrant[Entrant] = Selected;
            Roster.ArrayTactics[Entrant] = 0;
            string[] ArrayLine = Messages.GetText(MessageTactics).Split('\n');
            string TacticsText = ArrayLine[0];
            for (int T = 0; T < DarkCloud2RaceSwimmer.TacticCount; ++T)
            {
                string TankText = ArrayLine[T + 1].TrimEnd(ActionCommandWindow.NamePlace, ActionCommandWindow.SecondNamePlace, ActionCommandWindow.ThirdNamePlace);
                TacticsText += "\n" + TankText + Messages.GetText(MessageFirstTactics + T);
            }

            Step = Steps.Tactics;
            Dialog.OpenChoice(TacticsText, 1, DarkCloud2RaceSwimmer.TacticCount, 0, MiddleAnchor, true);
        }

        private void DeleteFish()
        {
            PartyBagSlot DeletedFish = Roster.ArrayFish[Selected];
            if (DeletedFish.IsEmpty)
            {
                ListSound.Add(SoundCancel);
            }
            else if (Roster.GetEntrantOf(Selected) != DarkCloud2RaceRoster.NoFish)
            {
                ListSound.Add(SoundCancel);
                ShowNotice(Steps.DeleteRefused, GetText(MessageDeleteRefused, DeletedFish));
            }
            else
            {
                ListSound.Add(SoundDecide);
                Ask(Steps.DeleteAsk, GetText(MessageDeleteAsk, DeletedFish));
            }
        }

        private void UpdateView(VillageMenuPad Pad)
        {
            int OldEntrant = Entrant;
            if (Pad.IsUpPressed)
            {
                Entrant = Math.Max(0, Entrant - 1);
            }
            else if (Pad.IsDownPressed)
            {
                Entrant = Math.Min(DarkCloud2RaceRoster.EntrantCount - 1, Entrant + 1);
            }

            if (Entrant != OldEntrant)
            {
                ListSound.Add(SoundCursor);
            }

            if (Pad.IsCancelPressed)
            {
                ListSound.Add(SoundCancel);
                OpenCommands();
            }
        }

        private void UpdateLoad(VillageMenuPad Pad)
        {
            BrightSky2SaveMenu.MenuResults Result = SaveMenu.Update(Pad);
            ListSound.AddRange(SaveMenu.ListSound);
            if (Result == BrightSky2SaveMenu.MenuResults.Closed)
            {
                StartFade(false, LoadBackFrames);
                OpenCommands();
            }
            else if (Result == BrightSky2SaveMenu.MenuResults.Read)
            {
                foreach (PartyBagSlot ActiveSlot in LoadedBag.ArraySlot)
                {
                    ActiveSlot.Clear();
                }

                for (int F = 0; F < Math.Min(SaveMenu.ListFish.Count, LoadedBag.ArraySlot.Length); ++F)
                {
                    LoadedBag.ArraySlot[F].Swap(SaveMenu.ListFish[F]);
                }

                SaveMenu.Close();
                Board.OpenShop();
                Board.IsSelecting = true;
                Step = Steps.LoadedFade;
                PlaceList();
                StartFade(false, LoadBackFrames);
            }
        }

        /// <summary>
        /// The fish under the hand on the board, null on an empty cell.
        /// </summary>
        private PartyBagSlot GetBoardFish()
        {
            List<int> ListFishSlot = ActionItemMenu.GetBoardItems(LoadedBag);
            if (Board.Cursor >= ListFishSlot.Count)
            {
                return null;
            }

            return LoadedBag.ArraySlot[ListFishSlot[Board.Cursor]];
        }

        private void UpdateBoard(VillageMenuPad Pad)
        {
            int FishCount = ActionItemMenu.GetBoardItems(LoadedBag).Count;
            ActionItemMenu.MenuResults Result = Board.Update(0, FishCount, Pad.IsLeftPressed, Pad.IsRightPressed, Pad.IsUpPressed, Pad.IsDownPressed,
                Pad.IsConfirmPressed, Pad.IsCancelPressed, 0, false);
            switch (Result)
            {
                case ActionItemMenu.MenuResults.Cursor:
                    ListSound.Add(SoundCursor);
                    break;

                case ActionItemMenu.MenuResults.Refused:
                    ListSound.Add(SoundCancel);
                    break;

                case ActionItemMenu.MenuResults.Close:
                    ListSound.Add(SoundCancel);
                    Ask(Steps.BoardLeaveAsk, Messages.GetText(MessageLeaveAsk));
                    break;

                case ActionItemMenu.MenuResults.Select:
                    if (Roster.GetEmptyPlace() == DarkCloud2RaceRoster.NoFish)
                    {
                        ListSound.Add(SoundCancel);
                        break;
                    }

                    ListSound.Add(SoundDecide);
                    Ask(Steps.BoardAsk, GetText(MessageEnterAsk, GetBoardFish()));
                    break;
            }
        }

        private void UpdateDialog(VillageMenuPad Pad)
        {
            ActionCommandWindow.WindowResults Answer = Dialog.Update(Pad.IsUpPressed, Pad.IsDownPressed, Pad.IsLeftPressed, Pad.IsRightPressed, Pad.IsConfirmPressed,
                Pad.IsCancelPressed);
            switch (Answer)
            {
                case ActionCommandWindow.WindowResults.Cursor:
                    ListSound.Add(SoundCursor);
                    break;

                case ActionCommandWindow.WindowResults.No:
                case ActionCommandWindow.WindowResults.Cancelled:
                    ListSound.Add(SoundCancel);
                    LeaveDialog();
                    break;

                case ActionCommandWindow.WindowResults.Closed:
                    ListSound.Add(SoundDecide);
                    LeaveDialog();
                    break;

                case ActionCommandWindow.WindowResults.Chosen:
                    ListSound.Add(SoundDecide);
                    Roster.ArrayTactics[Entrant] = Dialog.Cursor;
                    ShowNotice(Steps.Registered, GetText(MessageRegistered, Roster.GetEntrant(Entrant)));
                    break;

                case ActionCommandWindow.WindowResults.Yes:
                    ListSound.Add(SoundDecide);
                    AcceptQuestion();
                    break;
            }
        }

        /// <summary>
        /// Back to where the question or the notice was shown from.
        /// </summary>
        private void LeaveDialog()
        {
            switch (Step)
            {
                case Steps.Tactics:
                case Steps.Registered:
                    Step = Steps.Register;
                    break;

                case Steps.DeleteAsk:
                case Steps.DeleteRefused:
                    Step = Steps.Delete;
                    break;

                case Steps.BoardAsk:
                case Steps.BoardEntered:
                case Steps.BoardLeaveAsk:
                    Step = Steps.Board;
                    break;

                default:
                    OpenCommands();
                    break;
            }
        }

        private void AcceptQuestion()
        {
            switch (Step)
            {
                case Steps.DeleteAsk:
                    Roster.ArrayFish[Selected].Clear();
                    Extras.Write();
                    Step = Steps.Delete;
                    break;

                case Steps.CancelAsk:
                    Roster.ClearEntrants();
                    OpenCommands();
                    break;

                case Steps.StartAsk:
                    Step = Steps.StartFade;
                    StartFade(true, CloseFrames);
                    break;

                case Steps.BoardAsk:
                    PartyBagSlot NewFish = GetBoardFish();
                    ShowEmptyPlace();
                    ShowNotice(Steps.BoardEntered, GetText(MessageEntered, NewFish));
                    EnterFish(NewFish);
                    break;

                case Steps.BoardLeaveAsk:
                    OpenCommands();
                    break;
            }
        }

        /// <summary>
        /// ForceSetGyoList: the list goes to the place the new fish takes, and the hand stays in sight.
        /// </summary>
        private void ShowEmptyPlace()
        {
            int EmptyPlace = Roster.GetEmptyPlace();
            FirstShown = MathHelper.Clamp(FirstShown, EmptyPlace - ShownRowCount + 1, EmptyPlace);
            Selected = MathHelper.Clamp(Selected, FirstShown, FirstShown + ShownRowCount - 1);
            PlaceList();
        }

        private bool IsBoardShown()
        {
            return Step == Steps.LoadedFade || Step == Steps.Board || Step == Steps.BoardAsk || Step == Steps.BoardEntered || Step == Steps.BoardLeaveAsk;
        }

        private bool IsListShown()
        {
            return Step == Steps.Register || Step == Steps.Tactics || Step == Steps.Registered || Step == Steps.Delete || Step == Steps.DeleteAsk
                || Step == Steps.DeleteRefused || IsBoardShown();
        }

        /// <summary>
        /// GyoraceMenuDraw, over the picture of the tent.
        /// </summary>
        public void Draw(CustomSpriteBatch g)
        {
            if (Step == Steps.Name)
            {
                NameBoard.Draw(g);
                return;
            }

            if (Step == Steps.Load)
            {
                SaveMenu.Draw(g);
                return;
            }

            DrawEntrants(g);
            if (IsListShown())
            {
                DrawList(g);
            }
            else
            {
                CommandList.IsHandShown = Step != Steps.View && Step != Steps.Full;
                CommandList.Draw(g);
            }

            if (Step == Steps.View)
            {
                DrawView(g);
            }
            else if (IsBoardShown())
            {
                Board.DrawShopBoard(g, ListNoWeapon, LoadedBag, ItemTable, false);
                PartyBagSlot BoardFish = GetBoardFish();
                if (BoardFish != null && Step != Steps.LoadedFade && Step != Steps.BoardEntered)
                {
                    DrawFishBoard(g, BoardFish);
                }

                if (Step == Steps.Board)
                {
                    Board.DrawShopCursor(g);
                }
            }

            Dialog.Draw(g);
            DrawFade(g);
        }

        private void DrawEntrants(CustomSpriteBatch g)
        {
            Interface.BeginMenu(g, false, Rectangle.Empty);
            Frame.DrawSmallTitle(g, EntrantTitleLeft, EntrantTitleTop, EntrantTitleWidth);
            Frame.DrawPicture(g, EntrantLabelSource, EntrantLabelLeft, EntrantLabelTop, Color.White);
            Frame.DrawList(g, EntrantPlace);
            for (int E = 0; E < DarkCloud2RaceRoster.EntrantCount; ++E)
            {
                Frame.DrawLine(g, EntrantLineLeft, EntrantLineTop + E * EntrantDrop, EntrantLineWidth);
                DrawText(g, (E + 1) + "." + GetName(Roster.GetEntrant(E)), EntrantTextLeft, EntrantTextTop + E * EntrantDrop);
            }

            g.End();
        }

        private void DrawText(CustomSpriteBatch g, string Text, int X, int Y)
        {
            Interface.Font.DrawText(g, Text, X, Y, FullAlpha, FullAlpha, FullAlpha, FullAlpha);
        }

        private void DrawList(CustomSpriteBatch g)
        {
            Interface.BeginMenu(g, false, Rectangle.Empty);
            Frame.DrawLargeTitle(g, ListTitleLeft, ListTitleTop, ListTitleWidth);
            Frame.DrawPicture(g, ListLabelSource, ListLabelLeft, ListLabelTop, Color.White);
            Frame.DrawBarList(g, ListPlace, (int)BarPlace, BarHeight);
            g.End();

            Interface.BeginMenu(g, false, LineClip);
            for (int F = 0; F < DarkCloud2RaceRoster.FishCount; ++F)
            {
                int LineTop = GetRowTop(F) + RowLineTop;
                if (LineTop >= LineClip.Top && LineTop < LineClip.Bottom)
                {
                    Frame.DrawLine(g, RowLineLeft, LineTop, RowLineWidth);
                }
            }

            g.End();
            Interface.BeginMenu(g, false, TextClip);
            for (int F = 0; F < DarkCloud2RaceRoster.FishCount; ++F)
            {
                int TextTop = GetRowTop(F);
                if (TextTop > TextClip.Top - RowDrop && TextTop < TextClip.Bottom)
                {
                    DrawText(g, GetName(Roster.ArrayFish[F]), RowTextLeft, TextTop);
                }
            }

            g.End();
            if (!IsBoardShown())
            {
                Interface.BeginMenu(g, false, Rectangle.Empty);
                Window.DrawSelectCursor(g, HandLeft, (int)HandPlace, HandTime, FullAlpha);
                g.End();
            }
        }

        private int GetRowTop(int FishNumber)
        {
            return RowTop + FishNumber * RowDrop - (int)ListShift;
        }

        /// <summary>
        /// The tank a fish of the race was made ready in, beside its line, and the board of what it can do.
        /// </summary>
        private void DrawView(CustomSpriteBatch g)
        {
            PartyBagSlot ShownFish = Roster.GetEntrant(Entrant);
            string TacticsName = string.Empty;
            if (ShownFish != null)
            {
                TacticsName = Messages.GetText(MessageFirstTactics + Roster.ArrayTactics[Entrant]);
            }

            Interface.BeginMenu(g, false, Rectangle.Empty);
            Window.DrawSelectCursor(g, EntrantHandLeft, EntrantHandTop + Entrant * EntrantDrop, HandTime, FullAlpha);
            string[] ArrayLine = ActionCommandWindow.Fill(Messages.GetText(MessageShownTactics), TacticsName, 0).Split('\n');
            int TextWidth = 0;
            foreach (string ActiveLine in ArrayLine)
            {
                TextWidth = Math.Max(TextWidth, Interface.Font.GetTextWidth(ActiveLine));
            }

            Rectangle Place = new Rectangle(TacticsLeft, TacticsTop + Entrant * EntrantDrop, TextWidth + TacticsWidthOver,
                ArrayLine.Length * MessageFont.LineHeight + TacticsHeightOver);
            Window.DrawVersatile1(g, Place, 1f, FullAlpha);
            for (int L = 0; L < ArrayLine.Length; ++L)
            {
                DrawText(g, ArrayLine[L], Place.X + TacticsTextLeft, Place.Y + TacticsTextTop + L * MessageFont.LineHeight);
            }

            g.End();
            if (ShownFish != null)
            {
                DrawFishBoard(g, ShownFish);
            }
        }

        private void DrawFishBoard(CustomSpriteBatch g, PartyBagSlot ShownFish)
        {
            Interface.BeginMenu(g, false, Rectangle.Empty);
            FishBoard.Draw(g, FishBoardLeft, FishBoardTop, ShownFish.Fish, GetName(ShownFish));
            g.End();
        }

        private void DrawFade(CustomSpriteBatch g)
        {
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
    }
}
