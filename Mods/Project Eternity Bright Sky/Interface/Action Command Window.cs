using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The item menu's message windows (MenuDCMsg): the command window (MsgPreset ITEMCMD, a floating window 40 right of and 60 above the
    /// board's cursor, the commands one per line, the faint ones in 0x202020), the question with Yes and No in the screen's middle, a notice
    /// closed by any button, and an event's text whose last lines are its choices.
    /// </summary>
    public class ActionCommandWindow
    {
        public enum Modes { Closed, Commands, Ask, Notice, Choice }

        public enum WindowResults { None, Cursor, Chosen, Refused, Cancelled, Yes, No, Closed }

        private const int CommandOffsetX = 40;
        private const int CommandOffsetY = -60;
        private const int TextLeft = 26;
        private const int TextTop = 22;
        private const int TextRight = 22;
        private const int TextBottom = 20;
        private const int HandLeft = 34;
        private const int HandDrop = -4;
        private const int TextRed = 0x6B;
        private const int TextGreen = 0x6A;
        private const int TextBlue = 0x68;
        private const int GreyRed = 0x20;
        private const int GreyGreen = 0x20;
        private const int GreyBlue = 0x20;
        private const int WindowAlpha = 128;

        /// <summary>
        /// The commands seen at once; a longer list follows its cursor.
        /// </summary>
        private const int ShownCommandCount = 12;

        /// <summary>
        /// The places MenuMessageBank keeps in a text for the item's name (FAF9, FBFE), a second one (FBFD), and for two numbers (FBFA, FBF9).
        /// </summary>
        public const char NamePlace = '\u0001';
        public const char NumberPlace = '\u0002';
        public const char SecondNamePlace = '\u0003';
        public const char SecondNumberPlace = '\u0004';
        public const char ThirdNamePlace = '\u0005';
        public const char ThirdNumberPlace = '\u0006';

        private readonly BrightSky2Interface Interface;
        private readonly MessageWindow Window;
        private readonly MenuMessageBank SystemMessages;
        private readonly List<DarkCloud2ItemCommand> ListCommand;
        private Point CommandPlace;
        private Vector2 TextAnchor;
        private string Text;
        private int CursorTime;
        private int FirstShownCommand;

        /// <summary>
        /// A choice's lines before the first one to choose (_SET_MES_QUESTION_GYOU), how many there are to choose and whether Cancel leaves it.
        /// </summary>
        private int HeaderLines;
        private int ChoiceCount;
        private bool IsCancelAllowed;

        public Modes Mode;
        public int Cursor;

        /// <summary>
        /// A menu hides the hand of its commands while another list has it.
        /// </summary>
        public bool IsHandShown;

        public bool IsOpen
        {
            get
            {
                return Mode != Modes.Closed;
            }
        }

        /// <summary>
        /// The command under the cursor.
        /// </summary>
        public DarkCloud2ItemCommand Chosen
        {
            get
            {
                if (Cursor < 0 || Cursor >= ListCommand.Count)
                {
                    return null;
                }

                return ListCommand[Cursor];
            }
        }

        public ActionCommandWindow(BrightSky2Interface Interface, MessageWindow Window, List<string> ListLoadError)
        {
            this.Interface = Interface;
            this.Window = Window;
            SystemMessages = new MenuMessageBank(BrightSky2Content.DataPath + BrightSky2Content.MenuDataFolder + BrightSky2Content.SystemMessageName,
                Interface.Font, false, ListLoadError);
            ListCommand = new List<DarkCloud2ItemCommand>();
            CommandPlace = Point.Zero;
            TextAnchor = new Vector2(0.5f, 0.5f);
            Text = string.Empty;
            CursorTime = 0;
            FirstShownCommand = 0;
            Mode = Modes.Closed;
            Cursor = 0;
            IsHandShown = true;
        }

        /// <summary>
        /// A text with its item's name and its number put in their places.
        /// </summary>
        public static string Fill(string Message, string Name, int Number)
        {
            return Fill(Message, Name, string.Empty, Number, Number);
        }

        /// <summary>
        /// A text with two names and two numbers put in their places.
        /// </summary>
        public static string Fill(string Message, string Name, string SecondName, int Number, int SecondNumber)
        {
            return Message.Replace(NamePlace.ToString(), Name).Replace(SecondNamePlace.ToString(), SecondName).Replace(NumberPlace.ToString(), Number.ToString())
                .Replace(SecondNumberPlace.ToString(), SecondNumber.ToString());
        }

        /// <summary>
        /// A text with three numbers put in their places.
        /// </summary>
        public static string FillNumbers(string Message, int Number, int SecondNumber, int ThirdNumber)
        {
            return Fill(Message, string.Empty, string.Empty, Number, SecondNumber).Replace(ThirdNumberPlace.ToString(), ThirdNumber.ToString());
        }

        public string GetSystemText(int TextNumber)
        {
            return SystemMessages.GetText(TextNumber);
        }

        /// <summary>
        /// The command window for the commands, by the board's cursor at (CursorX, CursorY), kept on the screen.
        /// </summary>
        public void OpenCommands(List<DarkCloud2ItemCommand> ListNewCommand, int CursorX, int CursorY)
        {
            ListCommand.Clear();
            ListCommand.AddRange(ListNewCommand);
            Cursor = 0;
            CursorTime = 0;
            Mode = Modes.Commands;
            Rectangle Place = GetCommandWindow(CursorX + CommandOffsetX, CursorY + CommandOffsetY);
            CommandPlace = new Point(Place.X, Place.Y);
        }

        /// <summary>
        /// The command window with its top left at (X, Y) (a menu form's place), kept on the screen.
        /// </summary>
        public void OpenCommandsAt(List<DarkCloud2ItemCommand> ListNewCommand, int X, int Y, int StartCursor)
        {
            ListCommand.Clear();
            ListCommand.AddRange(ListNewCommand);
            Cursor = Math.Max(0, Math.Min(StartCursor, ListCommand.Count - 1));
            CursorTime = 0;
            Mode = Modes.Commands;
            Rectangle Place = GetCommandWindow(X, Y);
            CommandPlace = new Point(Place.X, Place.Y);
        }

        /// <summary>
        /// The question with Yes and No, the cursor on Yes.
        /// </summary>
        public void OpenAsk(string AskText)
        {
            OpenAsk(AskText, 0);
        }

        /// <summary>
        /// The question with Yes and No, the cursor on Yes (0) or No (1) (SetMsgCursor).
        /// </summary>
        public void OpenAsk(string AskText, int StartCursor)
        {
            OpenAsk(AskText, StartCursor, new Vector2(0.5f, 0.5f));
        }

        /// <summary>
        /// The question at one of the bubble places (SetAbsPos): Anchor is where its middle goes on the screen, 0 to 1 each way.
        /// </summary>
        public void OpenAsk(string AskText, int StartCursor, Vector2 Anchor)
        {
            Text = AskText;
            TextAnchor = Anchor;
            Cursor = StartCursor;
            CursorTime = 0;
            Mode = Modes.Ask;
        }

        public void OpenNotice(string NoticeText)
        {
            OpenNotice(NoticeText, new Vector2(0.5f, 0.5f));
        }

        /// <summary>
        /// A notice at one of the bubble places (SetAbsPos): Anchor is where its middle goes on the screen, 0 to 1 each way.
        /// </summary>
        public void OpenNotice(string NoticeText, Vector2 Anchor)
        {
            Text = NoticeText;
            TextAnchor = Anchor;
            CursorTime = 0;
            Mode = Modes.Notice;
        }

        /// <summary>
        /// func_6dbc: an event's text with ChoiceCount of its lines to choose from after its HeaderLines, the cursor on StartCursor of them (from 0).
        /// </summary>
        public void OpenChoice(string ChoiceText, int HeaderLines, int ChoiceCount, int StartCursor, Vector2 Anchor, bool IsCancelAllowed)
        {
            Text = ChoiceText;
            TextAnchor = Anchor;
            this.HeaderLines = HeaderLines;
            this.ChoiceCount = ChoiceCount;
            this.IsCancelAllowed = IsCancelAllowed;
            Cursor = StartCursor;
            CursorTime = 0;
            Mode = Modes.Choice;
        }

        public void Close()
        {
            Mode = Modes.Closed;
        }

        /// <summary>
        /// One frame of the window: up and down on the commands (round them), left and right between Yes and No, Confirm to choose (refused on
        /// a faint command), Cancel to leave.
        /// </summary>
        public WindowResults Update(bool IsUpPressed, bool IsDownPressed, bool IsLeftPressed, bool IsRightPressed, bool IsConfirmPressed, bool IsCancelPressed)
        {
            ++CursorTime;
            switch (Mode)
            {
                case Modes.Commands:
                    return UpdateCommands(IsUpPressed, IsDownPressed, IsConfirmPressed, IsCancelPressed);

                case Modes.Ask:
                    if (IsLeftPressed || IsRightPressed)
                    {
                        Cursor = 1 - Cursor;
                        return WindowResults.Cursor;
                    }

                    if (IsConfirmPressed)
                    {
                        Mode = Modes.Closed;
                        if (Cursor == 0)
                        {
                            return WindowResults.Yes;
                        }

                        return WindowResults.No;
                    }

                    if (IsCancelPressed)
                    {
                        Mode = Modes.Closed;
                        return WindowResults.No;
                    }

                    return WindowResults.None;

                case Modes.Choice:
                    return UpdateChoice(IsUpPressed, IsDownPressed, IsConfirmPressed, IsCancelPressed);

                case Modes.Notice:
                    if (IsConfirmPressed || IsCancelPressed)
                    {
                        Mode = Modes.Closed;
                        return WindowResults.Closed;
                    }

                    return WindowResults.None;
            }

            return WindowResults.None;
        }

        /// <summary>
        /// A choice's cursor stops at its first and last lines.
        /// </summary>
        private WindowResults UpdateChoice(bool IsUpPressed, bool IsDownPressed, bool IsConfirmPressed, bool IsCancelPressed)
        {
            if (IsConfirmPressed)
            {
                Mode = Modes.Closed;
                return WindowResults.Chosen;
            }

            if (IsCancelPressed && IsCancelAllowed)
            {
                Mode = Modes.Closed;
                return WindowResults.Cancelled;
            }

            if (IsUpPressed && Cursor > 0)
            {
                --Cursor;
                return WindowResults.Cursor;
            }

            if (IsDownPressed && Cursor < ChoiceCount - 1)
            {
                ++Cursor;
                return WindowResults.Cursor;
            }

            return WindowResults.None;
        }

        private WindowResults UpdateCommands(bool IsUpPressed, bool IsDownPressed, bool IsConfirmPressed, bool IsCancelPressed)
        {
            if (IsCancelPressed || ListCommand.Count == 0)
            {
                Mode = Modes.Closed;
                return WindowResults.Cancelled;
            }

            if (IsUpPressed)
            {
                Cursor = (Cursor + ListCommand.Count - 1) % ListCommand.Count;
                return WindowResults.Cursor;
            }

            if (IsDownPressed)
            {
                Cursor = (Cursor + 1) % ListCommand.Count;
                return WindowResults.Cursor;
            }

            if (IsConfirmPressed)
            {
                if (ListCommand[Cursor].IsGrey)
                {
                    return WindowResults.Refused;
                }

                Mode = Modes.Closed;
                return WindowResults.Chosen;
            }

            return WindowResults.None;
        }

        private string GetCommandName(DarkCloud2ItemCommand ActiveCommand)
        {
            if (ActiveCommand.Text != string.Empty)
            {
                return ActiveCommand.Text;
            }

            return GetSystemText(DarkCloud2ItemCommands.MessageBase + ActiveCommand.Number);
        }

        private Rectangle GetCommandWindow(int X, int Y)
        {
            int TextWidth = 0;
            foreach (DarkCloud2ItemCommand ActiveCommand in ListCommand)
            {
                TextWidth = Math.Max(TextWidth, Interface.Font.GetTextWidth(GetCommandName(ActiveCommand)));
            }

            int Width = TextWidth + TextLeft + TextRight;
            int Height = Math.Min(ListCommand.Count, ShownCommandCount) * MessageFont.LineHeight + TextTop + TextBottom;
            X = Math.Min(Math.Max(X, MessageWindow.BubbleScreen.X), MessageWindow.BubbleScreen.Right - Width);
            Y = Math.Min(Math.Max(Y, MessageWindow.BubbleScreen.Y), BrightSky2Interface.MenuHeight - MessageWindow.BubbleScreen.Y - Height);
            return new Rectangle(X, Y, Width, Height);
        }

        private Rectangle GetTextWindow()
        {
            string[] ArrayLine = Text.Split('\n');
            int TextWidth = 0;
            for (int L = 0; L < ArrayLine.Length; ++L)
            {
                TextWidth = Math.Max(TextWidth, Interface.Font.GetTextWidth(ArrayLine[L]));
            }

            int Width = TextWidth + TextLeft + TextRight;
            int Height = ArrayLine.Length * MessageFont.LineHeight + TextTop + TextBottom;
            if (Mode == Modes.Ask)
            {
                Width = Math.Max(MessageWindow.YesNoMinimumWidth, TextWidth + MessageWindow.YesNoTextLeft + MessageWindow.YesNoTextRight);
                Height = ArrayLine.Length * MessageFont.LineHeight + MessageWindow.YesNoTextTop + MessageWindow.YesNoTextBottom;
            }

            Point Corner = MessageWindow.GetBubblePlace(Width, Height, TextAnchor.X, TextAnchor.Y);
            int Y = Math.Max(0, Math.Min(Corner.Y, BrightSky2Interface.MenuHeight - MessageWindow.BubbleScreen.Y - Height));
            return new Rectangle(Corner.X, Y, Width, Height);
        }

        public void Draw(CustomSpriteBatch g)
        {
            if (Mode == Modes.Closed)
            {
                return;
            }

            Interface.BeginMenu(g, false, Rectangle.Empty);
            if (Mode == Modes.Commands)
            {
                Rectangle Place = GetCommandWindow(CommandPlace.X, CommandPlace.Y);
                Window.DrawVersatile4(g, Place, 1f, WindowAlpha);
                FirstShownCommand = Math.Max(Cursor - ShownCommandCount + 1, Math.Min(FirstShownCommand, Cursor));
                int LastShownCommand = Math.Min(ListCommand.Count, FirstShownCommand + ShownCommandCount) - 1;
                for (int C = FirstShownCommand; C <= LastShownCommand; ++C)
                {
                    int Y = Place.Y + TextTop + (C - FirstShownCommand) * MessageFont.LineHeight;
                    if (ListCommand[C].IsGrey)
                    {
                        Interface.Font.DrawPlainText(g, GetCommandName(ListCommand[C]), Place.X + TextLeft, Y, GreyRed, GreyGreen, GreyBlue, WindowAlpha);
                    }
                    else
                    {
                        Interface.Font.DrawText(g, GetCommandName(ListCommand[C]), Place.X + TextLeft, Y, TextRed, TextGreen, TextBlue, WindowAlpha);
                    }

                    if (ListCommand[C].IsMarked)
                    {
                        ActionItemMenu.DrawBuildUpMark(g, Interface, Place.Right - TextRight, Y, CursorTime);
                    }
                }

                if (IsHandShown)
                {
                    Window.DrawSelectCursor(g, Place.X - HandLeft, Place.Y + TextTop + (Cursor - FirstShownCommand) * MessageFont.LineHeight + HandDrop, CursorTime,
                        WindowAlpha);
                }
            }
            else
            {
                Rectangle Place = GetTextWindow();
                int Left = TextLeft;
                int Top = TextTop;
                if (Mode == Modes.Ask)
                {
                    Window.DrawYesNo(g, Place, 1f, WindowAlpha);
                    Left = MessageWindow.YesNoTextLeft;
                    Top = MessageWindow.YesNoTextTop;
                }
                else
                {
                    Window.DrawVersatile4(g, Place, 1f, WindowAlpha);
                }

                string[] ArrayLine = Text.Split('\n');
                for (int L = 0; L < ArrayLine.Length; ++L)
                {
                    Interface.Font.DrawPlainText(g, ArrayLine[L], Place.X + Left, Place.Y + Top + L * MessageFont.LineHeight, TextRed, TextGreen, TextBlue, WindowAlpha);
                }

                if (Mode == Modes.Ask)
                {
                    Point Choice = MessageWindow.GetChoicePlace(Place, Cursor);
                    Window.DrawSelectCursor(g, Choice.X - HandLeft, Choice.Y, CursorTime, WindowAlpha);
                }
                else if (Mode == Modes.Choice)
                {
                    Window.DrawSelectCursor(g, Place.X - HandLeft, Place.Y + TextTop + (HeaderLines + Cursor) * MessageFont.LineHeight + HandDrop, CursorTime,
                        WindowAlpha);
                }
            }

            g.End();
        }
    }
}
