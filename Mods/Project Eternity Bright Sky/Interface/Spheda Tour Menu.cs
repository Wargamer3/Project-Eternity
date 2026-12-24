using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The menu of the nine holes of Spheda (SphidaMenu): the records, and the way to play, to clear one of them or to go back to the title.
    /// </summary>
    public class SphedaTourMenu
    {
        public enum MenuResults { None, Started, Closed }

        private enum Steps { Commands, NameFade, Name, Clear, ClearAsk, QuitAsk, StartFade, QuitFade }

        private const int MessageCommands = 5100;
        private const int MessageClearAsk = 5105;
        private const int MessageQuitAsk = 3160;
        private const int CommandPlay = 0;
        private const int CommandClear = 1;
        private const int CommandQuit = 2;
        private const int ChoiceNo = 1;
        private const int SoundCursor = 0;
        private const int SoundDecide = 1;
        private const int SoundCancel = 5;

        private const int OpenFrames = 40;
        private const int BackFrames = 20;
        private const int CloseFrames = 30;
        private const float TileSpeed = 0.5f;
        private const float TileSize = 256f;

        private const int CommandLeft = 256;
        private const int CommandTop = 52;
        private const int TitleLeft = 24;
        private const int TitleTop = 26;
        private const int TitleWidth = 222;
        private const int TitleTextLeft = 45;
        private const int TitleTextTop = 41;
        private const int LabelLeft = 70;
        private const int LabelTop = 98;
        private const int LabelWidth = 134;
        private const int LabelTextLeft = 98;
        private const int LabelTextTop = 109;

        private const int ShownRowCount = 8;
        private const int RowDrop = 24;
        private const int RowTop = 34;
        private const int RowRise = 20;
        private const int LineLeft = 22;
        private const int LineInset = 52;
        private const int RankLeft = 50;
        private const int RankSuffixStep = 9;
        private const int NameLeft = 58;
        private const int EmptyLeft = 210;
        private const int ScoreLeft = 252;
        private const int UnitLeft = 260;
        private const int HandLeft = 12;
        private const int HandTop = 13;
        private const float BarStep = 3.21875f;
        private const float BarRate = 3f;
        private const int BarHeight = 25;
        private const float SlideRate = 4f;
        private const float SlideSnap = 3.5f;
        private const float HandSnap = 3.2f;
        private const int FullAlpha = 128;
        private static readonly Rectangle ListPlace = new Rectangle(81, 156, 350, 224);
        private static readonly Rectangle ListClip = new Rectangle(85, 170, 346, 194);
        private static readonly Rectangle TitleSource = new Rectangle(0, 182, 180, 28);
        private static readonly Rectangle LabelSource = new Rectangle(0, 92, 80, 24);
        private static readonly Rectangle RankSuffixSource = new Rectangle(198, 236, 18, 20);
        private static readonly Rectangle EmptySource = new Rectangle(180, 236, 18, 20);
        private static readonly Rectangle UnitSource = new Rectangle(74, 136, 52, 22);

        private readonly BrightSky2Interface Interface;
        private readonly MessageWindow Window;
        private readonly MenuMessageBank Messages;
        private readonly SphedaTourFrame Frame;
        private readonly DarkCloud2NameBoard NameBoard;
        private readonly SphedaTour Tour;
        private readonly ActionCommandWindow CommandList;
        private readonly ActionCommandWindow Question;
        private readonly List<DarkCloud2ItemCommand> ListCommand;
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
        private float TileShift;
        public bool IsOpen;

        public SphedaTourMenu(BrightSky2Interface Interface, MessageWindow Window, MenuMessageBank Messages, SphedaTourFrame Frame, DarkCloud2NameBoard NameBoard,
            SphedaTour Tour, List<string> ListLoadError)
        {
            this.Interface = Interface;
            this.Window = Window;
            this.Messages = Messages;
            this.Frame = Frame;
            this.NameBoard = NameBoard;
            this.Tour = Tour;
            CommandList = new ActionCommandWindow(Interface, Window, ListLoadError);
            Question = new ActionCommandWindow(Interface, Window, ListLoadError);
            ListSound = new List<int>();
            ListCommand = new List<DarkCloud2ItemCommand>();
            string[] ArrayCommandText = Messages.GetText(MessageCommands).Split('\n');
            for (int C = 0; C < ArrayCommandText.Length; ++C)
            {
                ListCommand.Add(new DarkCloud2ItemCommand(C, ArrayCommandText[C]));
            }

            Step = Steps.Commands;
            Command = CommandPlay;
            FadeTime = 0;
            FadeLength = OpenFrames;
            IsFadeOut = false;
            Selected = 0;
            FirstShown = 0;
            ListShift = 0f;
            BarPlace = 0f;
            HandPlace = 0f;
            HandTime = 0;
            TileShift = 0f;
            IsOpen = false;
        }

        public void Open()
        {
            IsOpen = true;
            Tour.Clear();
            Command = CommandPlay;
            Selected = 0;
            FirstShown = 0;
            ListShift = 0f;
            BarPlace = 0f;
            HandPlace = GetHandGoal();
            TileShift = 0f;
            StartFade(false, OpenFrames);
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

        public MenuResults Update(VillageMenuPad Pad)
        {
            ListSound.Clear();
            ++HandTime;
            FadeTime = Math.Min(FadeLength, FadeTime + 1);
            TileShift = (TileShift + TileSpeed) % TileSize;
            StepList();
            switch (Step)
            {
                case Steps.Commands:
                    UpdateCommands(Pad);
                    break;

                case Steps.NameFade:
                    if (FadeTime >= FadeLength)
                    {
                        Step = Steps.Name;
                        NameBoard.OpenPlayer();
                    }
                    break;

                case Steps.Name:
                    UpdateName(Pad);
                    break;

                case Steps.Clear:
                    UpdateClear(Pad);
                    break;

                case Steps.ClearAsk:
                case Steps.QuitAsk:
                    UpdateQuestion(Pad);
                    break;

                case Steps.StartFade:
                    if (FadeTime >= FadeLength)
                    {
                        IsOpen = false;
                        return MenuResults.Started;
                    }
                    break;

                case Steps.QuitFade:
                    if (FadeTime >= FadeLength)
                    {
                        IsOpen = false;
                        return MenuResults.Closed;
                    }
                    break;
            }

            return MenuResults.None;
        }

        /// <summary>
        /// CalcMenu1: the list, its bar and the hand go a part of the way left on each frame.
        /// </summary>
        private void StepList()
        {
            ListShift = Slide(ListShift, FirstShown * RowDrop, SlideRate, SlideSnap);
            BarPlace = Slide(BarPlace, FirstShown * BarStep, BarRate, 0f);
            HandPlace = Slide(HandPlace, GetHandGoal(), SlideRate, HandSnap);
        }

        private static float Slide(float Place, float Goal, float Rate, float Snap)
        {
            if (Math.Abs(Goal - Place) <= Snap)
            {
                return Goal;
            }

            return Place + (Goal - Place) / Rate;
        }

        private float GetHandGoal()
        {
            return ListPlace.Y + HandTop + (Selected - FirstShown) * RowDrop;
        }

        private void UpdateCommands(VillageMenuPad Pad)
        {
            ActionCommandWindow.WindowResults Answer = CommandList.Update(Pad.IsUpPressed, Pad.IsDownPressed, false, false, Pad.IsConfirmPressed, false);
            Command = CommandList.Cursor;
            if (Answer == ActionCommandWindow.WindowResults.Cursor)
            {
                ListSound.Add(SoundCursor);
            }
            else if (Answer == ActionCommandWindow.WindowResults.Chosen)
            {
                ListSound.Add(SoundDecide);
                switch (Command)
                {
                    case CommandPlay:
                        Step = Steps.NameFade;
                        StartFade(true, CloseFrames);
                        break;

                    case CommandClear:
                        Step = Steps.Clear;
                        break;

                    case CommandQuit:
                        Step = Steps.QuitAsk;
                        Question.OpenAsk(Messages.GetText(MessageQuitAsk), ChoiceNo);
                        break;
                }
            }
        }

        private void UpdateName(VillageMenuPad Pad)
        {
            NameBoard.ListSound.Clear();
            DarkCloud2NameBoard.BoardResults Result = NameBoard.Update(Pad);
            ListSound.AddRange(NameBoard.ListSound);
            if (Result == DarkCloud2NameBoard.BoardResults.Named)
            {
                Tour.PlayerName = NameBoard.Name;
                Step = Steps.StartFade;
                StartFade(true, 0);
            }
            else if (Result == DarkCloud2NameBoard.BoardResults.Cancelled)
            {
                StartFade(false, BackFrames);
                OpenCommands();
            }
        }

        private void UpdateClear(VillageMenuPad Pad)
        {
            int OldSelected = Selected;
            Selected = MathHelper.Clamp(Selected + Pad.GetLineStep(ShownRowCount), 0, SphedaRecords.PlayerCount - 1);
            FirstShown = MathHelper.Clamp(FirstShown, Selected - ShownRowCount + 1, Selected);
            if (Selected != OldSelected)
            {
                ListSound.Add(SoundCursor);
            }

            if (Pad.IsCancelPressed)
            {
                ListSound.Add(SoundCancel);
                OpenCommands();
            }
            else if (Pad.IsConfirmPressed && Tour.Records.ListRecord[Selected].IsEmpty)
            {
                ListSound.Add(SoundCancel);
            }
            else if (Pad.IsConfirmPressed)
            {
                ListSound.Add(SoundDecide);
                Step = Steps.ClearAsk;
                Question.OpenAsk(ActionCommandWindow.Fill(Messages.GetText(MessageClearAsk), Tour.Records.ListRecord[Selected].Name, 0), ChoiceNo);
            }
        }

        private void UpdateQuestion(VillageMenuPad Pad)
        {
            ActionCommandWindow.WindowResults Answer = Question.Update(false, false, Pad.IsLeftPressed, Pad.IsRightPressed, Pad.IsConfirmPressed, Pad.IsCancelPressed);
            if (Answer == ActionCommandWindow.WindowResults.Cursor)
            {
                ListSound.Add(SoundCursor);
            }
            else if (Answer == ActionCommandWindow.WindowResults.Yes && Step == Steps.QuitAsk)
            {
                ListSound.Add(SoundDecide);
                Step = Steps.QuitFade;
                StartFade(true, CloseFrames);
            }
            else if (Answer == ActionCommandWindow.WindowResults.Yes)
            {
                ListSound.Add(SoundDecide);
                Tour.Records.Remove(Selected);
                Tour.Extras.Write();
                Step = Steps.Clear;
            }
            else if (Answer == ActionCommandWindow.WindowResults.No)
            {
                ListSound.Add(SoundCancel);
                if (Step == Steps.QuitAsk)
                {
                    OpenCommands();
                }
                else
                {
                    Step = Steps.Clear;
                }
            }
        }

        public void Draw(CustomSpriteBatch g)
        {
            if (Step == Steps.Name)
            {
                NameBoard.Draw(g);
                return;
            }

            Interface.BeginMenu(g, false, Rectangle.Empty);
            Frame.DrawTiles(g, TileShift);
            Frame.DrawLargeTitle(g, TitleLeft, TitleTop, TitleWidth);
            Frame.DrawPicture(g, TitleSource, TitleTextLeft, TitleTextTop, Color.White);
            Frame.DrawSmallTitle(g, LabelLeft, LabelTop, LabelWidth);
            Frame.DrawPicture(g, LabelSource, LabelTextLeft, LabelTextTop, Color.White);
            Frame.DrawBarList(g, ListPlace, (int)BarPlace, BarHeight);
            g.End();
            Interface.BeginMenu(g, false, ListClip);
            for (int P = 0; P < SphedaRecords.PlayerCount; ++P)
            {
                int Top = ListPlace.Y + RowTop + P * RowDrop - (int)ListShift;
                if (Top - RowRise < ListClip.Bottom && Top + RowRise > ListClip.Top)
                {
                    DrawRecord(g, P, Top);
                }
            }

            g.End();
            if (Step == Steps.Clear || Step == Steps.ClearAsk)
            {
                Interface.BeginMenu(g, false, Rectangle.Empty);
                Window.DrawSelectCursor(g, ListPlace.X - HandLeft, (int)HandPlace, HandTime, FullAlpha);
                g.End();
            }

            CommandList.Draw(g);
            Question.Draw(g);
            DrawFade(g);
        }

        private void DrawRecord(CustomSpriteBatch g, int Rank, int Top)
        {
            SphedaRecord Record = Tour.Records.ListRecord[Rank];
            int NumberTop = Top - RowRise;
            Frame.DrawCenteredNumber(g, SphedaTourFrame.ScoreDigitSource, Rank + 1, ListPlace.X + RankLeft, NumberTop, Color.White);
            int SuffixLeft = ListPlace.X + RankLeft + (SphedaTourFrame.GetDigitCount(Rank + 1) - 1) * RankSuffixStep;
            Frame.DrawPicture(g, RankSuffixSource, SuffixLeft, NumberTop, Color.White);
            Frame.DrawLine(g, ListPlace.X + LineLeft, Top, ListPlace.Width - LineInset);
            if (Record.IsEmpty)
            {
                Frame.DrawPicture(g, EmptySource, ListPlace.X + EmptyLeft, NumberTop, Color.White);
                return;
            }

            Interface.Font.DrawText(g, Record.Name, ListPlace.X + NameLeft, NumberTop, FullAlpha, FullAlpha, FullAlpha, FullAlpha);
            Frame.DrawCenteredNumber(g, SphedaTourFrame.ScoreDigitSource, Record.TotalScore, ListPlace.X + ScoreLeft, NumberTop, Color.White);
            Frame.DrawPicture(g, UnitSource, ListPlace.X + UnitLeft, NumberTop, Color.White);
        }

        private void DrawFade(CustomSpriteBatch g)
        {
            float Cover = 1f;
            if (FadeLength > 0)
            {
                Cover = FadeTime / (float)FadeLength;
            }

            if (!IsFadeOut)
            {
                Cover = 1f - Cover;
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
