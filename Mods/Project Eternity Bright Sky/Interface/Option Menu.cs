using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The Options screen (InitMenuOption, MenuOptionKey, DrawMenuOption and OptionMenuDraw of memcard.cpp, the USA twelve rows with PAL
    /// positions): two pages of six rows slide side by side, each row its label and its value plates (the chosen one bright), and an EXIT
    /// button under them. A third page has the additions of the fan patch Dark Cloud Enhanced, written in the game's letters.
    /// The cursor is 10 * (row + 1) + column; Up and Down move between rows and to EXIT, Left and Right run in a ring over a
    /// row and the row six below it, L or R swap the pages. Cross on a row picks the column; on EXIT it closes, as Circle does anywhere; Square
    /// on EXIT puts the defaults back and Triangle the values the screen opened with. The screen fades in over 13 frames and out over 25, and
    /// only then writes its values (ExitMenuOption): there is no cancel. Callers draw the frozen scene, the help window (HelpMessage of
    /// allmenu.mes) and the Options icon.
    /// </summary>
    public class OptionMenu
    {
        private enum MenuStates { Closed, FadeIn, Run, FadeOut }

        public const string SheetName = "option2";
        public const int ExitHelpMessage = 0x171;
        public const int FirstHelpMessage = 0x15E;
        public const int NoHelp = -1;

        private const int PlateX = 0x50;
        private const int PlateY = 0x28;
        private const int PlateWidth = 0xAA;
        private const int PlateHeight = 0x28;
        private const int PlateU = 0xB3;
        private const int PlateV = 0x118;
        private const int HelpWindowX = 318;
        private const int HelpWindowY = 320;
        private const float HelpWindowColumns = 15.6f;
        private const float HelpWindowRows = 2.7f;
        private const int HelpTextX = 20;
        private const int HelpTextY = 12;
        private const int HelpRows = 4;

        private const int FadeInTicks = 12;
        private const int FadeOutTicks = 24;
        private const int FadeStep = 7;
        private const int FullAlpha = 0x80;
        private const int FirstCursor = 10;
        private const int PageRows = 6;
        private const int PageCount = 4;
        private const int TabLabelWidth = 64;
        private const int AddedLabelShiftX = 8;
        private const int AddedLabelShiftY = 5;
        private const int AddedHelpWidth = 262;
        private const string PatchTitle = "After Dark Cloud Enhanced";
        private const string OwnTitle = "Bright Sky";
        private const int PatchPage = 2;
        private const int OwnPage = 3;
        private const int PageShift = 60;
        private const int MapDensityRow = 6;
        private const int RowsTop = 86;
        private const int RowSpacing = 30;
        private const int ExitX = 430;
        private const int ExitY = 296;
        private const int ExitHandX = 402;
        private const int ExitHandY = 300;
        private const float FirstPageX = 136f;
        private const int PageWidth = 560;
        private const int OpeningHandX = 316;
        private const int FrameCycle = 30;
        private const int HandResetTicks = 0x107AC0;
        private const float HandRateX = 0.0805536583f;
        private const float HandRateY = 0.116355285f;

        /// <summary>
        /// label[] and kind[] of the USA screen: each row's label picture, and its kind (0 ON/OFF, 1 NORMAL/SPEEDY, 2 STEREO/MONO, 3 1/2/3/OFF).
        /// </summary>
        private static readonly int[] ArrayRowLabel = { 10, 8, 4, 5, 2, 3, 9, 11, 12, 13, 6, 7 };
        private static readonly int[] ArrayRowKind = { 0, 0, 1, 2, 0, 1, 3, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 };

        /// <summary>
        /// The labels of the third page and their help.
        /// </summary>
        private static readonly string[] ArrayAddedLabel = { "Element change", "Champions", "Weapon powers", "Villager quests", "Daily goods", "Allies in town",
            "Far monsters", "Light halos", "Lasting weapons", "Hard mode", "New game plus", "Auto save" };
        private static readonly string[] ArrayAddedHelp =
        {
            "Up and down of the cross change the element of the weapon in hand.",
            "Now and then a bigger, stronger monster haunts a floor and guards a treasure.",
            "Twelve of the best weapons have a power of their own.",
            "Some villagers ask for help in the dungeons and at the water.",
            "Each shop sells one more thing, which changes every day.",
            "The allies can walk in town in place of Toan.",
            "The monsters are seen from as far as the walls of the dungeon.",
            "The fires and the lamps shine around them.",
            "A weapon worn to nothing stays, all but harmless, until it is repaired.",
            "The monsters of the next floors have half as much life again and hit as much harder.",
            "Once the game is finished, a new one keeps the last save's weapons, bodies and money.",
            "The game is saved by itself on each floor and in town.",
        };

        private readonly BrightSkyInterface Interface;
        private readonly int[] ArrayFlag;
        private readonly int[] ArrayPreviousFlag;
        private readonly BrightSkyOptions Options;
        private Texture2D Sheet;
        private MenuStates State;
        private int Cursor;
        private bool IsOnExit;
        private int StepCount;
        private float CursorX;
        private float CursorY;
        private float PageX;
        private int HandTicks;
        private int FrameTicks;

        public int SoundToPlay;

        /// <summary>
        /// Set once the screen has written its values; whoever keeps the settings saves and applies them, then clears it.
        /// </summary>
        public bool IsWritten;

        public OptionMenu(BrightSkyInterface Interface, BrightSkyOptions Options)
        {
            this.Interface = Interface;
            this.Options = Options;
            IsWritten = false;
            ArrayFlag = new int[BrightSkyOptions.RowCount];
            ArrayPreviousFlag = new int[BrightSkyOptions.RowCount];
            State = MenuStates.Closed;
            SoundToPlay = SaveBoardMenu.NoSound;
            IsOnExit = false;
        }

        public bool IsOpen
        {
            get
            {
                return State != MenuStates.Closed;
            }
        }

        /// <summary>
        /// OptionMenuFadeOutStart: the screen is fading out, which lets its caller bring the icons back.
        /// </summary>
        public bool IsFadingOut
        {
            get
            {
                return State == MenuStates.FadeOut;
            }
        }

        /// <summary>
        /// The help the caller shows: the row's (0x15E + row) or EXIT's (0x171) once the screen runs, else none.
        /// </summary>
        public int HelpMessage
        {
            get
            {
                if (State != MenuStates.Run)
                {
                    return NoHelp;
                }

                if (IsOnExit)
                {
                    return ExitHelpMessage;
                }

                if (GetRow() >= BrightSkyOptions.FirstAddedRow)
                {
                    return NoHelp;
                }

                return FirstHelpMessage + GetRow();
            }
        }

        /// <summary>
        /// The help of a row of the third page, which the game has no message for, or no line.
        /// </summary>
        public List<string> GetAddedHelp()
        {
            if (State != MenuStates.Run || IsOnExit || GetRow() < BrightSkyOptions.FirstAddedRow)
            {
                return new List<string>();
            }

            return Interface.Font.FitToWidth(ArrayAddedHelp[GetRow() - BrightSkyOptions.FirstAddedRow], AddedHelpWidth, GaijiFont.MenuStyle);
        }

        public void LoadSheet(GraphicsDevice Device, List<string> ListLoadError)
        {
            if (Device != null && Sheet == null)
            {
                Sheet = Interface.GetCharacterSheet(Device, SheetName, ListLoadError);
            }
        }

        /// <summary>
        /// InitMenuOption: the values copied twice (the ones shown and the ones to come back to), the cursor on the first row's first column
        /// (whatever its value), the hand at its start and the first page shown. Whether the hand was on EXIT is kept from the last time.
        /// </summary>
        public void Open()
        {
            Array.Copy(Options.ArrayValue, ArrayFlag, BrightSkyOptions.RowCount);
            Array.Copy(Options.ArrayValue, ArrayPreviousFlag, BrightSkyOptions.RowCount);
            Cursor = FirstCursor;
            CursorX = OpeningHandX;
            CursorY = RowsTop;
            PageX = FirstPageX;
            StepCount = 0;
            State = MenuStates.FadeIn;
        }

        public void Close()
        {
            State = MenuStates.Closed;
        }

        private int GetRow()
        {
            return Cursor / 10 - 1;
        }

        private int GetPage()
        {
            return GetRow() / PageRows;
        }

        private int GetColumn()
        {
            return Cursor % 10;
        }

        /// <summary>
        /// One frame with the pads pressed this frame (ShopBoardMenu's bits). True once the fade-out has ended and the values are written.
        /// </summary>
        public bool Update(int PadBits)
        {
            switch (State)
            {
                case MenuStates.Closed:
                    return true;

                case MenuStates.FadeIn:
                    ++StepCount;
                    if (StepCount > FadeInTicks)
                    {
                        State = MenuStates.Run;
                        StepCount = 0;
                    }
                    break;

                case MenuStates.Run:
                    UpdateRun(PadBits);
                    HandTicks = (HandTicks + 1) % HandResetTicks;
                    FrameTicks = (FrameTicks + 1) % FrameCycle;
                    break;

                case MenuStates.FadeOut:
                    ++StepCount;
                    if (StepCount > FadeOutTicks)
                    {
                        Array.Copy(ArrayFlag, Options.ArrayValue, BrightSkyOptions.RowCount);
                        IsWritten = true;
                        State = MenuStates.Closed;
                        return true;
                    }
                    break;
            }

            float PageTarget = FirstPageX - PageWidth * GetPage();
            PageX += (PageTarget - PageX) / 4f;
            Point Target = GetHandTarget();
            CursorX += (Target.X - CursorX) / 4f;
            CursorY += (Target.Y - CursorY) / 4f;
            return false;
        }

        /// <summary>
        /// MenuOptionKey's RUN step (NTSC rows): the pages, the rows or the EXIT button, then Circle anywhere; SE 0 whenever the cursor moved.
        /// </summary>
        private void UpdateRun(int PadBits)
        {
            int OldCursor = Cursor;
            bool WasOnExit = IsOnExit;
            if ((PadBits & ShopBoardMenu.PadR1) != 0)
            {
                TurnPage(1);
            }
            else if ((PadBits & ShopBoardMenu.PadL1) != 0)
            {
                TurnPage(PageCount - 1);
            }

            if (IsOnExit)
            {
                UpdateExitButton(PadBits);
            }
            else
            {
                UpdateRows(PadBits);
            }

            if (State == MenuStates.Run && (PadBits & ShopBoardMenu.PadCircle) != 0)
            {
                StartFadeOut();
            }

            if ((OldCursor != Cursor || WasOnExit != IsOnExit) && SoundToPlay == SaveBoardMenu.NoSound)
            {
                SoundToPlay = DungeonSoundNumbers.MenuCursor;
            }
        }

        private void TurnPage(int PageStep)
        {
            int NewPage = (GetPage() + PageStep) % PageCount;
            Cursor += PageShift * (NewPage - GetPage());
        }

        private void UpdateRows(int PadBits)
        {
            int Row = GetRow();
            if ((PadBits & ShopBoardMenu.PadDown) != 0)
            {
                if (Row % PageRows == PageRows - 1)
                {
                    IsOnExit = true;
                    return;
                }

                Cursor += 10;
            }

            if ((PadBits & ShopBoardMenu.PadUp) != 0)
            {
                if (Row % PageRows == 0)
                {
                    IsOnExit = true;
                    return;
                }

                Cursor -= 10;
            }

            if ((PadBits & ShopBoardMenu.PadRight) != 0)
            {
                ++Cursor;
                if ((GetRow() == MapDensityRow && GetColumn() == 4) || (GetRow() != MapDensityRow && GetColumn() == 2))
                {
                    Cursor -= GetColumn();
                    TurnPage(1);
                }
            }

            if ((PadBits & ShopBoardMenu.PadLeft) != 0)
            {
                if (GetColumn() > 0)
                {
                    --Cursor;
                }
                else
                {
                    TurnPage(PageCount - 1);
                    Cursor += BrightSkyOptions.GetMaximum(GetRow());
                }
            }

            if (GetRow() != MapDensityRow && GetColumn() >= 2)
            {
                Cursor -= GetColumn() - 1;
            }

            if ((PadBits & ShopBoardMenu.PadCross) != 0)
            {
                SoundToPlay = DungeonSoundNumbers.MenuConfirm;
                ArrayFlag[GetRow()] = GetColumn();
            }
        }

        /// <summary>
        /// The EXIT button: Down goes back to the first row of the first page (or, from another page, the last row of the one before, as the game
        /// does), Up to the last row of the page shown; Cross closes; Square puts the defaults back, Triangle the values the screen opened with.
        /// </summary>
        private void UpdateExitButton(int PadBits)
        {
            if ((PadBits & ShopBoardMenu.PadDown) != 0)
            {
                IsOnExit = false;
                if (GetPage() == 0)
                {
                    Cursor = FirstCursor;
                }
                else
                {
                    Cursor = 10 * PageRows * GetPage();
                }
            }
            else if ((PadBits & ShopBoardMenu.PadUp) != 0)
            {
                IsOnExit = false;
                Cursor = 10 * PageRows * (GetPage() + 1);
            }
            else if ((PadBits & ShopBoardMenu.PadCross) != 0)
            {
                StartFadeOut();
            }
            else if ((PadBits & ShopBoardMenu.PadSquare) != 0)
            {
                BrightSkyOptions.SetDefaults(ArrayFlag);
            }
            else if ((PadBits & ShopBoardMenu.PadTriangle) != 0)
            {
                Array.Copy(ArrayPreviousFlag, ArrayFlag, BrightSkyOptions.RowCount);
            }
        }

        private void StartFadeOut()
        {
            SoundToPlay = DungeonSoundNumbers.MenuRefuse;
            State = MenuStates.FadeOut;
            StepCount = 0;
        }

        /// <summary>
        /// Where the hand points: EXIT, or the cell (71 apart; 36 apart for the map density's numbers, its OFF at 456), on its row's line.
        /// </summary>
        private Point GetHandTarget()
        {
            if (IsOnExit)
            {
                return new Point(ExitHandX, ExitHandY);
            }

            int Row = GetRow();
            int Column = GetColumn();
            int X = 348 + 71 * Column;
            if (Row == MapDensityRow)
            {
                X = 348 + 36 * Column;
                if (Column == 3)
                {
                    X = 456;
                }
            }

            return new Point(X, RowsTop + RowSpacing * (Row % PageRows));
        }

        private int GetAlpha()
        {
            if (State == MenuStates.FadeIn)
            {
                return Math.Min(StepCount * FadeStep, FullAlpha);
            }

            if (State == MenuStates.FadeOut)
            {
                return Math.Max(FullAlpha - StepCount * FadeStep, 0);
            }

            return FullAlpha;
        }

        /// <summary>
        /// DrawMenuOption: the pages at the slid place, EXIT, the page tabs; while running, the corner frame and the floating hand.
        /// </summary>
        public void Draw(CustomSpriteBatch g)
        {
            if (State == MenuStates.Closed || Sheet == null)
            {
                return;
            }

            int Alpha = GetAlpha();
            Color SpriteColor = BrightSkyInterface.GetAlpha(Alpha);
            int X = (int)PageX;
            for (int R = 0; R < BrightSkyOptions.RowCount; ++R)
            {
                DrawRow(g, R, X + PageWidth * (R / PageRows), RowsTop + RowSpacing * (R % PageRows), SpriteColor, Alpha);
            }

            Interface.DrawText(g, PatchTitle, X + PageWidth * PatchPage + AddedLabelShiftX, RowsTop + RowSpacing * PageRows + AddedLabelShiftY, GaijiFont.MenuStyle, Alpha);
            Interface.DrawText(g, OwnTitle, X + PageWidth * OwnPage + AddedLabelShiftX, RowsTop + RowSpacing * PageRows + AddedLabelShiftY, GaijiFont.MenuStyle, Alpha);

            Interface.DrawStretchedSprite(g, Sheet, new Rectangle(ExitX, ExitY, 60, 29), 452, 226, 60, 29, SpriteColor);
            DrawPageTabs(g, SpriteColor);

            if (State != MenuStates.Run)
            {
                return;
            }

            DrawFrame(g, SpriteColor);
            int HandX = (int)(CursorX + 7 * Math.Cos(HandRateX * HandTicks));
            int HandY = (int)(CursorY + 5 * Math.Sin(HandRateY * HandTicks));
            Interface.DrawSprite(g, Sheet, HandX + 5, HandY + 3, 210, 248, 32, 32, BrightSkyInterface.GetColor(0, 0, 0, (Alpha * 100) >> 7));
            Interface.DrawSprite(g, Sheet, HandX, HandY, 210, 248, 32, 32, SpriteColor);
        }

        /// <summary>
        /// The game's tabs name the other of its two pages. Those that lead to the third page and back from it only keep their arrows.
        /// </summary>
        private void DrawPageTabs(CustomSpriteBatch g, Color SpriteColor)
        {
            switch (GetPage())
            {
                case 0:
                    Interface.DrawStretchedSprite(g, Sheet, new Rectangle(520, 180, 96, 32), 416, 288, 96, 32, SpriteColor);
                    break;

                case 1:
                    Interface.DrawStretchedSprite(g, Sheet, new Rectangle(32, 180, 96, 32), 416, 256, 96, 32, SpriteColor);
                    Interface.DrawStretchedSprite(g, Sheet, new Rectangle(520 + TabLabelWidth, 180, 96 - TabLabelWidth, 32), 416 + TabLabelWidth, 288, 96 - TabLabelWidth, 32,
                        SpriteColor);
                    break;

                default:
                    Interface.DrawStretchedSprite(g, Sheet, new Rectangle(32, 180, 96 - TabLabelWidth, 32), 416 + TabLabelWidth, 256, 96 - TabLabelWidth, 32,
                        SpriteColor);
                    break;
            }
        }

        /// <summary>
        /// OPTION_OPEN_TITLE: opened from the title, the screen has its own name plate and the help window the menus' bar shows elsewhere.
        /// </summary>
        public void DrawTitleHelp(CustomSpriteBatch g, byte[] ArrayMenuMessage)
        {
            if (State == MenuStates.Closed || Sheet == null)
            {
                return;
            }

            int Alpha = GetAlpha();
            Interface.DrawStretchedSprite(g, Sheet, new Rectangle(PlateX, PlateY, PlateWidth, PlateHeight), PlateU, PlateV, PlateWidth, PlateHeight,
                BrightSkyInterface.GetAlpha(Alpha));
            Interface.DrawHelpWindow(g, HelpWindowX, HelpWindowY, HelpWindowColumns, HelpWindowRows, Alpha);
            List<string> ListAddedHelp = GetAddedHelp();
            if (ListAddedHelp.Count > 0)
            {
                Interface.DrawHelpLines(g, ListAddedHelp, HelpWindowX + HelpTextX, HelpWindowY + HelpTextY, Alpha);
                return;
            }

            if (ArrayMenuMessage == null || HelpMessage == NoHelp)
            {
                return;
            }

            short[] ArrayCode = MonsterScript.ReadMessageCodes(ArrayMenuMessage, 0, HelpMessage);
            if (ArrayCode == null)
            {
                return;
            }

            DungeonEventMessage RowMessage = new DungeonEventMessage(ArrayCode);
            if (RowMessage.ListPage.Count == 0)
            {
                return;
            }

            List<DungeonEventLine> ListLine = RowMessage.ListPage[0];
            int LineCount = Math.Min(ListLine.Count, HelpRows);
            int CentreY = GaijiFont.MenuStyle.CharHeight * (HelpRows - LineCount) / 2;
            for (int L = 0; L < LineCount; ++L)
            {
                Interface.DrawText(g, ListLine[L].MarkedText, HelpWindowX + HelpTextX, HelpWindowY + HelpTextY + CentreY + L * GaijiFont.MenuStyle.CharHeight,
                    GaijiFont.MenuStyle, Alpha);
            }
        }

        /// <summary>
        /// One row: the label, then the value plates (the chosen word bright, the other dim) or, for the map density, three numbers and OFF.
        /// </summary>
        private void DrawRow(CustomSpriteBatch g, int Row, int X, int Y, Color SpriteColor, int Alpha)
        {
            if (Row >= BrightSkyOptions.FirstAddedRow)
            {
                Interface.DrawText(g, ArrayAddedLabel[Row - BrightSkyOptions.FirstAddedRow], X + AddedLabelShiftX, Y + AddedLabelShiftY, GaijiFont.MenuStyle, Alpha);
            }
            else
            {
                DrawLabel(g, ArrayRowLabel[Row], X, Y, SpriteColor);
            }

            DrawValues(g, Row, X, Y, SpriteColor);
        }

        private void DrawLabel(CustomSpriteBatch g, int Label, int X, int Y, Color SpriteColor)
        {
            int LabelU = 0;
            int LabelV = Label * 24;
            if (Label >= 7)
            {
                LabelU = 210;
                LabelV = (Label - 7) * 24;
            }

            Interface.DrawStretchedSprite(g, Sheet, new Rectangle(X, Y + 1, 210, 24), LabelU, LabelV, 210, 24, SpriteColor);
        }

        private void DrawValues(CustomSpriteBatch g, int Row, int X, int Y, Color SpriteColor)
        {
            int Value = ArrayFlag[Row];
            int Kind = ArrayRowKind[Row];
            if (Kind < 3)
            {
                Interface.DrawStretchedSprite(g, Sheet, new Rectangle(X + 238, Y + 1, 64, 23), 64 * Value, 176 + 48 * Kind + 1, 64, 24, SpriteColor);
                int SecondU = 0;
                if (Value == 0)
                {
                    SecondU = 64;
                }

                Interface.DrawStretchedSprite(g, Sheet, new Rectangle(X + 310, Y + 1, 64, 23), SecondU, 176 + 24 * (2 * Kind + 1) + 1, 64, 24, SpriteColor);
                return;
            }

            for (int J = 0; J < 3; ++J)
            {
                int U = 160;
                if (J == Value)
                {
                    U = 128;
                }

                Interface.DrawStretchedSprite(g, Sheet, new Rectangle(X + 238 + 36 * J, Y + 1, 32, 23), U, 176 + 24 * J + 1, 32, 24, SpriteColor);
            }

            int OffU = 64;
            if (Value == BrightSkyOptions.MapHidden)
            {
                OffU = 0;
            }

            Interface.DrawStretchedSprite(g, Sheet, new Rectangle(X + 346, Y + 1, 64, 23), OffU, 199, 64, 24, SpriteColor);
        }

        /// <summary>
        /// The corner frame round the target cell, shrinking by 0.2 a frame over 30 frames, then snapping back.
        /// </summary>
        private void DrawFrame(CustomSpriteBatch g, Color SpriteColor)
        {
            Point Target = GetHandTarget();
            int Width = 60;
            if (IsOnExit)
            {
                Width = 64;
            }
            else if (GetRow() == MapDensityRow && GetColumn() < 3)
            {
                Width = 36;
            }

            float Shrink = 0.2f * FrameTicks;
            int Left = (int)(Target.X + 20 + Shrink);
            int Top = (int)(Target.Y - 9 + Shrink);
            int Right = (int)(Target.X + 20 + Width - Shrink);
            int Bottom = (int)(Target.Y + 17 - Shrink);
            Interface.DrawSprite(g, Sheet, Left, Top, 178, 248, 16, 16, SpriteColor);
            Interface.DrawSprite(g, Sheet, Right, Top, 194, 248, 16, 16, SpriteColor);
            Interface.DrawSprite(g, Sheet, Left, Bottom, 178, 264, 16, 16, SpriteColor);
            Interface.DrawSprite(g, Sheet, Right, Bottom, 194, 264, 16, 16, SpriteColor);
        }
    }
}
