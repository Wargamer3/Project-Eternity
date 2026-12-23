using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The board the game shows before a dungeon (InitDunEnterMenu, DunEnterMenuKey and DunEnterDraw of menu_dungeon.cpp): the dungeon's own
    /// background (frame), its name plate, then one row per floor entered, each with its name and number, the boss's chamber on the last
    /// floor, the Atla of the floor and the monsters killed there. Up and Down move the hand, Left, Right, L and R jump five floors, held
    /// directions repeat after 30 frames every 5; Cross enters the floor and the board fades to black. The board fades in over 30 frames
    /// (6 a frame) and out over 46 (9 a frame).
    /// The game reaches the board from the town, which Bright Sky has not: before it Bright Sky shows the dungeons' name plates of the same
    /// sheet over the highlighted dungeon's background, with the same hand and fades, and Circle goes back from the board to them, then out.
    /// </summary>
    public class DungeonEntranceMenu
    {
        public enum MenuStates { Closed, DungeonFadeIn, DungeonSelect, DungeonFadeOut, FloorFadeIn, FloorSelect, FloorFadeOut, Continue, NewGame }

        public enum MenuResults { None, Enter, Exit, Continue, NewGame }

        public const int PadUp = 1;
        public const int PadDown = 2;
        public const int PadLeft = 4;
        public const int PadRight = 8;
        public const int PadL = 16;
        public const int PadR = 32;
        public const int PadConfirm = 64;
        public const int PadCancel = 128;

        /// <summary>
        /// GamePad.SetAutoRepeat(PAD_L2 | PAD_R2 | PAD_L1 | PAD_R1 | PAD_DPAD, 30, 5).
        /// </summary>
        public const int RepeatDelay = 30;
        public const int RepeatInterval = 5;
        private const int RepeatedPads = PadUp | PadDown | PadLeft | PadRight | PadL | PadR;

        public const int FadeInTicks = 30;
        public const int FadeInStep = 6;
        public const int FadeOutTicks = 46;
        public const int FadeOutStep = 9;

        public const int VisibleRows = 5;
        public const int PageRows = 5;
        public const int RowHeight = 40;
        public const int MaximumKills = 999;

        /// <summary>
        /// The board's corner (DunEnterBoard(0x46, 0x5A)) and the list's rest line for the first floor (118).
        /// </summary>
        private const int BoardX = 0x46;
        private const int BoardY = 0x5A;
        private const int ListTop = 118;
        private const int ListClipTop = 0x19;
        private const int ListClipBottom = 0xEF;
        private const int ScrollBarTop = 122;
        private const float ScrollBarTravel = 108f;
        private const float ScrollBarLength = 540f;

        private const int CursorTop = 0x74;
        private const int CursorFrameLeft = 94;
        private const int CursorFrameRight = 204;
        private const int CursorFrameHeight = 0x18;
        private const float CursorFrameWave = 0.2f;
        private const int CursorFrameWaveTicks = 30;
        private const int HandX = 0x46;
        private const int HandShadowX = 0x49;
        private const int HandShadowY = 2;

        /// <summary>
        /// DrawObjectVibe: the hand sways 7 across and 5 down as the frames pass.
        /// </summary>
        private const float VibeSwayX = 7f;
        private const float VibeSwayY = 5f;
        private const float VibeRateX = 0.08055366f;
        private const float VibeRateY = 0.1163553f;

        /// <summary>
        /// The message window's text line (CommonMenuMes2: text_y 0x158, centred on 0x148) and its frame, as the stay frame draws it.
        /// </summary>
        private const int MessageY = 0x158 + 10;
        private const int MessageCenterX = 0x148;
        private const int MessageFrameX = 16;
        private const int MessageFrameY = 14;
        private const int MessageWindowAlpha = 100;
        private const string FloorMessage = "Select floor to be explored.";
        private const string DungeonMessage = "Select dungeon to be explored.";

        /// <summary>
        /// The dungeon plates of the Bright Sky dungeon list, centred one under the other.
        /// </summary>
        private const int PlateWidth = 0x100;
        private const int PlateHeight = 0x28;
        private const int DungeonListX = (BrightSkyInterface.ScreenWidth - PlateWidth) / 2;
        private const int DungeonListY = 0x80;
        private const int DungeonRowHeight = 0x30;
        private const int DungeonHandOffsetX = 0x30;
        private const int DungeonHandOffsetY = 4;

        /// <summary>
        /// The Continue row above the dungeons (SelectedDungeon -1) while a save exists: the save board's memory card and LOAD pictures
        /// (the title's Load, which TitleInit points at when InitExistData finds a save).
        /// </summary>
        public const int ContinueRow = -1;

        /// <summary>
        /// The New Game row, the list's first (the title's NEW GAME): it stands right over the dungeons while there is nothing to continue.
        /// </summary>
        public const int NewGameRow = -2;
        private const string NewGameTitle = "New Game";
        private const int NewGameTitleY = 8;
        private const int ContinueCardX = DungeonListX + 0x40;
        private const int ContinueTitleX = DungeonListX + 0x84;

        /// <summary>
        /// DrawDunEnterFloorName's name_width for English US (GetMenuLangFlag() 1): how far right of the floor's name its number ends.
        /// </summary>
        private static readonly int[] ArrayNameWidth = { 0x52, 0x68, 0x60, 0x60, 0x38, 0x30, 0x64 };

        /// <summary>
        /// maxFloorTbl: the floors of each dungeon, its boss's included.
        /// </summary>
        private static readonly int[] ArrayMaximumFloor = { 15, 17, 18, 18, 15, 25, 100 };

        private static readonly GaijiTextStyle NewGameStyle = new GaijiTextStyle(16, 24, true, false, GaijiTextStyle.Edges.Double, GaijiFont.White);

        private readonly BrightSkyInterface Interface;
        private readonly Texture2D BoardSheet;
        private readonly Texture2D FloorNameSheet;
        private readonly Texture2D[] ArrayFrameSheet;
        private readonly List<DungeonFloorSetup> ListDungeon;
        private readonly List<DungeonRecord> ListRecord;

        public MenuStates State;

        /// <summary>
        /// Whether the Continue row shows, and the save board's sheet it is drawn from.
        /// </summary>
        public bool HasContinue;

        /// <summary>
        /// Whether the New Game row shows: the opening it plays was imported.
        /// </summary>
        public bool HasNewGame;

        /// <summary>
        /// Whether the Demon Shaft, the list's last dungeon, is listed: the game reaches it only by its world map place once cleared.
        /// </summary>
        public bool IsDemonShaftShown;
        private const int DemonShaftNumber = 6;
        public Texture2D ContinueSheet;

        /// <summary>
        /// The dungeon, as its place in the list of dungeons; the floor the hand is on, counted from 0 as the game does (the floor entered is
        /// one more); the first row shown and the floors listed.
        /// </summary>
        public int SelectedDungeon;
        public int SelectedFloor;
        public int ScrollTop;
        public int FloorCount;

        private int Counter;
        private int HeldBits;
        private int HeldTicks;
        private int VibeTicks;
        private int WaveTicks;

        private float ListY;
        private float ScrollBarY;
        private int[] ArrayMaximumAtla;
        private int[] ArrayCollectedAtla;
        private int[] ArrayKills;

        public bool IsOpen
        {
            get
            {
                return State != MenuStates.Closed;
            }
        }

        public DungeonEntranceMenu(BrightSkyInterface Interface, Texture2D BoardSheet, Texture2D FloorNameSheet, Texture2D[] ArrayFrameSheet,
            List<DungeonFloorSetup> ListDungeon, List<DungeonRecord> ListRecord)
        {
            this.Interface = Interface;
            this.BoardSheet = BoardSheet;
            this.FloorNameSheet = FloorNameSheet;
            this.ArrayFrameSheet = ArrayFrameSheet;
            this.ListDungeon = ListDungeon;
            this.ListRecord = ListRecord;
            State = MenuStates.Closed;
            ArrayMaximumAtla = new int[0];
            ArrayCollectedAtla = new int[0];
            ArrayKills = new int[0];
            SelectedDungeon = 0;
        }

        /// <summary>
        /// Opens on the dungeon list, the hand on the dungeon given.
        /// </summary>
        public void Open(int Dungeon)
        {
            SelectedDungeon = GetNearestRow(Dungeon, -1);
            State = MenuStates.DungeonFadeIn;
            Counter = 0;
            HeldTicks = 0;
        }

        /// <summary>
        /// Back to the dungeon list once the save board closed without loading.
        /// </summary>
        public void ResumeList()
        {
            State = MenuStates.DungeonSelect;
            HeldTicks = 0;
        }

        /// <summary>
        /// The dungeons listed: all but the Demon Shaft until the game is cleared.
        /// </summary>
        private int GetShownDungeonCount()
        {
            if (!IsDemonShaftShown && ListDungeon.Count > 0 && ListDungeon[ListDungeon.Count - 1].Number == DemonShaftNumber)
            {
                return ListDungeon.Count - 1;
            }

            return ListDungeon.Count;
        }

        private int GetFirstRow()
        {
            if (HasNewGame)
            {
                return NewGameRow;
            }

            if (HasContinue)
            {
                return ContinueRow;
            }

            return 0;
        }

        /// <summary>
        /// The row the hand stands on for one asked for, within the list; the missing Continue row is stepped over the way the hand goes.
        /// </summary>
        private int GetNearestRow(int Row, int Direction)
        {
            if (Row == ContinueRow && !HasContinue)
            {
                Row += Direction;
            }

            return Math.Max(GetFirstRow(), Math.Min(GetShownDungeonCount() - 1, Row));
        }

        /// <summary>
        /// The line a row of the dungeon list is drawn from.
        /// </summary>
        private int GetRowY(int Row)
        {
            if (Row == NewGameRow && !HasContinue)
            {
                Row = ContinueRow;
            }

            return DungeonListY + Row * DungeonRowHeight;
        }

        /// <summary>
        /// Closes the board at once, without its fade: the screen entering a dungeon by itself.
        /// </summary>
        public void Close()
        {
            State = MenuStates.Closed;
        }

        /// <summary>
        /// InitDunEnterMenu for the selected dungeon: the floors entered (floor_reached + 1, at least 1), the Atla and kills of each (kills shown
        /// up to 999), the hand on the first floor whose Atla are not all found, else on the deepest, and the list scrolled to show it.
        /// </summary>
        public void OpenFloors()
        {
            DungeonFloorSetup Setup = ListDungeon[SelectedDungeon];
            DungeonRecord Record = ListRecord[SelectedDungeon];
            int MaximumFloor = GetMaximumFloor(Setup);
            FloorCount = 1;
            if (Record.FloorReached >= 0)
            {
                FloorCount = Math.Min(Record.FloorReached + 1, MaximumFloor);
            }

            ArrayMaximumAtla = new int[MaximumFloor];
            ArrayCollectedAtla = new int[MaximumFloor];
            ArrayKills = new int[MaximumFloor];
            int FirstOpen = -1;
            for (int F = 0; F < MaximumFloor; ++F)
            {
                if (F < Record.ArrayKills.Length)
                {
                    ArrayKills[F] = Math.Min(MaximumKills, Record.ArrayKills[F]);
                }

                ArrayMaximumAtla[F] = Record.GetMaximumAtla(F);
                ArrayCollectedAtla[F] = Record.GetCollectedAtla(F);

                if (FirstOpen == -1 && ArrayMaximumAtla[F] != ArrayCollectedAtla[F])
                {
                    FirstOpen = F;
                }
            }

            SelectedFloor = FloorCount - 1;
            if (FirstOpen > -1)
            {
                SelectedFloor = FirstOpen;
            }

            ScrollTop = SelectedFloor;
            if (ScrollTop > FloorCount - VisibleRows)
            {
                ScrollTop = Math.Max(0, FloorCount - VisibleRows);
            }

            ListY = ListTop - RowHeight * ScrollTop;
            ScrollBarY = ScrollBarTop + ScrollBarTravel * ScrollTop / Math.Max(VisibleRows, FloorCount);
            State = MenuStates.FloorFadeIn;
            Counter = 0;
            HeldTicks = 0;
        }

        /// <summary>
        /// The floors of a dungeon as the board counts them: maxFloorTbl for the game's dungeons, else the random floors and the boss's.
        /// </summary>
        public static int GetMaximumFloor(DungeonFloorSetup Setup)
        {
            if (Setup.Number >= 0 && Setup.Number < ArrayMaximumFloor.Length)
            {
                return ArrayMaximumFloor[Setup.Number];
            }

            return Setup.BossFloorNumber;
        }

        /// <summary>
        /// One frame with the pads held now (Pad bits). Enter once the board has faded out on a floor, Exit once the dungeon list has.
        /// </summary>
        public MenuResults Update(int Pad, DungeonSounds Sounds)
        {
            int DownBits = GetDownBits(Pad);
            ++VibeTicks;
            switch (State)
            {
                case MenuStates.DungeonFadeIn:
                case MenuStates.FloorFadeIn:
                    ++Counter;
                    if (Counter > FadeInTicks)
                    {
                        Counter = 0;
                        if (State == MenuStates.DungeonFadeIn)
                        {
                            State = MenuStates.DungeonSelect;
                        }
                        else
                        {
                            State = MenuStates.FloorSelect;
                        }
                    }

                    break;

                case MenuStates.DungeonSelect:
                    UpdateDungeonSelect(DownBits, Sounds);
                    if (State == MenuStates.Continue)
                    {
                        return MenuResults.Continue;
                    }

                    if (State == MenuStates.NewGame)
                    {
                        // The board stays closed behind the storybook, which fades in from black.
                        State = MenuStates.Closed;
                        return MenuResults.NewGame;
                    }
                    break;

                case MenuStates.FloorSelect:
                    UpdateFloorSelect(DownBits, Sounds);
                    break;

                case MenuStates.DungeonFadeOut:
                    ++Counter;
                    if (Counter > FadeOutTicks)
                    {
                        State = MenuStates.Closed;
                        return MenuResults.Exit;
                    }

                    break;

                case MenuStates.FloorFadeOut:
                    ++Counter;
                    if (Counter > FadeOutTicks)
                    {
                        State = MenuStates.Closed;
                        return MenuResults.Enter;
                    }

                    break;
            }

            return MenuResults.None;
        }

        /// <summary>
        /// GamePad.Down with the menu's auto-repeat: a pad counts on the frame it is pressed, then, held, after RepeatDelay frames and every
        /// RepeatInterval after that. Cross and Circle count only when pressed.
        /// </summary>
        private int GetDownBits(int Pad)
        {
            int PressedBits = Pad & ~HeldBits;
            int HeldRepeated = Pad & RepeatedPads;
            if (HeldRepeated != 0 && (HeldBits & RepeatedPads) == HeldRepeated)
            {
                ++HeldTicks;
            }
            else
            {
                HeldTicks = 0;
            }

            HeldBits = Pad;
            if (HeldTicks >= RepeatDelay && (HeldTicks - RepeatDelay) % RepeatInterval == 0)
            {
                PressedBits |= HeldRepeated;
            }

            return PressedBits;
        }

        private void UpdateDungeonSelect(int DownBits, DungeonSounds Sounds)
        {
            int OldDungeon = SelectedDungeon;
            if ((DownBits & PadUp) != 0)
            {
                SelectedDungeon = GetNearestRow(SelectedDungeon - 1, -1);
            }
            else if ((DownBits & PadDown) != 0)
            {
                SelectedDungeon = GetNearestRow(SelectedDungeon + 1, 1);
            }

            if (OldDungeon != SelectedDungeon)
            {
                Sounds.Play(DungeonSoundNumbers.MenuCursor);
            }

            if ((DownBits & PadConfirm) != 0 && SelectedDungeon == NewGameRow)
            {
                Sounds.Play(DungeonSoundNumbers.MenuConfirm);
                State = MenuStates.NewGame;
            }
            else if ((DownBits & PadConfirm) != 0 && SelectedDungeon == ContinueRow)
            {
                Sounds.Play(DungeonSoundNumbers.MenuConfirm);
                State = MenuStates.Continue;
            }
            else if ((DownBits & PadConfirm) != 0)
            {
                Sounds.Play(DungeonSoundNumbers.MenuConfirm);
                OpenFloors();
            }
            else if ((DownBits & PadCancel) != 0)
            {
                Sounds.Play(DungeonSoundNumbers.MenuRefuse);
                State = MenuStates.DungeonFadeOut;
                Counter = 0;
            }
        }

        /// <summary>
        /// DunEnterMenuKey's DUN_ENTER_SELECT: the hand moves, the list follows, a jump of more than four rows places the list at once, and any
        /// move sounds the cursor.
        /// </summary>
        private void UpdateFloorSelect(int DownBits, DungeonSounds Sounds)
        {
            int OldFloor = SelectedFloor;
            int OldTop = ScrollTop;
            if ((DownBits & PadUp) != 0)
            {
                --SelectedFloor;
                if (SelectedFloor < ScrollTop)
                {
                    --ScrollTop;
                }
            }
            else if ((DownBits & PadDown) != 0)
            {
                ++SelectedFloor;
                if (ScrollTop + VisibleRows - 1 < SelectedFloor)
                {
                    ++ScrollTop;
                }
            }
            else if ((DownBits & (PadR | PadRight)) != 0)
            {
                ScrollTop += PageRows;
                SelectedFloor += PageRows;
            }
            else if ((DownBits & (PadL | PadLeft)) != 0)
            {
                ScrollTop -= PageRows;
                SelectedFloor -= PageRows;
            }

            if (ScrollTop < 0 || SelectedFloor < 0)
            {
                SelectedFloor = 0;
                ScrollTop = 0;
            }

            if (FloorCount - 1 < SelectedFloor)
            {
                SelectedFloor = FloorCount - 1;
                ScrollTop = Math.Max(0, SelectedFloor - (VisibleRows - 1));
            }

            if (FloorCount > VisibleRows)
            {
                if (ScrollTop > FloorCount - VisibleRows)
                {
                    ScrollTop = FloorCount - VisibleRows;
                }
            }
            else if (SelectedFloor > FloorCount - 1 || ScrollTop > FloorCount - 1)
            {
                SelectedFloor = FloorCount - 1;
                ScrollTop = 0;
            }

            if (ScrollTop < 0 || SelectedFloor < 0)
            {
                ScrollTop = 0;
                SelectedFloor = 0;
            }

            if (Math.Abs(ScrollTop - OldTop) > VisibleRows - 1)
            {
                ListY = ListTop - RowHeight * ScrollTop;
                ScrollBarY = ScrollBarTop + ScrollBarTravel * ScrollTop / FloorCount;
            }

            if (OldFloor != SelectedFloor || OldTop != ScrollTop)
            {
                Sounds.Play(DungeonSoundNumbers.MenuCursor);
            }

            if ((DownBits & PadConfirm) != 0)
            {
                State = MenuStates.FloorFadeOut;
                Counter = 0;
                Sounds.Play(DungeonSoundNumbers.MenuConfirm);
            }
            else if ((DownBits & PadCancel) != 0)
            {
                Sounds.Play(DungeonSoundNumbers.MenuRefuse);
                State = MenuStates.DungeonSelect;
            }
        }

        public void Draw(CustomSpriteBatch g)
        {
            if (State == MenuStates.Closed)
            {
                return;
            }

            int Alpha = BrightSkyInterface.FullIntensity;
            if (State == MenuStates.DungeonFadeIn || State == MenuStates.FloorFadeIn)
            {
                Alpha = Math.Min(BrightSkyInterface.FullIntensity, Counter * FadeInStep);
            }

            DrawBack(g, Alpha);
            if (State == MenuStates.Continue)
            {
                return;
            }

            if (State == MenuStates.DungeonFadeIn || State == MenuStates.DungeonSelect || State == MenuStates.DungeonFadeOut)
            {
                DrawDungeonList(g, Alpha);
                DrawMessage(g, DungeonMessage, Alpha);
            }
            else
            {
                DrawBoard(g, BoardX, BoardY, Alpha);
                if (State == MenuStates.FloorSelect)
                {
                    DrawCursor(g, Alpha);
                }

                DrawMessage(g, FloorMessage, Alpha);
            }

            int Cover = 0;
            if (State == MenuStates.DungeonFadeIn || State == MenuStates.FloorFadeIn)
            {
                Cover = BrightSkyInterface.FullIntensity - Counter * FadeInStep;
            }
            else if (State == MenuStates.DungeonFadeOut || State == MenuStates.FloorFadeOut)
            {
                Cover = Counter * FadeOutStep;
            }

            Cover = Math.Max(0, Math.Min(BrightSkyInterface.FullIntensity, Cover));
            if (Cover > 0)
            {
                Interface.FillBox(g, 0, 0, BrightSkyInterface.ScreenWidth, BrightSkyInterface.ScreenHeight, BrightSkyInterface.GetColor(0, 0, 0, Cover));
            }
        }

        /// <summary>
        /// DrawDunEnterBack: the dungeon's background at full strength over the whole screen, then a near black box of 4/128 of the alpha.
        /// </summary>
        private void DrawBack(CustomSpriteBatch g, int Alpha)
        {
            Interface.FillBox(g, 0, 0, BrightSkyInterface.ScreenWidth, BrightSkyInterface.ScreenHeight, Color.Black);
            Texture2D FrameSheet = ArrayFrameSheet[Math.Max(SelectedDungeon, 0)];
            if (FrameSheet != null)
            {
                Interface.DrawStretchedSprite(g, FrameSheet, new Rectangle(0, 0, BrightSkyInterface.ScreenWidth, BrightSkyInterface.ScreenHeight), 0, 0, FrameSheet.Width,
                    FrameSheet.Height, Color.White);
            }

            Interface.FillBox(g, 0, 0, BrightSkyInterface.ScreenWidth, BrightSkyInterface.ScreenHeight, BrightSkyInterface.GetPlainColor(10, 10, 10, (Alpha * 4) >> 7));
        }

        /// <summary>
        /// Bright Sky's dungeon list: each dungeon's name plate of the board's sheet, the hand left of the highlighted one.
        /// </summary>
        private void DrawDungeonList(CustomSpriteBatch g, int Alpha)
        {
            if (BoardSheet == null)
            {
                return;
            }

            Color PlateColor = BrightSkyInterface.GetAlpha(Alpha);
            for (int D = 0; D < GetShownDungeonCount(); ++D)
            {
                Point Plate = GetPlateSource(ListDungeon[D].Number);
                Interface.DrawSprite(g, BoardSheet, DungeonListX, DungeonListY + D * DungeonRowHeight, Plate.X, Plate.Y, PlateWidth, PlateHeight, PlateColor);
            }

            if (HasContinue && ContinueSheet != null)
            {
                int ContinueY = GetRowY(ContinueRow);
                Interface.DrawStretchedSprite(g, ContinueSheet, new Rectangle(ContinueCardX, ContinueY, 0x3A, 0x27), 0x110, 0xD8, 0x3A, 0x28, PlateColor);
                Interface.DrawStretchedSprite(g, ContinueSheet, new Rectangle(ContinueTitleX, ContinueY + 5, 0x4A, 0x1E), 0x110, 0x100, 0x4A, 0x1E, PlateColor);
            }

            if (HasNewGame)
            {
                int TitleX = DungeonListX + (PlateWidth - Interface.Font.MeasureWidth(NewGameTitle, NewGameStyle)) / 2;
                Interface.DrawText(g, NewGameTitle, TitleX, GetRowY(NewGameRow) + NewGameTitleY, NewGameStyle, Alpha);
            }

            if (State == MenuStates.DungeonSelect)
            {
                int HandY = GetRowY(SelectedDungeon) + DungeonHandOffsetY;
                DrawHand(g, DungeonListX - DungeonHandOffsetX, HandY, Alpha);
            }
        }

        /// <summary>
        /// DunEnterBoardWaku's name plate: three plates a column, the Demon Shaft's drawn as the Gallery of Time's.
        /// </summary>
        public static Point GetPlateSource(int DungeonNumber)
        {
            int Icon = Math.Min(DungeonNumber, 5);
            return new Point((Icon / 3) << 8, (Icon % 3) * PlateHeight + 0x100);
        }

        /// <summary>
        /// The frame around the selected floor (its corners eased in by 0.2 a frame over 30) and the swaying hand with its black shadow.
        /// </summary>
        private void DrawCursor(CustomSpriteBatch g, int Alpha)
        {
            int CursorY = (SelectedFloor - ScrollTop) * RowHeight + CursorTop;
            float Wave = CursorFrameWave * WaveTicks;
            int Left = (int)(CursorFrameLeft + Wave);
            int Top = (int)(CursorY + Wave);
            int Right = (int)(CursorFrameRight - Wave);
            int Bottom = (int)(CursorY + CursorFrameHeight - Wave);
            Color CornerColor = BrightSkyInterface.GetAlpha(Alpha);
            Interface.DrawSprite(g, BoardSheet, Left, Top, 0x40, 0x60, 0x10, 0x10, CornerColor);
            Interface.DrawSprite(g, BoardSheet, Right, Top, 0x50, 0x60, 0x10, 0x10, CornerColor);
            Interface.DrawSprite(g, BoardSheet, Left, Bottom, 0x40, 0x70, 0x10, 0x10, CornerColor);
            Interface.DrawSprite(g, BoardSheet, Right, Bottom, 0x50, 0x70, 0x10, 0x10, CornerColor);
            WaveTicks = (WaveTicks + 1) % CursorFrameWaveTicks;

            DrawHand(g, HandX, CursorY, Alpha);
        }

        /// <summary>
        /// DrawObjectVibe twice: black at (x + 3, y + 2) and white at (x, y), both swaying.
        /// </summary>
        private void DrawHand(CustomSpriteBatch g, int X, int Y, int Alpha)
        {
            int SwayX = (int)(VibeSwayX * Math.Cos(VibeRateX * VibeTicks));
            int SwayY = (int)(VibeSwayY * Math.Sin(VibeRateY * VibeTicks));
            Interface.DrawSprite(g, BoardSheet, X + (HandShadowX - HandX) + SwayX, Y + HandShadowY + SwayY, 0x20, 0x60, 0x20, 0x20,
                BrightSkyInterface.GetColor(0, 0, 0, Alpha));
            Interface.DrawSprite(g, BoardSheet, X + SwayX, Y + SwayY, 0x20, 0x60, 0x20, 0x20, BrightSkyInterface.GetAlpha(Alpha));
        }

        /// <summary>
        /// CommonMenuMes2 in its stay frame: the message centred on 0x148 at 0x158, in the middle of 2 rows.
        /// </summary>
        private void DrawMessage(CustomSpriteBatch g, string Text, int Alpha)
        {
            GaijiTextStyle Style = GaijiFont.EntranceStyle;
            int TextWidth = Interface.Font.MeasureWidth(Text, Style);
            int TextX = MessageCenterX - Style.CharWidth / 2 - TextWidth / 2;
            Interface.DrawWindow(g, TextX - MessageFrameX, MessageY - MessageFrameY, TextWidth + MessageFrameX * 2, Style.CharHeight + MessageFrameY * 2,
                Alpha * MessageWindowAlpha / BrightSkyInterface.FullIntensity);
            Interface.DrawText(g, Text, TextX, MessageY, Style, Alpha);
        }

        /// <summary>
        /// DunEnterBoard: the list eases a quarter of the way to its place each frame and snaps within 2; the dim row backgrounds (80/128),
        /// with a rule above the first floor when the list is at its top, are clipped to the board; then the floors' names, the boss's chamber
        /// or the Atla marks, the counts and the frame.
        /// </summary>
        private void DrawBoard(CustomSpriteBatch g, int X, int Y, int Alpha)
        {
            if (BoardSheet == null || FloorNameSheet == null)
            {
                return;
            }

            DungeonFloorSetup Setup = ListDungeon[SelectedDungeon];
            int DungeonNumber = Setup.Number;
            int MaximumFloor = GetMaximumFloor(Setup);
            int Top = Y + ListClipTop;
            int Bottom = Y + ListClipBottom;
            int Target = Y + 0x1C - ScrollTop * RowHeight;
            int Step = (int)(Target - ListY);
            ListY += Step >> 2;
            if (Math.Abs(Step) < 2)
            {
                ListY = Target;
            }

            int Dim = (Alpha * 80) >> 7;
            Color DimColor = BrightSkyInterface.GetAlpha(Dim);
            Color FullColor = BrightSkyInterface.GetAlpha(Alpha);
            int RuleX = X + 0x20;
            if (ScrollTop == 0)
            {
                Interface.DrawStretchedSprite(g, BoardSheet, new Rectangle(RuleX - 10, 0x73, 10, 3), 0x20, 0x20, 0x28, 7, DimColor);
                for (int S = 0; S < 11; ++S)
                {
                    Interface.DrawStretchedSprite(g, BoardSheet, new Rectangle(RuleX, 0x73, 0x28, 3), 0x20, 0x20, 0x28, 7, DimColor);
                    RuleX += 0x28;
                }

                Interface.DrawStretchedSprite(g, BoardSheet, new Rectangle(RuleX, 0x73, 10, 3), 0x20, 0x20, 0x28, 7, DimColor);
            }

            int ColumnX = X + 0x20;
            int RowY = (int)ListY;
            for (int I = 0; I < 100; ++I)
            {
                if (RowY >= Bottom)
                {
                    break;
                }

                if (RowY + 0x28 <= Top)
                {
                    RowY += 0x28;
                    continue;
                }

                int Position = RowY;
                int Source = 0x20;
                int Length = 0x28;
                Clip(ref Position, ref Source, ref Length, Top, Bottom);
                int Lane = ColumnX;
                Interface.DrawSprite(g, BoardSheet, Lane - 10, Position, 0x20, Source, 10, Length, DimColor);
                for (int S = 0; S < 12; ++S)
                {
                    Interface.DrawSprite(g, BoardSheet, Lane, Position, 0x20, Source, 0x28, Length, DimColor);
                    Lane += 0x28;
                }

                Interface.DrawSprite(g, BoardSheet, Lane, Position, 0x20, Source, 10, Length, DimColor);
                if (FloorCount - 1 < I)
                {
                    RowY += 0x28;
                    continue;
                }

                DrawFloorName(g, ColumnX, RowY + 4, Setup.GetShownFloorNumber(I + 1), Top, Bottom, DungeonNumber, Alpha);
                if (I == MaximumFloor - 1)
                {
                    Position = RowY + 6;
                    Length = 0x18;
                    Source = DungeonNumber * 24 + 0x20;
                    Clip(ref Position, ref Source, ref Length, Top, Bottom);
                    if (Position < Bottom)
                    {
                        Interface.DrawSprite(g, BoardSheet, ColumnX + 0x82, Position, 0xFC, Source, 0xDC, Length, FullColor);
                    }
                }
                else if (DungeonNumber < 6)
                {
                    int MarkX = ColumnX + 0x72;
                    Position = RowY;
                    Length = 0x20;
                    Source = 0x20;
                    Clip(ref Position, ref Source, ref Length, Top - 10, Bottom);
                    if (Position < Bottom)
                    {
                        for (int M = 0; M < ArrayMaximumAtla[I] - ArrayCollectedAtla[I]; ++M)
                        {
                            Interface.DrawSprite(g, BoardSheet, MarkX, Position, 0x48, Source, 0x20, Length, FullColor);
                            MarkX += 0x1A;
                        }

                        for (int M = 0; M < ArrayCollectedAtla[I]; ++M)
                        {
                            Interface.DrawSprite(g, BoardSheet, MarkX, Position, 0x68, Source, 0x20, Length, FullColor);
                            MarkX += 0x1A;
                        }
                    }
                }

                RowY += 0x28;
            }

            RowY = (int)ListY - 1;
            for (int F = 0; F < MaximumFloor - 1; ++F)
            {
                if (FloorCount - 1 < F)
                {
                    continue;
                }

                if (RowY < Bottom)
                {
                    DrawCountBoard(g, F, X + 0x16E, RowY, Top, Bottom, FullColor);
                }

                RowY += 0x28;
            }

            DrawBoardFrame(g, X, Y, DungeonNumber, FullColor);
        }

        /// <summary>
        /// DrawDunEnterFloorName: the dungeon's word for a floor (kaisou, a row of 32 a dungeon) and the floor's number ending name_width to its
        /// right, 6 further left below floor 10 (the Gallery of Time and the Demon Shaft shift by their own rules); the Gallery of Time's floors
        /// show their years (BtGetFloorLevel).
        /// </summary>
        private void DrawFloorName(CustomSpriteBatch g, int X, int Y, int Floor, int Top, int Bottom, int DungeonNumber, int Alpha)
        {
            if (Y >= Bottom)
            {
                return;
            }

            int Height = 0x1C;
            int U = 0;
            int Source = DungeonNumber * 32;
            if (DungeonNumber >= 6)
            {
                U = 0x80;
                Source = (DungeonNumber - 6) * 32;
            }

            int Position = Y;
            Clip(ref Position, ref Source, ref Height, Top, Bottom);
            Color NameColor = BrightSkyInterface.GetAlpha(Alpha);
            if (Position + Height >= Top)
            {
                Interface.DrawSprite(g, FloorNameSheet, X, Position, U, Source, 0x70, Height, NameColor);
            }

            int Offset = 0;
            if (Floor < 10)
            {
                Offset = -6;
            }

            if (DungeonNumber == 5 || DungeonNumber == 6)
            {
                if (Floor < 10)
                {
                    Offset = -12;
                }
                else if (Floor < 100)
                {
                    Offset = -6;
                }
                else
                {
                    Offset = 0;
                    if (DungeonNumber == 6)
                    {
                        Offset += 4;
                    }
                }
            }

            int NameWidth = ArrayNameWidth[Math.Min(DungeonNumber, ArrayNameWidth.Length - 1)];
            if (Y + Height >= Top)
            {
                DrawClippedNumber(g, FloorNameSheet, Floor, X + NameWidth + Offset, Y, 0, 0xC0, 0x10, 0x1C, Top, Bottom, NameColor);
            }
        }

        /// <summary>
        /// DrawMenuNumber with a clip: the digits right to left, ending at RightX, each one texel shorter than its cell.
        /// </summary>
        private void DrawClippedNumber(CustomSpriteBatch g, Texture2D Sheet, int Number, int RightX, int Y, int U, int V, int Width, int Height, int Top, int Bottom,
            Color DigitColor)
        {
            int DigitCount = GetDigitCount(Number);
            int X = RightX;
            for (int D = 0; D < DigitCount; ++D)
            {
                int Digit = Number % 10;
                X -= Width;
                int Position = Y;
                int Source = V;
                int Length = Height;
                Clip(ref Position, ref Source, ref Length, Top, Bottom);
                if (Length > 1)
                {
                    Interface.DrawStretchedSprite(g, Sheet, new Rectangle(X, Position, Width, Length - 1), U + Width * Digit, Source, Width, Length, DigitColor);
                }

                Number /= 10;
            }
        }

        /// <summary>
        /// DrawGetAtoraNumBoard: the Atla plate with the found and total counts, then the kills plate with the floor's kills right-aligned.
        /// </summary>
        private void DrawCountBoard(CustomSpriteBatch g, int Floor, int X, int Y, int Top, int Bottom, Color BoardColor)
        {
            if (!(Top < Y + 0x24) || Bottom <= Y)
            {
                return;
            }

            int Position = Y;
            int Source = 0x20;
            int Length = 0x24;
            Clip(ref Position, ref Source, ref Length, Top, Bottom);
            Interface.DrawSprite(g, BoardSheet, X, Position, 0x88, Source, 0x2B, Length, BoardColor);

            Position = Y + 8;
            if (Top < Position)
            {
                DrawCountDigit(g, X + 5, Position, Top, Bottom, ArrayCollectedAtla[Floor], BoardColor);
            }

            DrawCountDigit(g, X + 0x1B, Y + 0x10, Top, Bottom, ArrayMaximumAtla[Floor], BoardColor);

            int KillX = X + 0x36;
            Position = Y + 1;
            Source = 0x20;
            Length = 0x23;
            Clip(ref Position, ref Source, ref Length, Top, Bottom);
            if (Position < Bottom)
            {
                Interface.DrawSprite(g, BoardSheet, KillX, Position, 0xB3, Source, 0x1E, Length, BoardColor);
            }

            Position = Y + 0x10;
            if (Position < Bottom - 4)
            {
                DrawKillCount(g, KillX + 0x44, Position, Top, Bottom - 6, ArrayKills[Floor], BoardColor);
            }
        }

        /// <summary>
        /// DrawDunNumberClip: one small digit of the board's sheet.
        /// </summary>
        private void DrawCountDigit(CustomSpriteBatch g, int X, int Y, int Top, int Bottom, int Digit, Color DigitColor)
        {
            int Position = Y;
            int Source = 0x48;
            int Length = 12;
            Clip(ref Position, ref Source, ref Length, Top, Bottom);
            if (Position < Bottom)
            {
                Interface.DrawSprite(g, BoardSheet, X, Position, Digit * 12 + 0x20, Source, 12, Length, DigitColor);
            }
        }

        /// <summary>
        /// DrawEnemyNum: the kills right to left, 11 apart, each a texel shorter than its cell.
        /// </summary>
        private void DrawKillCount(CustomSpriteBatch g, int X, int Y, int Top, int Bottom, int Number, Color DigitColor)
        {
            int DigitCount = GetDigitCount(Number);
            for (int D = 0; D < DigitCount; ++D)
            {
                int Digit = Number % 10;
                X -= 11;
                int Position = Y;
                int Source = 0x48;
                int Length = 12;
                Clip(ref Position, ref Source, ref Length, Top, Bottom);
                if (Length > 1)
                {
                    Interface.DrawStretchedSprite(g, BoardSheet, new Rectangle(X, Position, 12, Length - 1), Digit * 12 + 0x20, Source, 12, Length, DigitColor);
                }

                Number /= 10;
            }
        }

        /// <summary>
        /// DunEnterBoardWaku: the board's four edges, the scroll bar easing a quarter of the way to its place each frame and shorter for a
        /// longer list, and the dungeon's name plate over the top edge.
        /// </summary>
        private void DrawBoardFrame(CustomSpriteBatch g, int X, int Y, int DungeonNumber, Color FrameColor)
        {
            Interface.DrawStretchedSprite(g, BoardSheet, new Rectangle(X, Y - 1, 0x20, 0xFA), 0, 0, 0x20, 0xF8, FrameColor);
            Interface.DrawStretchedSprite(g, BoardSheet, new Rectangle(X + 0x20, Y, 0x1CC, 0x20), 0x20, 0, 0x1B8, 0x20, FrameColor);
            Interface.DrawStretchedSprite(g, BoardSheet, new Rectangle(X + 0x1EC, Y - 1, 0x28, 0xFA), 0x1D8, 0, 0x28, 0xF8, FrameColor);
            Interface.DrawStretchedSprite(g, BoardSheet, new Rectangle(X + 0x20, Y + 0xD9, 0x1CC, 0x20), 0x20, 0xD8, 0x1B8, 0x20, FrameColor);

            int Count = Math.Max(VisibleRows, FloorCount);
            int BarX = X + 0x1FC;
            ScrollBarY += ((int)(32f + Y + ScrollBarTravel * ScrollTop / Count) - ScrollBarY) / 4f;
            int BarY = (int)ScrollBarY;
            int BarHeight = (int)(ScrollBarLength / Count);
            while (Y + 0x98 < BarY + BarHeight + 8)
            {
                --BarHeight;
            }

            Interface.DrawSprite(g, BoardSheet, BarX, BarY, 0x60, 0x60, 8, 4, FrameColor);
            Interface.DrawStretchedSprite(g, BoardSheet, new Rectangle(BarX, BarY + 4, 8, BarHeight), 0x60, 0x64, 8, 4, FrameColor);
            Interface.DrawSprite(g, BoardSheet, BarX, BarY + BarHeight + 4, 0x60, 0x68, 8, 4, FrameColor);

            int PlateX = X + 0x28;
            int PlateY = Y - 0x14;
            if (DungeonNumber == 6)
            {
                Interface.DrawStretchedSprite(g, BoardSheet, new Rectangle(PlateX, PlateY, 0x80, 0x23), 0x20, 0x80, 0x80, 0x24, FrameColor);
                Interface.DrawStretchedSprite(g, BoardSheet, new Rectangle(PlateX + 0x80, PlateY, 0x80, 0x23), 0x20, 0xA4, 0x80, 0x24, FrameColor);
            }
            else
            {
                Point Plate = GetPlateSource(DungeonNumber);
                Interface.DrawSprite(g, BoardSheet, PlateX, PlateY, Plate.X, Plate.Y, PlateWidth, PlateHeight, FrameColor);
            }
        }

        /// <summary>
        /// MenuTextureClip: a strip from Position, Length long, cut to the lines from Minimum to Maximum, its texels moving with its top.
        /// </summary>
        public static void Clip(ref int Position, ref int Source, ref int Length, int Minimum, int Maximum)
        {
            if (Position < Minimum && Position + Length > Minimum)
            {
                Length = Position + Length - Minimum;
                Source += Minimum - Position;
                Position = Minimum;
            }

            if (Position < Maximum && Position + Length > Maximum)
            {
                Length = Maximum - Position;
            }
        }

        private static int GetDigitCount(int Value)
        {
            int Digits = 1;
            while (Value >= 10)
            {
                Value /= 10;
                ++Digits;
            }

            return Digits;
        }
    }
}
