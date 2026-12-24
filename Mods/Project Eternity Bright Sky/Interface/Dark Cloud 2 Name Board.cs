using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The board that names a thing (CNameRegiMenu of menu/nameregi.cpp) with the letters and the symbols of the western game.
    /// </summary>
    public class DarkCloud2NameBoard
    {
        public enum BoardResults { None, Named, Cancelled }

        /// <summary>
        /// NAMEREGI_MODE.
        /// </summary>
        private enum Modes { Closed, Opening, Input, AskName, AskSame, AskDefault, Changed, Refused, Closing }

        private enum Boards { Letters, Symbols }

        /// <summary>
        /// The commands over the characters, by command_pos.
        /// </summary>
        private const int CommandLetters = 2;
        private const int CommandSymbols = 3;
        private const int CommandLeft = 5;
        private const int CommandRight = 6;
        private const int CommandBackSpace = 7;
        private const int CommandDelete = 8;
        private const int CommandInsert = 9;
        private const int CommandDefault = 10;
        private const int CommandFinish = 11;
        private const int CommandCount = 12;
        private const int NoCommand = -1;
        private const int GoToGrid = -2;

        /// <summary>
        /// localized_navigation: the command up, down, left and right of each.
        /// </summary>
        private static readonly int[][] ArrayNavigation =
            {
                new int[] { NoCommand, NoCommand, NoCommand, NoCommand }, new int[] { NoCommand, NoCommand, NoCommand, NoCommand },
                new int[] { NoCommand, 5, 11, 3 }, new int[] { NoCommand, 8, 2, 10 }, new int[] { NoCommand, NoCommand, NoCommand, NoCommand },
                new int[] { 2, GoToGrid, 11, 6 }, new int[] { 2, GoToGrid, 5, 8 }, new int[] { 10, GoToGrid, 9, 11 }, new int[] { 2, GoToGrid, 6, 9 },
                new int[] { 3, GoToGrid, 8, 7 }, new int[] { NoCommand, 7, 3, 11 }, new int[] { NoCommand, GoToGrid, 10, 2 }
            };

        /// <summary>
        /// PositionTable and Convtable2: the first character under each command of each board, and the commands over its columns.
        /// </summary>
        private static readonly int[][] ArrayGridStart =
            {
                new int[] { 0, 0, 5, 8, 0, 0, 0, 9, 1, 5, 8, 12 }, new int[] { 0, 0, 8, 10, 11, 0, 0, 9, 2, 6, 9, 13 }
            };
        private static readonly int[][] ArrayColumnLimit = { new int[] { 0, 1, 3, 5, 8, 11 }, new int[] { 0, 2, 5, 5, 9, 12 } };
        private static readonly int[] ArrayColumnCommand = { CommandLeft, CommandRight, CommandDelete, CommandDelete, CommandInsert, CommandBackSpace };

        /// <summary>
        /// nameregist_baseboard_upper_table and tex_commtbl_1822: where each command is on the board, and its lit picture.
        /// </summary>
        private static readonly Point[] ArrayCommandPlace =
            {
                new Point(21, 16), new Point(0, 0), new Point(21, 16), new Point(150, 16), new Point(150, 16), new Point(29, 44), new Point(66, 44), new Point(279, 44),
                new Point(107, 44), new Point(193, 44), new Point(279, 16), new Point(369, 22)
            };
        private static readonly Rectangle[] ArrayLitPicture =
            {
                new Rectangle(0, 294, 132, 30), new Rectangle(132, 294, 132, 30), new Rectangle(0, 354, 36, 30), new Rectangle(36, 354, 36, 30),
                new Rectangle(0, 324, 88, 30), new Rectangle(72, 354, 88, 30), new Rectangle(160, 354, 88, 30)
            };

        private static readonly string[][] ArrayLine =
            {
                new string[] { "ABCDEFGHIJKLM", "NOPQRSTUVWXYZ", "abcdefghijklm", "nopqrstuvwxyz", "0123456789   " },
                new string[] { "!?\"#$&'()*+-%,.", ":;<=>@[]_{}|/  " }
            };
        private static readonly Point[] ArrayGridPlace = { new Point(0x64, 0x110), new Point(0x52, 0x104) };

        private const int MessageTitle = 4001;
        private const int MessageRidepodTitle = 4000;
        private const int MessageSame = 4060;
        private const int MessageChange = 4101;
        private const int MessageChanged = 4102;
        private const int MessageDefault = 4103;

        /// <summary>
        /// The questions about a keyword: is it the one, stop, and clear it.
        /// </summary>
        private const int MessageKeyword = 4100;
        private const int MessageKeywordStop = 4020;
        private const int MessageKeywordClear = 4104;

        /// <summary>
        /// Those of a player of Spheda's nine holes, whom the game calls Max when no name comes to mind.
        /// </summary>
        private const int MessagePlayer = 4120;
        private const int MessagePlayerStop = 4121;
        private const int MessagePlayerAccept = 4122;
        private const int MessagePlayerDefault = 4123;
        private const string PlayerDefaultName = "Max";

        /// <summary>
        /// Those of a fish of the title's Free Race: its name, then its password.
        /// </summary>
        private const int MessageFish = 4110;
        private const int MessageFishPassword = 4111;
        private const int MessageFishAccept = 4112;
        private const int MessageFishRefused = 4113;
        private const int MessageFishEntered = 4114;
        private const int MessageFishStop = 4115;

        private const int SoundCursor = 0;
        private const int SoundDecide = 1;
        private const int SoundCancel = 5;

        private const int NameLimit = 20;
        private const int CellStep = 24;
        private const int BoardLeft = 0x10;
        private const int BoardTop = 0xA6;
        private const int BoardWidth = 0x1E0;
        private const int BoardShadow = 3;
        private static readonly int[] ArrayBoardPart = { 100, 16, 32 };
        private static readonly int[] ArrayBoardHeight = { 100, 128, 32 };
        private const int TileSize = 128;
        private static readonly Point TilePlace = new Point(0x180, 0x100);
        private const float TileSpeed = 0.5f;
        private const int CharacterWidth = 12;
        private const int NameFrameTop = 0x56;
        private const int NameFrameHeight = 64;
        private const int NameFrameV = 148;
        private const int NameFrameSide = 42;
        private const int NameFrameMiddle = 16;
        private const int NameFrameOver = 0x3E;
        private const int TitleTop = 36;
        private const int FullAlpha = 0x80;
        private const int FlashFrames = 8;
        private const int CaretCycle = 80;
        private const int CaretShown = 40;
        private const int OpenFrames = 30;
        private const int CloseFrames = 40;
        private const float CursorEase = 4f;
        private static readonly Vector2 MiddleAnchor = new Vector2(0.5f, 0.5f);

        private readonly BrightSky2Interface Interface;
        private readonly MessageWindow Window;
        private readonly MenuMessageBank Messages;
        private readonly ActionCommandWindow Dialog;
        private readonly Texture2D Sheet;
        private readonly int[] ArrayFlash;

        /// <summary>
        /// The system sounds to play.
        /// </summary>
        public readonly List<int> ListSound;

        /// <summary>
        /// The name as it is on the board.
        /// </summary>
        public string Name;
        private string OldName;

        /// <summary>
        /// The question of an event's keyword, empty for a name.
        /// </summary>
        private string KeywordTopic;
        private int TitleMessage;
        private int KeywordStopMessage;
        private int KeywordAcceptMessage;
        private int KeywordDefaultMessage;
        private string DefaultName;

        /// <summary>
        /// Both are asked for one after the other, and the fish of the password is put here.
        /// </summary>
        private bool IsFishAsked;
        private bool IsPasswordAsked;
        private string FishName;
        public readonly PartyBagSlot EnteredFish;
        private int CharacterLimit;
        private int Caret;
        private int CaretTime;
        private Modes Mode;
        private Boards Board;
        private bool IsOnGrid;
        private int Command;
        private int Cell;
        private int FadeTime;
        private int Time;
        private float TileShift;
        private bool IsCursorPlaced;
        private Vector2 CursorPlace;
        private BoardResults Result;

        public DarkCloud2NameBoard(GraphicsDevice Device, BrightSky2Interface Interface, MessageWindow Window, MenuMessageBank Messages, List<string> ListLoadError)
        {
            this.Interface = Interface;
            this.Window = Window;
            this.Messages = Messages;
            Dialog = new ActionCommandWindow(Interface, Window, ListLoadError);
            Sheet = BrightSky2Interface.LoadSheet(Device, BrightSky2Content.GetTexturePath(DarkCloud2AquariumContent.NameFrameTextureFolder,
                DarkCloud2AquariumContent.NameSheetPicture), ListLoadError);
            ArrayFlash = new int[CommandCount];
            ListSound = new List<int>();
            KeywordTopic = string.Empty;
            TitleMessage = MessageTitle;
            KeywordStopMessage = MessageKeywordStop;
            KeywordAcceptMessage = MessageKeyword;
            KeywordDefaultMessage = MessageKeywordClear;
            Name = string.Empty;
            OldName = string.Empty;
            DefaultName = string.Empty;
            IsFishAsked = false;
            IsPasswordAsked = false;
            FishName = string.Empty;
            EnteredFish = new PartyBagSlot();
            CharacterLimit = NameLimit;
            Caret = 0;
            CaretTime = 0;
            Mode = Modes.Closed;
            Board = Boards.Letters;
            IsOnGrid = false;
            Command = CommandLetters;
            Cell = 0;
            FadeTime = 0;
            Time = 0;
            TileShift = 0f;
            IsCursorPlaced = false;
            CursorPlace = Vector2.Zero;
            Result = BoardResults.None;
        }

        /// <summary>
        /// The board with the name the thing has, and the one the game gave it.
        /// </summary>
        public void Open(string OldName, string DefaultName)
        {
            this.OldName = OldName;
            this.DefaultName = DefaultName;
            Name = OldName;
            IsFishAsked = false;
            IsPasswordAsked = false;
            CharacterLimit = NameLimit;
            Caret = Math.Min(Name.Length, CharacterLimit - 1);
            CaretTime = 0;
            Mode = Modes.Opening;
            Board = Boards.Letters;
            IsOnGrid = false;
            Command = CommandLetters;
            Cell = 0;
            FadeTime = 0;
            Time = 0;
            TileShift = 0f;
            IsCursorPlaced = false;
            Result = BoardResults.None;
            Dialog.Close();
            Array.Clear(ArrayFlash, 0, CommandCount);
            KeywordTopic = string.Empty;
            TitleMessage = MessageTitle;
        }

        /// <summary>
        /// SetEventKeyword: the board asks for a word of an event under its own question.
        /// </summary>
        public void OpenKeyword(string KeywordTopic)
        {
            Open(string.Empty, string.Empty);
            this.KeywordTopic = KeywordTopic;
            KeywordStopMessage = MessageKeywordStop;
            KeywordAcceptMessage = MessageKeyword;
            KeywordDefaultMessage = MessageKeywordClear;
        }

        /// <summary>
        /// NAMEREGI_TARGET_ROBO: the ridepod's name.
        /// </summary>
        public void OpenRidepod(string OldName, string DefaultName)
        {
            Open(OldName, DefaultName);
            TitleMessage = MessageRidepodTitle;
        }

        /// <summary>
        /// The name of who plays the nine holes.
        /// </summary>
        public void OpenPlayer()
        {
            Open(string.Empty, PlayerDefaultName);
            KeywordTopic = Messages.GetText(MessagePlayer);
            KeywordStopMessage = MessagePlayerStop;
            KeywordAcceptMessage = MessagePlayerAccept;
            KeywordDefaultMessage = MessagePlayerDefault;
        }

        /// <summary>
        /// The name of a fish, then its password.
        /// </summary>
        public void OpenFish()
        {
            Open(string.Empty, string.Empty);
            IsFishAsked = true;
            KeywordTopic = Messages.GetText(MessageFish);
            KeywordStopMessage = MessageFishStop;
            KeywordAcceptMessage = MessageFishAccept;
        }

        private void AskPassword()
        {
            IsPasswordAsked = true;
            FishName = Name;
            KeywordTopic = ActionCommandWindow.Fill(Messages.GetText(MessageFishPassword), FishName, 0);
            Name = string.Empty;
            CharacterLimit = DarkCloud2FishPassword.Length;
            Caret = 0;
            Mode = Modes.Input;
            Board = Boards.Letters;
            IsOnGrid = false;
            Command = CommandLetters;
        }

        private void CheckPassword()
        {
            if (DarkCloud2FishPassword.Read(Name, FishName, EnteredFish))
            {
                Mode = Modes.Changed;
                Dialog.OpenNotice(ActionCommandWindow.Fill(Messages.GetText(MessageFishEntered), FishName, 0), MiddleAnchor);
                return;
            }

            Mode = Modes.Refused;
            Dialog.OpenNotice(Messages.GetText(MessageFishRefused), MiddleAnchor);
        }

        public BoardResults Update(VillageMenuPad Pad)
        {
            ++Time;
            CaretTime = (CaretTime + 1) % CaretCycle;
            TileShift = (TileShift + TileSpeed) % TileSize;
            for (int C = 0; C < CommandCount; ++C)
            {
                ArrayFlash[C] = Math.Max(0, ArrayFlash[C] - 1);
            }

            switch (Mode)
            {
                case Modes.Opening:
                    ++FadeTime;
                    if (FadeTime >= OpenFrames)
                    {
                        Mode = Modes.Input;
                    }
                    break;

                case Modes.Closing:
                    ++FadeTime;
                    if (FadeTime >= CloseFrames)
                    {
                        Mode = Modes.Closed;
                        return Result;
                    }
                    break;

                case Modes.Input:
                    if (IsOnGrid)
                    {
                        UpdateGrid(Pad);
                    }
                    else
                    {
                        UpdateCommands(Pad);
                    }
                    break;

                default:
                    UpdateDialog(Pad);
                    break;
            }

            StepCursor();
            return BoardResults.None;
        }

        private void Close(BoardResults NewResult)
        {
            Result = NewResult;
            Mode = Modes.Closing;
            FadeTime = 0;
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
                    ListSound.Add(SoundCancel);
                    Mode = Modes.Input;
                    break;

                case ActionCommandWindow.WindowResults.Closed:
                    ListSound.Add(SoundDecide);
                    if (Mode == Modes.Refused)
                    {
                        Mode = Modes.Input;
                        break;
                    }

                    Close(BoardResults.Named);
                    break;

                case ActionCommandWindow.WindowResults.Yes:
                    ListSound.Add(SoundDecide);
                    AcceptQuestion();
                    break;
            }
        }

        private void AcceptQuestion()
        {
            if (Mode == Modes.AskName && IsFishAsked)
            {
                AskPassword();
            }
            else if (Mode == Modes.AskName && KeywordTopic != string.Empty)
            {
                Close(BoardResults.Named);
            }
            else if (Mode == Modes.AskName)
            {
                Mode = Modes.Changed;
                Dialog.OpenNotice(ActionCommandWindow.Fill(Messages.GetText(MessageChanged), OldName, Name, 0, 0), MiddleAnchor);
            }
            else if (Mode == Modes.AskSame)
            {
                Close(BoardResults.Cancelled);
            }
            else
            {
                Name = DefaultName;
                Caret = Math.Min(Name.Length, CharacterLimit - 1);
                Mode = Modes.Input;
            }
        }

        private void AskToLeave()
        {
            if (KeywordTopic != string.Empty)
            {
                Ask(Modes.AskSame, KeywordStopMessage, string.Empty, 1);
                return;
            }

            Ask(Modes.AskSame, MessageSame, OldName, 1);
        }

        private void Ask(Modes AskMode, int MessageNumber, string AskName, int StartCursor)
        {
            Mode = AskMode;
            Dialog.OpenAsk(ActionCommandWindow.Fill(Messages.GetText(MessageNumber), AskName, 0), StartCursor);
        }

        private void UpdateCommands(VillageMenuPad Pad)
        {
            int Direction = NoCommand;
            if (Pad.IsUpPressed)
            {
                Direction = 0;
            }
            else if (Pad.IsDownPressed)
            {
                Direction = 1;
            }
            else if (Pad.IsLeftPressed)
            {
                Direction = 2;
            }
            else if (Pad.IsRightPressed)
            {
                Direction = 3;
            }

            if (Direction != NoCommand)
            {
                int Target = ArrayNavigation[Command][Direction];
                if (Target == GoToGrid)
                {
                    Cell = ArrayGridStart[(int)Board][Command];
                    IsOnGrid = true;
                    ListSound.Add(SoundCursor);
                    return;
                }

                if (Target != NoCommand)
                {
                    Command = Target;
                    ListSound.Add(SoundCursor);
                }
            }

            if (Pad.IsConfirmPressed)
            {
                RunCommand();
            }
            else if (Pad.IsCancelPressed)
            {
                ListSound.Add(SoundCancel);
                AskToLeave();
            }
        }

        private void RunCommand()
        {
            int Sound = SoundDecide;
            ArrayFlash[Command] = FlashFrames;
            switch (Command)
            {
                case CommandLetters:
                    Board = Boards.Letters;
                    break;

                case CommandSymbols:
                    Board = Boards.Symbols;
                    break;

                case CommandLeft:
                    Caret = Math.Max(0, Caret - 1);
                    break;

                case CommandRight:
                    Caret = Math.Min(CharacterLimit - 1, Caret + 1);
                    break;

                case CommandBackSpace:
                    Sound = SoundCancel;
                    if (Caret > 0)
                    {
                        --Caret;
                        RemoveCharacter();
                    }
                    break;

                case CommandDelete:
                    Sound = SoundCancel;
                    RemoveCharacter();
                    break;

                case CommandInsert:
                    if (Caret < Name.Length)
                    {
                        Name = Name.Insert(Caret, " ");
                        if (Name.Length > CharacterLimit)
                        {
                            Name = Name.Substring(0, CharacterLimit);
                        }
                    }
                    break;

                case CommandDefault:
                    if (IsFishAsked)
                    {
                        Sound = SoundCancel;
                        break;
                    }

                    if (KeywordTopic != string.Empty)
                    {
                        Ask(Modes.AskDefault, KeywordDefaultMessage, string.Empty, 0);
                        break;
                    }

                    Ask(Modes.AskDefault, MessageDefault, DefaultName, 0);
                    break;

                case CommandFinish:
                    Name = Name.Trim();
                    if (Name.Length == 0)
                    {
                        Sound = SoundCancel;
                    }
                    else if (IsPasswordAsked)
                    {
                        CheckPassword();
                        if (Mode == Modes.Refused)
                        {
                            Sound = SoundCancel;
                        }
                    }
                    else if (KeywordTopic != string.Empty)
                    {
                        Ask(Modes.AskName, KeywordAcceptMessage, Name, 1);
                    }
                    else if (Name == OldName)
                    {
                        Ask(Modes.AskSame, MessageSame, OldName, 0);
                    }
                    else
                    {
                        Ask(Modes.AskName, MessageChange, Name, 1);
                    }

                    Caret = Math.Min(Name.Length, CharacterLimit - 1);
                    break;
            }

            CaretTime = CaretShown;
            ListSound.Add(Sound);
        }

        private void RemoveCharacter()
        {
            if (Caret < Name.Length)
            {
                Name = Name.Remove(Caret, 1);
            }
        }

        /// <summary>
        /// nameregist_local_key: the lines go round to their other end, over the first one are the commands and the last one goes back to it.
        /// </summary>
        private void UpdateGrid(VillageMenuPad Pad)
        {
            string[] ArrayBoardLine = ArrayLine[(int)Board];
            int ColumnCount = ArrayBoardLine[0].Length;
            int Column = Cell % ColumnCount;
            int Line = Cell / ColumnCount;
            int OldCell = Cell;
            if (Pad.IsUpPressed)
            {
                --Line;
            }
            else if (Pad.IsDownPressed)
            {
                Line = Math.Min(ArrayBoardLine.Length - 1, Line + 1);
            }
            else if (Pad.IsLeftPressed)
            {
                Column = (Column + ColumnCount - 1) % ColumnCount;
            }
            else if (Pad.IsRightPressed)
            {
                Column = (Column + 1) % ColumnCount;
            }

            if (Line < 0)
            {
                IsOnGrid = false;
                Command = GetCommandOver(Column);
                ListSound.Add(SoundCursor);
                return;
            }

            Cell = Column + Line * ColumnCount;
            if (Cell != OldCell)
            {
                ListSound.Add(SoundCursor);
            }

            if (Pad.IsConfirmPressed)
            {
                TypeCharacter(ArrayBoardLine[Line][Column]);
            }
            else if (Pad.IsCancelPressed)
            {
                IsOnGrid = false;
                Command = CommandLetters;
                if (Board == Boards.Symbols)
                {
                    Command = CommandSymbols;
                }

                ListSound.Add(SoundCancel);
            }
        }

        private int GetCommandOver(int Column)
        {
            for (int L = 0; L < ArrayColumnCommand.Length; ++L)
            {
                if (Column < ArrayColumnLimit[(int)Board][L])
                {
                    return ArrayColumnCommand[L];
                }
            }

            return CommandFinish;
        }

        private void TypeCharacter(char Typed)
        {
            string Padded = Name.PadRight(Caret);
            string After = string.Empty;
            if (Caret + 1 < Padded.Length)
            {
                After = Padded.Substring(Caret + 1);
            }

            Name = Padded.Substring(0, Caret) + Typed + After;
            Caret = Math.Min(CharacterLimit - 1, Caret + 1);
            ListSound.Add(SoundDecide);
        }

        private Point GetCellPlace()
        {
            int ColumnCount = ArrayLine[(int)Board][0].Length;
            Point GridPlace = ArrayGridPlace[(int)Board];
            return new Point(GridPlace.X + Cell % ColumnCount * CellStep, GridPlace.Y + Cell / ColumnCount * CellStep);
        }

        /// <summary>
        /// StepMarkCursor.
        /// </summary>
        private void StepCursor()
        {
            Vector2 Goal;
            if (IsOnGrid)
            {
                Point CellPlace = GetCellPlace();
                Goal = new Vector2(CellPlace.X - 38, CellPlace.Y);
            }
            else
            {
                Goal = new Vector2(ArrayCommandPlace[Command].X - 14, ArrayCommandPlace[Command].Y + BoardTop + 5);
                if (Command == CommandFinish)
                {
                    Goal.Y += 5f;
                }
            }

            if (IsCursorPlaced)
            {
                CursorPlace += (Goal - CursorPlace) / CursorEase;
            }
            else
            {
                CursorPlace = Goal;
                IsCursorPlaced = true;
            }
        }

        public void Draw(CustomSpriteBatch g)
        {
            if (Sheet == null)
            {
                return;
            }

            Interface.BeginMenu(g, false, Rectangle.Empty);
            for (int Y = (int)-TileShift; Y < BrightSky2Interface.MenuHeight; Y += TileSize)
            {
                for (int X = (int)-TileShift; X < BrightSky2Interface.ScreenWidth; X += TileSize)
                {
                    Interface.DrawRect(g, Sheet, X, Y, TileSize, TileSize, TilePlace.X, TilePlace.Y, Color.White);
                }
            }

            DrawTitle(g);
            DrawName(g);
            DrawBoard(g, BoardLeft + BoardShadow, BoardTop + BoardShadow, Color.Black * 0.25f);
            DrawBoard(g, BoardLeft, BoardTop, Color.White);
            DrawLitCommands(g);
            DrawCharacters(g);
            if (Mode == Modes.Input || Mode == Modes.Opening)
            {
                Window.DrawSelectCursor(g, (int)CursorPlace.X, (int)CursorPlace.Y, Time, FullAlpha);
            }

            g.End();
            Dialog.Draw(g);
            float Cover = 0f;
            if (Mode == Modes.Opening)
            {
                Cover = 1f - FadeTime / (float)OpenFrames;
            }
            else if (Mode == Modes.Closing)
            {
                Cover = FadeTime / (float)CloseFrames;
            }

            if (Cover > 0f)
            {
                Interface.BeginMenu(g, false, Rectangle.Empty);
                Interface.FillBox(g, 0, 0, BrightSky2Interface.ScreenWidth, BrightSky2Interface.MenuHeight, Color.Black * Cover);
                g.End();
            }
        }

        private void DrawTitle(CustomSpriteBatch g)
        {
            string Title = KeywordTopic;
            if (Title == string.Empty)
            {
                Title = ActionCommandWindow.Fill(Messages.GetText(TitleMessage), OldName, 0);
            }

            int TitleWidth = Interface.Font.GetTextWidth(Title);
            int TitleLeft = (BrightSky2Interface.ScreenWidth - TitleWidth) / 2;
            Window.DrawVersatile1(g, new Rectangle(TitleLeft - 20, TitleTop - 22, TitleWidth + 44, MessageFont.LineHeight + 36), 1f, FullAlpha);
            Interface.Font.DrawText(g, Title, TitleLeft, TitleTop, FullAlpha, FullAlpha, FullAlpha, FullAlpha);
        }

        /// <summary>
        /// DrawSelectedWord.
        /// </summary>
        private void DrawName(CustomSpriteBatch g)
        {
            int FrameWidth = CharacterLimit * CharacterWidth + NameFrameOver;
            int Left = (BrightSky2Interface.ScreenWidth - FrameWidth) / 2;
            DrawNameFrame(g, Left + BoardShadow, NameFrameTop + BoardShadow, FrameWidth, Color.Black * 0.4f);
            DrawNameFrame(g, Left, NameFrameTop, FrameWidth, Color.White);
            for (int C = 0; C < CharacterLimit; ++C)
            {
                int LineLeft = Left + 0x20 + C * CharacterWidth;
                Interface.FillBox(g, LineLeft, 0x7F, LineLeft + 8, 0x81, Color.White * 0.5f);
                if (C < Name.Length)
                {
                    DrawCharacter(g, Name[C], Left + 0x1F + C * CharacterWidth, 0x67);
                }
            }

            if (CaretTime >= CaretShown)
            {
                int CaretLeft = Left + 0x1E + Caret * CharacterWidth;
                Interface.FillBox(g, CaretLeft, 0x65, CaretLeft + CharacterWidth, 0x7C, new Color(220, 220, 220) * 0.75f);
            }
        }

        private void DrawNameFrame(CustomSpriteBatch g, int Left, int Top, int Width, Color FrameColor)
        {
            int MiddleWidth = Width - 2 * NameFrameSide;
            Interface.DrawRect(g, Sheet, Left, Top, NameFrameSide, NameFrameHeight, 0, NameFrameV, FrameColor);
            Interface.DrawStretch(g, Sheet, Left + NameFrameSide, Top, MiddleWidth, NameFrameHeight, NameFrameSide, NameFrameV, NameFrameMiddle, NameFrameHeight, FrameColor);
            Interface.DrawRect(g, Sheet, Left + NameFrameSide + MiddleWidth, Top, NameFrameSide, NameFrameHeight, NameFrameSide + NameFrameMiddle, NameFrameV, FrameColor);
        }

        private void DrawBoard(CustomSpriteBatch g, int Left, int Top, Color BoardColor)
        {
            int V = 0;
            for (int P = 0; P < ArrayBoardPart.Length; ++P)
            {
                Interface.DrawStretch(g, Sheet, Left, Top, BoardWidth, ArrayBoardHeight[P], 0, V, BoardWidth, ArrayBoardPart[P], BoardColor);
                Top += ArrayBoardHeight[P];
                V += ArrayBoardPart[P];
            }
        }

        /// <summary>
        /// The set of characters shown, and the commands just pressed.
        /// </summary>
        private void DrawLitCommands(CustomSpriteBatch g)
        {
            int BoardCommand = CommandLetters + (int)Board;
            DrawLitCommand(g, BoardCommand, ArrayLitPicture[(int)Board]);
            for (int C = CommandLeft; C <= CommandInsert; ++C)
            {
                if (ArrayFlash[C] > 0)
                {
                    DrawLitCommand(g, C, ArrayLitPicture[C - CommandLeft + 2]);
                }
            }
        }

        private void DrawLitCommand(CustomSpriteBatch g, int LitCommand, Rectangle Picture)
        {
            Interface.DrawRect(g, Sheet, ArrayCommandPlace[LitCommand].X + BoardLeft, ArrayCommandPlace[LitCommand].Y + BoardTop, Picture.Width, Picture.Height,
                Picture.X, Picture.Y, Color.White);
        }

        private void DrawCharacters(CustomSpriteBatch g)
        {
            if (IsOnGrid)
            {
                Point CellPlace = GetCellPlace();
                Interface.FillBox(g, CellPlace.X - 2, CellPlace.Y, CellPlace.X + 12, CellPlace.Y + 21, new Color(255, 64, 64) * 0.5f);
            }

            Point GridPlace = ArrayGridPlace[(int)Board];
            string[] ArrayBoardLine = ArrayLine[(int)Board];
            for (int L = 0; L < ArrayBoardLine.Length; ++L)
            {
                for (int C = 0; C < ArrayBoardLine[L].Length; ++C)
                {
                    DrawCharacter(g, ArrayBoardLine[L][C], GridPlace.X + C * CellStep, GridPlace.Y + L * CellStep);
                }
            }
        }

        private void DrawCharacter(CustomSpriteBatch g, char Character, int X, int Y)
        {
            if (Character != ' ')
            {
                Interface.Font.DrawText(g, Character.ToString(), X, Y, FullAlpha, FullAlpha, FullAlpha, FullAlpha);
            }
        }
    }
}
