using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The georama edit menu (EditMenuInit, EditMenuLoop, EditMenuDraw), opened from the placement editor with Triangle or Circle: its icons
    /// slide in over the darkened town, and Cross on one opens the Atla board (whose plates hand a part to the placement editor), goes to
    /// Move/Remove (the editor picks up and removes parts), or shows the Diorama Analysis (three bars: Atlas gathered, parts made whole,
    /// wishes met), opens the save board (Save), the Options screen or, once Toan has the Manual, its pages. Circle slides the icons away and
    /// gives the editor back. Reopened while a part from the board is held, the menu opens straight on the board.
    /// </summary>
    public class GeoramaEditMenu
    {
        public enum MenuResults { None, Closed, Place, Move }

        private enum MenuStates { Closed, Start, Select, AtlaIn, Atla, AtlaOut, AnalyzeIn, Analyze, AnalyzeOut, Save, Option, Manual, Exit }

        /// <summary>
        /// The icons with the Manuals; one less without the Manual (GetEditMenuMax).
        /// </summary>
        public const int MaximumIconCount = 6;

        private const int AtlaIcon = 0;
        private const int MoveIcon = 1;
        private const int AnalyzeIcon = 2;
        private const int SaveIcon = 3;
        private const int OptionIcon = 4;
        private const int ManualIcon = 5;
        private const int StartTicks = 17;
        private const int ExitTicks = 21;
        private const int AnalyzeOutTicks = 16;
        private const int DimBrightness = 0x40;
        private const int FullBrightness = 0x80;
        private const int StartDim = 4;
        private const int ExitBright = 3;
        private const int HelpFade = 8;
        private const int FirstHelpMessage = 21;
        private const int AnalysisFloorY = 284;
        private const int OffScreenX = -250;
        private const int ExitX = -220;
        private const int IconY = 74;
        private const int IconStep = 40;
        private const int CursorX = 48;
        private const int CursorOffsetX = 32;
        private const int CursorY = 76;
        private const int BarCount = 3;
        private const int BarMaximum = 144;
        private const float BarFollow = 0.4f;
        private const int BackdropCycle = 270;

        /// <summary>
        /// MenuIcon's rows for the edit menu's icons (EditMenuIconID 13, 10, 11, 5, 4, 6), all in the stay frame sheet: the selected icon's
        /// texel corner, the plain one's, the label's corner and width, and the allmenu.mes help.
        /// </summary>
        private static readonly int[] ArraySelectedU = { 0x198, 0xEA, 0xB0, 0x15E, 0x124, 0xA0 };
        private static readonly int[] ArraySelectedV = { 0, 0, 0, 0, 0, 0x84 };
        private static readonly int[] ArrayIconU = { 0x1C0, 0x130, 0x100, 0x190, 0x160, 0x1A };
        private static readonly int[] ArrayIconV = { 0x28, 0x28, 0x28, 0x28, 0x28, 0x48 };
        private static readonly int[] ArrayLabelU = { 0xA0, 0x140, 0xA0, 0x170, 0x170, 0x1F1 };
        private static readonly int[] ArrayLabelV = { 0x48, 0xC0, 0x66, 0x48, 0x66, 0x84 };
        private static readonly int[] ArrayLabelWidth = { 0xAD, 0x89, 0xB4, 0x35, 0x4B, 0x5C };
        private static readonly int[] ArrayHelpMessage = { 21, 22, 23, 24, 16, 26 };
        private static readonly int[] ArrayStartX = { -192, -176, -160, -144, -128, -112 };

        /// <summary>
        /// GetEditMenuIconPos: where the icons rest, five of them or six; the hand stands CursorOffsetX before them.
        /// </summary>
        private static readonly int[] ArrayRestX = { 80, 96, 112, 128, 112 };
        private static readonly int[] ArrayManualRestX = { 80, 96, 112, 128, 128, 112 };
        private static readonly Vector2[] ArrayPageIconTarget = { new Vector2(80, 52), new Vector2(80, 52), new Vector2(80, 32), new Vector2(94, 30),
            new Vector2(80, 52), new Vector2(80, 52) };

        public readonly AtlaBoard Board;

        /// <summary>
        /// The save board the Save icon opens (InitMenuSave(SAVE_MENU_MODE_SAVE)); the screen writes the file it asks for.
        /// </summary>
        public readonly SaveBoardMenu SaveBoard;
        private readonly OptionMenu OptionPage;

        /// <summary>
        /// The Manuals page, whose messages the screen gives.
        /// </summary>
        public readonly ManualPage Manual;

        /// <summary>
        /// Whether Toan has the Manual, given by the screen before the menu opens.
        /// </summary>
        public bool IsManualOwned;
        public MenuResults Result;
        public int ResultPlot;
        public int SoundToPlay;

        private readonly BrightSkyInterface Interface;
        private readonly Vector2[] ArrayIconPosition;
        private readonly int[] ArrayFill;
        private readonly int[] ArrayFillTarget;
        private readonly int[] ArrayPercent;
        private GeoramaGround Ground;
        private MenuStates State;
        private int Selection;
        private int EffectTicks;
        private int Brightness;
        private int HelpAlpha;
        private bool IsHelpShown;
        private Vector2 Cursor;
        private int VibeTicks;
        private int BracketPhase;
        private int ButtonAdd;
        private int BackdropTicks;
        private byte[] ArrayMenuMessage;
        private byte[] ArrayBoardMessage;
        private byte[] ArraySystemMessage;
        private Texture2D AnalyzeSheet;
        private Texture2D AnalyzeBarSheet;
        private GraphicsDevice Device;

        public GeoramaEditMenu(BrightSkyInterface Interface, OptionMenu OptionPage)
        {
            this.Interface = Interface;
            this.OptionPage = OptionPage;
            Board = new AtlaBoard(Interface);
            SaveBoard = new SaveBoardMenu(Interface);
            Manual = new ManualPage(Interface);
            IsManualOwned = false;
            ArrayIconPosition = new Vector2[MaximumIconCount];
            ArrayFill = new int[BarCount];
            ArrayFillTarget = new int[BarCount];
            ArrayPercent = new int[BarCount];
            Result = MenuResults.None;
            ResultPlot = GeoramaEditor.NoPlot;
            SoundToPlay = -1;
            Ground = null;
            State = MenuStates.Closed;
            Selection = 0;
            EffectTicks = 0;
            Brightness = FullBrightness;
            HelpAlpha = 0;
            IsHelpShown = true;
            Cursor = new Vector2(CursorX, CursorY);
            VibeTicks = 0;
            BracketPhase = 0;
            ButtonAdd = 0;
            BackdropTicks = 0;
            ArrayMenuMessage = null;
            ArrayBoardMessage = null;
            ArraySystemMessage = null;
            AnalyzeSheet = null;
            AnalyzeBarSheet = null;
            Device = null;
        }

        public bool IsOpen
        {
            get
            {
                return State != MenuStates.Closed;
            }
        }

        public int IconCount
        {
            get
            {
                if (IsManualOwned)
                {
                    return MaximumIconCount;
                }

                return MaximumIconCount - 1;
            }
        }

        private int GetRestX(int Icon)
        {
            if (IsManualOwned)
            {
                return ArrayManualRestX[Icon];
            }

            return ArrayRestX[Icon];
        }

        /// <summary>
        /// EditMenuInit: the icons slide in from the left, or (IsAtBoard, a part from the board still held) the board opens at once.
        /// </summary>
        public void Open(GraphicsDevice Device, GeoramaGround Ground, bool IsAtBoard, byte[] ArrayMenuMessage, byte[] ArrayBoardMessage,
            byte[] ArraySystemMessage, List<string> ListLoadError)
        {
            this.Device = Device;
            this.Ground = Ground;
            this.ArrayMenuMessage = ArrayMenuMessage;
            this.ArrayBoardMessage = ArrayBoardMessage;
            this.ArraySystemMessage = ArraySystemMessage;
            if (Device != null)
            {
                AnalyzeSheet = Interface.GetCharacterSheet(Device, GeoramaMenuFiles.MenuTexturePrefix + "analyzeB", ListLoadError);
                AnalyzeBarSheet = Interface.GetCharacterSheet(Device, GeoramaMenuFiles.MenuTexturePrefix + "anabar", ListLoadError);
            }

            SaveBoard.LoadSheets(Device, ListLoadError);
            SaveBoard.Close();
            Result = MenuResults.None;
            ResultPlot = GeoramaEditor.NoPlot;
            HelpAlpha = 0;
            IsHelpShown = true;
            EffectTicks = 0;
            if (IsAtBoard)
            {
                Brightness = DimBrightness;
                Selection = AtlaIcon;
                for (int I = 0; I < IconCount; ++I)
                {
                    ArrayIconPosition[I] = new Vector2(OffScreenX, IconY + IconStep * I);
                }

                ArrayIconPosition[AtlaIcon] = ArrayPageIconTarget[AtlaIcon];
                Board.Open(Device, Ground, AtlaBoard.OpenModes.Place, ArrayBoardMessage, ArrayMenuMessage, ArraySystemMessage, ListLoadError);
                State = MenuStates.Atla;
                return;
            }

            Brightness = FullBrightness;
            Selection = 0;
            Cursor = new Vector2(CursorX, CursorY);
            for (int I = 0; I < IconCount; ++I)
            {
                ArrayIconPosition[I] = new Vector2(ArrayStartX[I], IconY + IconStep * I);
            }

            State = MenuStates.Start;
        }

        public void Close()
        {
            State = MenuStates.Closed;
        }

        /// <summary>
        /// Whether the Atla board is the open page, whose memories change the music while the town stands still.
        /// </summary>
        public bool IsBoardShown
        {
            get
            {
                return State == MenuStates.Atla;
            }
        }

        #region Ticks

        /// <summary>
        /// A menu tick with the pressed (IsAnyHeld: any button held) keys as ShopBoardMenu pad bits. True once the menu gives the editor back.
        /// </summary>
        public bool Update(int PadBits, bool IsAnyHeld)
        {
            ++VibeTicks;
            BracketPhase = (BracketPhase + 1) % 30;
            BackdropTicks = (BackdropTicks + 1) % BackdropCycle;
            if (IsHelpShown && State != MenuStates.Exit && State != MenuStates.Start)
            {
                HelpAlpha = Math.Min(HelpAlpha + HelpFade, FullBrightness);
            }

            switch (State)
            {
                case MenuStates.Start:
                    UpdateStart();
                    break;

                case MenuStates.Select:
                    UpdateSelect(PadBits);
                    break;

                case MenuStates.AtlaIn:
                    ++EffectTicks;
                    if (MoveIconsFrom(AtlaIcon))
                    {
                        State = MenuStates.Atla;
                        EffectTicks = 0;
                    }
                    break;

                case MenuStates.Atla:
                    UpdateBoard(PadBits);
                    break;

                case MenuStates.AtlaOut:
                    ++EffectTicks;
                    Board.Update(0);
                    if (MoveIconsTo())
                    {
                        State = MenuStates.Select;
                        Selection = AtlaIcon;
                        Cursor = new Vector2(CursorX, CursorY);
                        EffectTicks = 0;
                    }
                    break;

                case MenuStates.AnalyzeIn:
                    MoveIconsFrom(AnalyzeIcon);
                    if (IsAnyHeld)
                    {
                        ButtonAdd = 2;
                        EffectTicks += 4;
                    }

                    ++EffectTicks;
                    if (StepBars())
                    {
                        State = MenuStates.Analyze;
                        EffectTicks = 0;
                    }
                    break;

                case MenuStates.Analyze:
                    if ((PadBits & (ShopBoardMenu.PadCircle | ShopBoardMenu.PadCross)) != 0)
                    {
                        SoundToPlay = DungeonSoundNumbers.MenuRefuse;
                        State = MenuStates.AnalyzeOut;
                        EffectTicks = 0;
                    }
                    break;

                case MenuStates.AnalyzeOut:
                    MoveIconsTo();
                    ++EffectTicks;
                    if (EffectTicks >= AnalyzeOutTicks)
                    {
                        IsHelpShown = true;
                        Selection = AnalyzeIcon;
                        Cursor = new Vector2(GetRestX(AnalyzeIcon) - CursorOffsetX, CursorY + IconStep * AnalyzeIcon);
                        State = MenuStates.Select;
                        EffectTicks = 0;
                    }
                    break;

                case MenuStates.Save:
                    UpdateSave(PadBits);
                    break;

                case MenuStates.Option:
                    UpdateOption(PadBits);
                    break;

                case MenuStates.Manual:
                    UpdateManual(PadBits);
                    break;

                case MenuStates.Exit:
                    UpdateExit();
                    break;
            }

            return Result != MenuResults.None;
        }

        /// <summary>
        /// EditMenuStart: the icons ease to their places and the town darkens to half over 16 ticks; the icon list after 17.
        /// </summary>
        private void UpdateStart()
        {
            for (int I = 0; I < IconCount; ++I)
            {
                ArrayIconPosition[I].X += (GetRestX(I) - ArrayIconPosition[I].X) / 4f;
            }

            if (Brightness > DimBrightness)
            {
                Brightness -= StartDim;
            }

            ++EffectTicks;
            if (EffectTicks >= StartTicks)
            {
                State = MenuStates.Select;
                Selection = 0;
                EffectTicks = 0;
            }
        }

        /// <summary>
        /// EditMenuSelect: Up and Left go up the icons, Right and Down down, wrapping; Circle closes, Cross opens the icon's page.
        /// </summary>
        private void UpdateSelect(int PadBits)
        {
            int OldSelection = Selection;
            if ((PadBits & (ShopBoardMenu.PadUp | ShopBoardMenu.PadLeft)) != 0)
            {
                Selection = (Selection + IconCount - 1) % IconCount;
            }
            else if ((PadBits & (ShopBoardMenu.PadDown | ShopBoardMenu.PadRight)) != 0)
            {
                Selection = (Selection + 1) % IconCount;
            }

            if (Selection != OldSelection)
            {
                SoundToPlay = DungeonSoundNumbers.MenuCursor;
            }

            if ((PadBits & ShopBoardMenu.PadCircle) != 0)
            {
                SoundToPlay = DungeonSoundNumbers.MenuRefuse;
                State = MenuStates.Exit;
                EffectTicks = 0;
                return;
            }

            if ((PadBits & ShopBoardMenu.PadCross) == 0)
            {
                return;
            }

            EffectTicks = 0;
            if (Selection == AtlaIcon)
            {
                SoundToPlay = DungeonSoundNumbers.MenuConfirm;
                Board.Open(Device, Ground, AtlaBoard.OpenModes.Place, ArrayBoardMessage, ArrayMenuMessage, ArraySystemMessage, new List<string>());
                State = MenuStates.AtlaIn;
            }
            else if (Selection == MoveIcon)
            {
                SoundToPlay = DungeonSoundNumbers.MenuConfirm;
                Result = MenuResults.Move;
                Close();
            }
            else if (Selection == AnalyzeIcon)
            {
                SoundToPlay = DungeonSoundNumbers.MenuConfirm;
                StartAnalysis();
                State = MenuStates.AnalyzeIn;
            }
            else if (Selection == SaveIcon)
            {
                SoundToPlay = DungeonSoundNumbers.MenuConfirm;
                SaveBoard.Open(SaveBoardMenu.MenuModes.Save, BrightSkySaveFile.ReadAll(), BrightSkySaveFile.ReadLastSlot(), ArrayMenuMessage);
                IsHelpShown = false;
                HelpAlpha = 0;
                State = MenuStates.Save;
            }
            else if (Selection == OptionIcon && OptionPage != null)
            {
                SoundToPlay = DungeonSoundNumbers.MenuConfirm;
                OptionPage.Open();
                State = MenuStates.Option;
            }
            else if (Selection == ManualIcon)
            {
                SoundToPlay = DungeonSoundNumbers.MenuConfirm;
                Manual.Open(Device, new List<string>());
                IsHelpShown = false;
                HelpAlpha = 0;
                State = MenuStates.Manual;
            }
            else
            {
                SoundToPlay = DungeonSoundNumbers.MenuRefuse;
            }
        }

        /// <summary>
        /// EditSaveKey: the icons fly off (the Save icon to its corner) while the save board runs; once the board fades out they come back and
        /// the icon list returns as soon as they arrive, before the board's fade ends.
        /// </summary>
        private void UpdateSave(int PadBits)
        {
            SaveBoard.Update(PadBits);
            if (SaveBoard.SoundToPlay != SaveBoardMenu.NoSound)
            {
                SoundToPlay = SaveBoard.SoundToPlay;
                SaveBoard.SoundToPlay = SaveBoardMenu.NoSound;
            }

            if (SaveBoard.IsFadingOut || !SaveBoard.IsOpen)
            {
                if (MoveIconsTo())
                {
                    SaveBoard.Close();
                    IsHelpShown = true;
                    Selection = SaveIcon;
                    State = MenuStates.Select;
                    EffectTicks = 0;
                }

                return;
            }

            MoveIconsFrom(SaveIcon);
        }

        /// <summary>
        /// EdOptionSelect: the icons fly off (Options to its corner) while the Options screen runs; once it fades out they come back, and the
        /// icon list returns when they have arrived and the screen has closed.
        /// </summary>
        private void UpdateOption(int PadBits)
        {
            OptionPage.Update(PadBits);
            if (OptionPage.SoundToPlay != SaveBoardMenu.NoSound)
            {
                SoundToPlay = OptionPage.SoundToPlay;
                OptionPage.SoundToPlay = SaveBoardMenu.NoSound;
            }

            if (OptionPage.IsFadingOut || !OptionPage.IsOpen)
            {
                if (MoveIconsTo() && !OptionPage.IsOpen)
                {
                    Selection = OptionIcon;
                    State = MenuStates.Select;
                    EffectTicks = 0;
                }

                return;
            }

            MoveIconsFrom(OptionIcon);
        }

        /// <summary>
        /// EdMenuManualKey: the icons fly off (the Manuals to its corner) while its page runs; once it closes they come back, and the icon list
        /// returns when they have arrived and the page has closed.
        /// </summary>
        private void UpdateManual(int PadBits)
        {
            Manual.Update(PadBits);
            if (Manual.SoundToPlay != SaveBoardMenu.NoSound)
            {
                SoundToPlay = Manual.SoundToPlay;
                Manual.SoundToPlay = SaveBoardMenu.NoSound;
            }

            if (Manual.IsClosing)
            {
                if (MoveIconsTo() && !Manual.IsOpen)
                {
                    IsHelpShown = true;
                    Selection = ManualIcon;
                    State = MenuStates.Select;
                    EffectTicks = 0;
                }

                return;
            }

            MoveIconsFrom(ManualIcon);
        }

        /// <summary>
        /// The board's tick: a plate's part goes to the placement editor, closing the menu at once; closing the board brings the icons back.
        /// </summary>
        private void UpdateBoard(int PadBits)
        {
            Board.Update(PadBits);
            if (Board.SoundToPlay >= 0)
            {
                SoundToPlay = Board.SoundToPlay;
                Board.SoundToPlay = -1;
            }

            if (Board.Result == AtlaBoard.BoardResults.Place)
            {
                Result = MenuResults.Place;
                ResultPlot = Board.ResultPlot;
                Close();
            }
            else if (Board.Result == AtlaBoard.BoardResults.Close)
            {
                State = MenuStates.AtlaOut;
                EffectTicks = 0;
            }
        }

        /// <summary>
        /// EditMenuToExit: the icons slide off, the town brightens and the help fades; the editor is back on the 22nd tick.
        /// </summary>
        private void UpdateExit()
        {
            Brightness = Math.Min(Brightness + ExitBright, FullBrightness);
            HelpAlpha = Math.Max(HelpAlpha - HelpFade, 0);
            for (int I = 0; I < IconCount; ++I)
            {
                ArrayIconPosition[I].X += (ExitX - ArrayIconPosition[I].X) / 4f;
            }

            ++EffectTicks;
            if (EffectTicks > ExitTicks)
            {
                Result = MenuResults.Closed;
                Close();
            }
        }

        /// <summary>
        /// CalMoveFromMenuIcon: the page's icon eases to its corner, the others off the left edge; true once all have arrived (each axis
        /// snapping within 4).
        /// </summary>
        private bool MoveIconsFrom(int PageIcon)
        {
            bool IsArrived = true;
            for (int I = 0; I < IconCount; ++I)
            {
                Vector2 Target = new Vector2(OffScreenX, ArrayIconPosition[I].Y);
                if (I == PageIcon)
                {
                    Target = ArrayPageIconTarget[I];
                }

                IsArrived &= EaseIcon(I, Target, 4f);
            }

            return IsArrived;
        }

        /// <summary>
        /// CalMoveToMenuIcon: every icon eases back to its place, snapping within 2.
        /// </summary>
        private bool MoveIconsTo()
        {
            bool IsArrived = true;
            for (int I = 0; I < IconCount; ++I)
            {
                IsArrived &= EaseIcon(I, new Vector2(GetRestX(I), IconY + IconStep * I), 2f);
            }

            return IsArrived;
        }

        private bool EaseIcon(int Icon, Vector2 Target, float Snap)
        {
            Vector2 Delta = Target - ArrayIconPosition[Icon];
            bool IsArrived = true;
            if (Math.Abs((int)Delta.X) < Snap)
            {
                ArrayIconPosition[Icon].X = Target.X;
            }
            else
            {
                ArrayIconPosition[Icon].X += Delta.X / 4f;
                IsArrived = false;
            }

            if (Math.Abs((int)Delta.Y) < Snap)
            {
                ArrayIconPosition[Icon].Y = Target.Y;
            }
            else
            {
                ArrayIconPosition[Icon].Y += Delta.Y / 4f;
                IsArrived = false;
            }

            return IsArrived;
        }

        /// <summary>
        /// AnalyzeBarDraw's numbers: over the parts with copies, Atlas gathered (parts found, elements set and loose chips over parts and
        /// element slots), parts made whole over parts, and wishes met over the town's wishes; each bar 144 high at 100%.
        /// </summary>
        /// <summary>
        /// An analysis bar's percentage: 0 Atlas gathered, 1 parts made whole, 2 wishes met.
        /// </summary>
        public int GetPercent(int Bar)
        {
            return ArrayPercent[Bar];
        }

        private void StartAnalysis()
        {
            IsHelpShown = false;
            HelpAlpha = 0;
            ButtonAdd = 0;
            int PartCount = 0;
            int Gathered = 0;
            int Slots = 0;
            int Whole = 0;
            for (int P = 0; P < GeoramaMapInfo.PlotCount; ++P)
            {
                GeoramaPartState PartState = Ground.ArrayPartState[P];
                if (PartState.Stock <= 0)
                {
                    continue;
                }

                ++PartCount;
                if (PartState.IsObtained)
                {
                    ++Gathered;
                    if (Ground.CheckComplete(P))
                    {
                        ++Whole;
                    }
                }

                GeoramaElement[] ArrayElement = Ground.Town.ArrayPartData[P].ArrayElement;
                for (int E = 0; E < ArrayElement.Length && ArrayElement[E].IsUsed; ++E)
                {
                    ++Slots;
                    if (PartState.ArrayElementEnabled[E])
                    {
                        ++Gathered;
                    }
                }
            }

            foreach (int Chip in Ground.ArrayChip)
            {
                if (Chip != GeoramaGround.NoChip)
                {
                    ++Gathered;
                }
            }

            ArrayPercent[0] = 0;
            if (PartCount + Slots > 0)
            {
                ArrayPercent[0] = Math.Min(100, 100 * Gathered / (PartCount + Slots));
            }

            ArrayPercent[1] = 0;
            if (PartCount > 0)
            {
                ArrayPercent[1] = 100 * Whole / PartCount;
            }

            ArrayPercent[2] = 100;
            if (Ground.Town.RequestCount > 0)
            {
                ArrayPercent[2] = Math.Min(100, 100 * Ground.GetRequestCount() / Ground.Town.RequestCount);
            }

            for (int B = 0; B < BarCount; ++B)
            {
                ArrayFill[B] = 0;
                ArrayFillTarget[B] = BarMaximum * ArrayPercent[B] / 100;
            }
        }

        /// <summary>
        /// The bars fill one after another, each once the one before has reached 40% of its own height, 2 a tick (6 with a button held);
        /// true once the last is full. They start once the floor strip has crossed most of the screen.
        /// </summary>
        private bool StepBars()
        {
            if (Math.Min(640, 20 * EffectTicks) <= 560)
            {
                return false;
            }

            for (int B = 0; B < BarCount; ++B)
            {
                if (B > 0 && ArrayFill[B - 1] < BarFollow * ArrayFillTarget[B - 1])
                {
                    break;
                }

                ArrayFill[B] = Math.Min(ArrayFill[B] + 2 + 2 * ButtonAdd, ArrayFillTarget[B]);
            }

            return ArrayFill[BarCount - 1] == ArrayFillTarget[BarCount - 1];
        }

        #endregion

        #region Drawing

        /// <summary>
        /// EditMenuDraw: the darkened town, the page, the help window and its text.
        /// </summary>
        public void Draw(CustomSpriteBatch g)
        {
            if (State == MenuStates.Closed)
            {
                return;
            }

            Interface.FillBox(g, 0, 0, BrightSkyInterface.ScreenWidth, BrightSkyInterface.ScreenHeight,
                BrightSkyInterface.GetColor(0, 0, 0, FullBrightness - Brightness));
            switch (State)
            {
                case MenuStates.Start:
                case MenuStates.Select:
                case MenuStates.Exit:
                    DrawIcons(g);
                    if (State == MenuStates.Select)
                    {
                        DrawSelection(g);
                    }
                    break;

                case MenuStates.AtlaIn:
                case MenuStates.AtlaOut:
                    if (State == MenuStates.AtlaOut)
                    {
                        Board.Draw(g);
                    }

                    DrawIcons(g);
                    break;

                case MenuStates.Atla:
                    Board.Draw(g);
                    if (!Board.IsMemoryRunning)
                    {
                        DrawIcon(g, AtlaIcon, true, FullBrightness);
                    }
                    break;

                case MenuStates.AnalyzeIn:
                case MenuStates.Analyze:
                case MenuStates.AnalyzeOut:
                    DrawAnalysis(g);
                    break;

                case MenuStates.Save:
                    SaveBoard.Draw(g);
                    DrawIcons(g);
                    break;

                case MenuStates.Option:
                    OptionPage.Draw(g);
                    DrawIcons(g);
                    break;

                case MenuStates.Manual:
                    Manual.Draw(g);
                    DrawIcons(g);
                    break;
            }

            if (State != MenuStates.Atla || !Board.IsMemoryRunning)
            {
                DrawHelp(g);
            }
        }

        private void DrawIcons(CustomSpriteBatch g)
        {
            for (int I = 0; I < IconCount; ++I)
            {
                int Bright = FullBrightness;
                if (State == MenuStates.Exit)
                {
                    Bright = Math.Max(FullBrightness - 8 * EffectTicks, 0);
                }

                DrawIcon(g, I, I == Selection, Bright);
            }
        }

        /// <summary>
        /// DrawMainMenuIcon: the icon and its label; the selected one larger, 6 left and 2 up (8 left on the way in, 4 up once it stands over a
        /// page other than the Atla's, DrawMenuIcon). The label stays with the icon over the pages.
        /// </summary>
        private void DrawIcon(CustomSpriteBatch g, int Icon, bool IsSelected, int Bright)
        {
            int X = (int)ArrayIconPosition[Icon].X;
            int Y = (int)ArrayIconPosition[Icon].Y;
            Color IconColor = BrightSkyInterface.GetColor(Bright, Bright, Bright, FullBrightness);
            if (IsSelected)
            {
                X -= 6;
                if (State == MenuStates.Start)
                {
                    X -= 2;
                }

                Y -= 2;
                if (State != MenuStates.Atla && ArrayIconPosition[Icon] == ArrayPageIconTarget[Icon])
                {
                    Y -= 2;
                }

                Interface.DrawStretchedSprite(g, Interface.StayFrameSheet, new Rectangle(X, Y, 56, 39), ArraySelectedU[Icon], ArraySelectedV[Icon], 56, 40,
                    BrightSkyInterface.GetColor(FullBrightness, FullBrightness, FullBrightness, FullBrightness));
                Interface.DrawStretchedSprite(g, Interface.StayFrameSheet, new Rectangle(X + 68, Y + 1, ArrayLabelWidth[Icon], 29), ArrayLabelU[Icon],
                    ArrayLabelV[Icon], ArrayLabelWidth[Icon], 30, BrightSkyInterface.GetColor(FullBrightness, FullBrightness, FullBrightness, FullBrightness));
                return;
            }

            Interface.DrawStretchedSprite(g, Interface.StayFrameSheet, new Rectangle(X, Y, 48, 31), ArrayIconU[Icon], ArrayIconV[Icon], 48, 32, IconColor);
            Interface.DrawStretchedSprite(g, Interface.StayFrameSheet, new Rectangle(X + 64, Y - 1, ArrayLabelWidth[Icon], 29), ArrayLabelU[Icon],
                ArrayLabelV[Icon], ArrayLabelWidth[Icon], 30, IconColor);
        }

        /// <summary>
        /// EditMenuSelectDraw: the brackets round the chosen icon's label and the hand easing toward it (a quarter across, a third down).
        /// </summary>
        private void DrawSelection(CustomSpriteBatch g)
        {
            int TargetX = GetRestX(Selection) - CursorOffsetX;
            int TargetY = CursorY + IconStep * Selection;
            Interface.DrawMenuBrackets(g, TargetX + 18, TargetY - 15, ArrayLabelWidth[Selection] + 74, 40, BracketPhase, BrightSkyInterface.FullIntensity);
            Cursor.X += (TargetX - Cursor.X) / 4f;
            Cursor.Y += (TargetY - Cursor.Y) / 3f;
            Interface.DrawHand(g, (int)Cursor.X, (int)Cursor.Y, VibeTicks, 0x40);
        }

        /// <summary>
        /// The help window (318, 320) with the icon's help (allmenu.mes) or the board's (atrames.bin), fading in 8 a tick.
        /// </summary>
        private void DrawHelp(CustomSpriteBatch g)
        {
            if (!IsHelpShown || HelpAlpha <= 0)
            {
                return;
            }

            Interface.DrawHelpWindow(g, 318, 320, 15.6f, 2.7f, HelpAlpha);
            if (State == MenuStates.Option)
            {
                List<string> ListAddedHelp = OptionPage.GetAddedHelp();
                if (ListAddedHelp.Count > 0)
                {
                    Interface.DrawHelpLines(g, ListAddedHelp, 338, 332, HelpAlpha);
                    return;
                }
            }

            byte[] ArrayMessage = ArrayMenuMessage;
            int Message = ArrayHelpMessage[Selection];
            if (State == MenuStates.Option && OptionPage.HelpMessage != OptionMenu.NoHelp)
            {
                Message = OptionPage.HelpMessage;
            }

            if (State == MenuStates.Atla || State == MenuStates.AtlaOut)
            {
                bool IsMenuMessage;
                Message = Board.GetHelpMessage(out IsMenuMessage);
                if (!IsMenuMessage)
                {
                    ArrayMessage = ArrayBoardMessage;
                }
            }

            if (Message <= 0 || ArrayMessage == null)
            {
                return;
            }

            short[] ArrayCode = MonsterScript.ReadMessageCodes(ArrayMessage, 0, Message);
            if (ArrayCode == null)
            {
                return;
            }

            DungeonEventMessage HelpMessage = new DungeonEventMessage(ArrayCode, string.Empty, CharacterNameTag.GetNames(Interface.ArrayMember));
            if (HelpMessage.ListPage.Count == 0)
            {
                return;
            }

            List<string> ListLine = new List<string>();
            foreach (DungeonEventLine ActiveLine in HelpMessage.ListPage[0])
            {
                ListLine.Add(ActiveLine.MarkedText);
            }

            Interface.DrawHelpLines(g, ListLine, 338, 332, HelpAlpha);
        }

        /// <summary>
        /// The analysis (ToAnalyzeEditDraw, AnalyzeEdit, FromAnalyzeEdit): the scrolling tile backdrop, the three headings swept in from the
        /// right, the floor strip and its ticks, and the bars with their percentages.
        /// </summary>
        private void DrawAnalysis(CustomSpriteBatch g)
        {
            if (AnalyzeSheet == null || AnalyzeBarSheet == null)
            {
                DrawIcons(g);
                return;
            }

            int Ticks = EffectTicks;
            int BackAlpha = FullBrightness;
            int BackBright = DimBrightness;
            if (State == MenuStates.AnalyzeIn)
            {
                BackAlpha = Math.Min(4 * Ticks, FullBrightness);
                BackBright = Math.Min(Ticks + 16, DimBrightness);
            }
            else if (State == MenuStates.AnalyzeOut)
            {
                BackAlpha = Math.Max(FullBrightness - 10 * Ticks, 0);
            }

            DrawBackdrop(g, BackAlpha, BackBright);
            if (State == MenuStates.AnalyzeOut)
            {
                DrawIcons(g);
                return;
            }

            int Strip = 640;
            int Sweep = 0;
            if (State == MenuStates.AnalyzeIn)
            {
                Strip = Math.Min(640, 20 * Ticks);
                Sweep = Math.Max(0, 640 - 16 * Ticks);
                DrawIcons(g);
            }
            else
            {
                DrawIcon(g, AnalyzeIcon, true, FullBrightness);
            }

            for (int K = 0; K < BarCount; ++K)
            {
                int HeadingX = 86 + 181 * K;
                int Visible = HeadingX + 126 - Sweep;
                if (Visible > 0)
                {
                    int Cut = Math.Max(0, Sweep - HeadingX);
                    g.Draw(AnalyzeSheet, new Rectangle(HeadingX + Cut, AnalysisFloorY + 26, 126 - Cut, 80), new Rectangle(128 + Cut, 80 * K, 126 - Cut, 80), Color.White);
                }
            }

            Interface.DrawStretchedSprite(g, AnalyzeBarSheet, new Rectangle(0, AnalysisFloorY, Strip, 24), 0, 54, 32, 24, Color.White);
            int[] ArrayTickX = { 117, 298, 479 };
            for (int K = 0; K < BarCount; ++K)
            {
                if (ArrayTickX[K] < Strip && (State == MenuStates.AnalyzeIn || ArrayFill[K] > 0))
                {
                    Interface.DrawStretchedSprite(g, AnalyzeBarSheet, new Rectangle(ArrayTickX[K], AnalysisFloorY, Math.Min(Strip - ArrayTickX[K], 60), 15), 32, 54, 54, 15,
                        Color.White);
                }
            }

            if (Strip <= 560)
            {
                return;
            }

            for (int K = 0; K < BarCount; ++K)
            {
                DrawBar(g, K);
            }
        }

        /// <summary>
        /// AnalyzeBackDraw: 13 by 5 tiles of 54 drifting right a texel every 5 ticks, between 80 and the floor strip.
        /// </summary>
        private void DrawBackdrop(CustomSpriteBatch g, int Alpha, int Bright)
        {
            Color TileColor = BrightSkyInterface.GetColor(Bright, Bright, Bright, Alpha);
            int StartX = BackdropTicks / 5 - 54;
            for (int R = 0; R < 5; ++R)
            {
                int Y = 60 + 54 * R;
                int Top = Math.Max(Y, 80);
                int Bottom = Math.Min(Y + 54, AnalysisFloorY);
                if (Bottom <= Top)
                {
                    continue;
                }

                for (int C = 0; C < 13; ++C)
                {
                    g.Draw(AnalyzeBarSheet, new Rectangle(StartX + 54 * C, Top, 54, Bottom - Top), new Rectangle(54, Top - Y, 54, Bottom - Top), TileColor);
                }
            }
        }

        /// <summary>
        /// One bar: its body and cap of its colour row, its side shadow, and its percentage over it in large digits.
        /// </summary>
        private void DrawBar(CustomSpriteBatch g, int Bar)
        {
            int X = 120 + 181 * Bar;
            int Fill = ArrayFill[Bar];
            int Top = AnalysisFloorY + 2 - Fill;
            if (Fill > 0)
            {
                Interface.DrawStretchedSprite(g, AnalyzeBarSheet, new Rectangle(X, Top, 54, Fill), 0, 16 * Bar + 8, 54, 7, Color.White);
                Interface.DrawStretchedSprite(g, AnalyzeBarSheet, new Rectangle(X, Top, 54, (int)Math.Min(8, 0.08f * Fill)), 0, 16 * Bar, 54, 8, Color.White);
                int ShadowTop = Top + (int)(0.1f * Fill);
                Interface.DrawStretchedSprite(g, AnalyzeBarSheet, new Rectangle(X + 54, ShadowTop, 10, AnalysisFloorY - ShadowTop), 86, 54, 10, 9, Color.White);
            }

            int Number = Math.Min(100 * Fill / BarMaximum, ArrayPercent[Bar]);
            Color DigitColor = BrightSkyInterface.GetColor(0x8C, 0x8C, 0x8C, FullBrightness);
            int DigitX = X + 27;
            do
            {
                int Digit = Number % 10;
                int U = 13 * Digit;
                int V = 111;
                if (Digit == 9)
                {
                    U = 0;
                    V = 94;
                }

                Interface.DrawStretchedSprite(g, AnalyzeBarSheet, new Rectangle(DigitX, Top - 30, 16, 24), U, V, 13, 17, DigitColor);
                DigitX -= 13;
                Number /= 10;
            }
            while (Number > 0);

            Interface.DrawStretchedSprite(g, AnalyzeBarSheet, new Rectangle(X + 40, Top - 30, 15, 19), 13, 94, 13, 17, DigitColor);
        }

        #endregion
    }
}
