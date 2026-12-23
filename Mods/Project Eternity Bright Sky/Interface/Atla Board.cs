using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The Atla board of the georama edit menu (MenuAtoraSelectKey, AtoraBoardKey, AtoraTipKey, DrawAtoraSelect): on the left the town's parts
    /// on plates, one under the other (those found with copies to place first, then empty plates up to the town's part count), each with
    /// its copies left over its copies, its picture and its six element slots; on the right the town's loose chips, 120 cells of five.
    /// On the board the cursor is on a plate (0) or one of its slots (1 to 3 over 4 to 6); Cross on a plate with copies left hands the part
    /// to the placement editor, Cross on a slot takes its chip out or puts the held chip in (only its own chip, once the slot it needs is
    /// set, never in a whole part). On the list Cross swaps the held chip with the cell, Square sorts the chips (objects or villagers
    /// first, in turn). Circle puts a held chip back, else closes the board. A part made whole flashes; a part whose completion event is
    /// due (a house or building, whole, all its copies placed, its villagers met) shows the seal and keeps the cursor on its plate.
    /// An object chip tied to a villager who has not said what his home needs stays hidden, its slot "???".
    /// Dark Heaven Castle's parts are memories: their plates have no copies nor picture until they are whole, and Cross on a whole one fades to
    /// its scene (ATORA_STEP_EVENT_START to ATORA_STEP_EVENT_FADE_IN), then back to the board.
    /// L1 and R1, with no chip held, turn through the boards of the towns reached; only the town the edit menu is open in has parts to place.
    /// </summary>
    public class AtlaBoard
    {
        public enum BoardResults { None, Place, Close }

        /// <summary>
        /// ATORA_OPEN_PLACE, the edit menu's board, whose plates hand their part to the placement editor; ATORA_OPEN_WARN, the town walking
        /// menu's: Cross on a plate or its slots is refused and shows allmenu 200 ("Assemble Georama Parts in edit mode/dungeon, not here.") until
        /// Cross or Circle (ATORA_STEP_WARNING); ATORA_OPEN_VIEW, the dungeon menu's: the plates are refused without a word, the chips move.
        /// </summary>
        public enum OpenModes { Place, Warn, View }

        private enum Steps { FadeIn, FadeOut, Run, CompleteFlash, MemoryFadeOut, MemoryPlay, MemoryFadeIn, ChangeTown }

        public const int ChipListCount = 120;
        public const int SlotCount = GeoramaPartData.ElementCount;

        private const int PlateSlot = 0;
        private const int ListColumnCount = 5;
        private const int ListVisibleRows = 4;
        private const int ListRowCount = ChipListCount / ListColumnCount;
        private const int ListCellSize = 40;
        private const int PlateX = 56;
        private const int PlateHeight = 130;
        private const int ScrollBase = 146;
        private const int ListX = 360;
        private const int ListRestY = 127;
        private const int ListClipTop = 129;
        private const int ListClipBottom = 289;
        private const int ChipSize = 36;
        private const int ChipColumns = 7;
        private const int PictureSize = 84;
        private const int PictureColumns = 6;
        private const int FadeInTicks = 15;
        private const int FadeOutTicks = 18;
        private const int FlashTicks = 40;
        private const int FadeStep = 8;
        private const int FlashFade = 3;
        private const int FlashEnd = 5;
        private const int WindowTop = 61;
        private const int WindowFullTop = 120;
        private const int WindowFullBottom = 277;
        private const int WindowBottom = 366;
        private const int ObjectChipLimit = 40;
        private const int PersonSocketU = 144;
        private const int PersonSocketV = 180;
        public const int MessageBase = 1000;
        public const int MessagesPerTown = 200;
        private const int ChipMessageOffset = 40;
        private const int EmptySlotMessageOffset = 60;
        private const int UnknownSlotMessage = 212;
        private const int NameMessageNothing = 999;
        private const int SlotBlinkCycle = 460;
        private const int SlotBlinkShown = 200;
        private const int HeyCycleBase = 75;
        private const int HeyShown = 70;
        private const int MemoryMusicFadeTicks = 45;
        private const int MemoryFadeOutTicks = 70;
        private const int MemoryFadeInTicks = 64;
        private const int MemoryFadeStep = 2;
        private const int MemorySignU = 0x50;
        private const int ChangeTownTicks = 24;
        private const int ChangeTownStep = 5;
        private const int TownTabWidth = 96;
        private const int TownTabHeight = 48;
        private const int TownArrowX = 326;
        private const int TownArrowY = 66;
        private const int TownArrowWidth = 198;
        public const int NoMemory = -1;

        public BoardResults Result;
        public int ResultPlot;
        public int SoundToPlay;

        /// <summary>
        /// The memory whose scene has just begun, whose game flag the screen sets; NoMemory else.
        /// </summary>
        public int StartedMemory;

        /// <summary>
        /// The music the memories fade and bring back, and their messages (eastking.bin); null without.
        /// </summary>
        public DungeonMusic Music;
        public byte[] ArrayMemoryMessage;

        /// <summary>
        /// The towns L1 and R1 turn through, Norune first (GetAtoraMaxVillage: up to the furthest reached), the opened one among them.
        /// </summary>
        public readonly List<GeoramaGround> ListTownGround;

        private readonly BrightSkyInterface Interface;
        private readonly MemoryScene Memory;
        private readonly List<int> ListPlot;
        private GeoramaGround Ground;
        private GeoramaGround OpenedGround;
        private int TownNumber;
        private Texture2D SozaiSheet;
        private Texture2D HoleGraySheet;
        private Texture2D HoleGoldSheet;
        private Texture2D ObjectChipSheet;
        private Texture2D PersonChipSheet;
        private Texture2D CompleteSheet;
        private Texture2D VillageNameSheet;
        private Texture2D VillageTagSheet;
        private byte[] ArrayBoardMessage;
        private GraphicsDevice Device;
        private int PreviousMusic;
        private OpenModes OpenMode;
        private bool IsWarningShown;
        private const int WarningMessage = 200;
        private const int FullWarningAlpha = 0x80;
        private byte[] ArrayMenuMessage;
        private byte[] ArraySystemMessage;
        private int BoardLength;
        private bool IsOnList;
        private int BoardPos;
        private int SlotCursor;
        private int ListCursor;
        private int ListTopRow;
        private float ListY;
        private int ScrollY;
        private int HeldChip;
        private bool IsHeldFromList;
        private int HeldFromCell;
        private int HeldFromPlot;
        private int HeldFromSlot;
        private Steps Step;
        private int StepCount;
        private Vector2 HandPosition;
        private int VibeTicks;
        private int BracketPhase;
        private int HeyTicks;
        private int SealTicks;
        private int ChipSortKind;

        public AtlaBoard(BrightSkyInterface Interface)
        {
            this.Interface = Interface;
            ListPlot = new List<int>();
            ListTownGround = new List<GeoramaGround>();
            Result = BoardResults.None;
            ResultPlot = GeoramaEditor.NoPlot;
            SoundToPlay = -1;
            StartedMemory = NoMemory;
            Music = null;
            ArrayMemoryMessage = null;
            Memory = new MemoryScene(Interface);
            Device = null;
            PreviousMusic = DungeonMusic.NoMusic;
            OpenMode = OpenModes.Place;
            Ground = null;
            OpenedGround = null;
            TownNumber = 0;
            BoardLength = 0;
            IsOnList = false;
            BoardPos = 0;
            SlotCursor = PlateSlot;
            ListCursor = 0;
            ListTopRow = 0;
            ListY = ListRestY;
            ScrollY = ScrollBase;
            HeldChip = GeoramaGround.NoChip;
            IsHeldFromList = false;
            HeldFromCell = 0;
            HeldFromPlot = GeoramaEditor.NoPlot;
            HeldFromSlot = 0;
            Step = Steps.Run;
            StepCount = 0;
            HandPosition = new Vector2(38f, 175f);
            VibeTicks = 0;
            BracketPhase = 0;
            HeyTicks = 0;
            SealTicks = 0;
            ChipSortKind = 1;
        }

        /// <summary>
        /// Whether the board has ended its fade out.
        /// </summary>
        public bool IsClosed
        {
            get
            {
                return Step == Steps.FadeOut && StepCount > FadeOutTicks;
            }
        }

        /// <summary>
        /// GetMenuAtraEventFlag: whether a memory has the screen, from the board's fade out until its scene ends; the menu then hides its icons and
        /// its help.
        /// </summary>
        public bool IsMemoryRunning
        {
            get
            {
                return Step == Steps.MemoryFadeOut || Step == Steps.MemoryPlay;
            }
        }

        /// <summary>
        /// InitMenuAtora1 and InitMenuAtoraSelect: the board of a town over its georama, its textures (a{n}_ sheets) and messages, the
        /// cursor where it was left (board side and position, or list cell), fading in.
        /// </summary>
        public void Open(GraphicsDevice Device, GeoramaGround Ground, OpenModes OpenMode, byte[] ArrayBoardMessage, byte[] ArrayMenuMessage,
            byte[] ArraySystemMessage, List<string> ListLoadError)
        {
            this.Device = Device;
            OpenedGround = Ground;
            this.OpenMode = OpenMode;
            StartedMemory = NoMemory;
            IsWarningShown = false;
            this.ArrayBoardMessage = ArrayBoardMessage;
            this.ArrayMenuMessage = ArrayMenuMessage;
            this.ArraySystemMessage = ArraySystemMessage;
            if (Device != null)
            {
                VillageNameSheet = Interface.GetCharacterSheet(Device, GeoramaMenuFiles.MenuTexturePrefix + "vilname", ListLoadError);
                VillageTagSheet = Interface.GetCharacterSheet(Device, GeoramaMenuFiles.MenuTexturePrefix + "viltag", ListLoadError);
            }

            Result = BoardResults.None;
            ResultPlot = GeoramaEditor.NoPlot;
            HeldChip = GeoramaGround.NoChip;
            Step = Steps.FadeIn;
            StepCount = 0;
            ShowTown(Ground, ListLoadError);
            if (ListPlot.Count == 0)
            {
                IsOnList = true;
            }
        }

        /// <summary>
        /// InitMenuAtoraSelect: a town's parts, chips and textures on the board, its cursor kept where the town has that plate and slot.
        /// </summary>
        private void ShowTown(GeoramaGround ShownGround, List<string> ListLoadError)
        {
            Ground = ShownGround;
            TownNumber = Ground.Town.TownNumber;
            SozaiSheet = LoadBoardSheet(Device, "sozai", ListLoadError);
            HoleGraySheet = LoadBoardSheet(Device, "holegray", ListLoadError);
            HoleGoldSheet = LoadBoardSheet(Device, "holegold", ListLoadError);
            ObjectChipSheet = LoadBoardSheet(Device, "obtip", ListLoadError);
            PersonChipSheet = LoadBoardSheet(Device, "obperson", ListLoadError);
            CompleteSheet = LoadBoardSheet(Device, "complete", ListLoadError);
            ListPlot.Clear();
            BoardLength = 0;
            for (int P = 0; P < GeoramaMapInfo.PlotCount; ++P)
            {
                if (Ground.Town.ArrayPartData[P].Maximum > 0)
                {
                    ++BoardLength;
                }

                if (Ground.ArrayPartState[P].IsObtained && Ground.ArrayPartState[P].Stock > 0)
                {
                    ListPlot.Add(P);
                }
            }

            BoardPos = Math.Min(BoardPos, Math.Max(BoardLength - 1, 0));
            if (!IsOnList && (GetBoardPlot() == GeoramaEditor.NoPlot || !IsSlotMovable(GetBoardPlot(), SlotCursor - 1)))
            {
                SlotCursor = PlateSlot;
            }

            ScrollY = ScrollBase - PlateHeight * BoardPos;
        }

        private Texture2D LoadBoardSheet(GraphicsDevice Device, string Name, List<string> ListLoadError)
        {
            if (Device == null)
            {
                return null;
            }

            return Interface.GetCharacterSheet(Device, GeoramaMenuFiles.GetBoardTextureName(TownNumber, Name), ListLoadError);
        }

        #region Rules

        /// <summary>
        /// SearchAtoraInfo: the plot of a board position, NoPlot past the listed parts.
        /// </summary>
        private int GetBoardPlot()
        {
            if (BoardPos < 0 || BoardPos >= ListPlot.Count)
            {
                return GeoramaEditor.NoPlot;
            }

            return ListPlot[BoardPos];
        }

        private GeoramaElement GetElement(int Plot, int Slot)
        {
            if (Plot == GeoramaEditor.NoPlot || Slot < 0 || Slot >= SlotCount)
            {
                return GeoramaElement.CreateEmpty();
            }

            return Ground.Town.ArrayPartData[Plot].ArrayElement[Slot];
        }

        private bool IsEnabled(int Plot, int Slot)
        {
            return Plot != GeoramaEditor.NoPlot && Slot >= 0 && Slot < SlotCount && Ground.ArrayPartState[Plot].ArrayElementEnabled[Slot];
        }

        /// <summary>
        /// AtoraBoardEnableMovePos: a slot the cursor may go to, used, its prerequisite's prerequisite free or set.
        /// </summary>
        private bool IsSlotMovable(int Plot, int Slot)
        {
            GeoramaElement Element = GetElement(Plot, Slot);
            if (!Element.IsUsed)
            {
                return false;
            }

            int Link = Element.RequiredElement;
            if (Link >= 0)
            {
                Link = GetElement(Plot, Link).RequiredElement;
            }

            return Link < 0 || IsEnabled(Plot, Link);
        }

        /// <summary>
        /// GoToPos: the first movable slot from Slot down to Minimum + 1, else Minimum.
        /// </summary>
        private int GoToPos(int Plot, int Slot, int Minimum)
        {
            for (int S = Slot; S > Minimum; --S)
            {
                if (IsSlotMovable(Plot, S))
                {
                    return S;
                }
            }

            return Minimum;
        }

        /// <summary>
        /// AtoraCompOrEvent: the part's completion event is due (a house or building, whole, all its copies placed, its villagers met).
        /// </summary>
        private bool IsCompletionDue(int Plot)
        {
            if (Plot == GeoramaEditor.NoPlot)
            {
                return false;
            }

            GeoramaPartData Data = Ground.Town.ArrayPartData[Plot];
            GeoramaPartState State = Ground.ArrayPartState[Plot];
            if (Data.Kind == 0 || !Ground.CheckComplete(Plot) || State.Placed != State.Stock || State.IsCompletionEventSeen)
            {
                return false;
            }

            for (int S = 0; S < SlotCount; ++S)
            {
                GeoramaElement Element = Data.ArrayElement[S];
                if (Element.IsUsed && Element.Id >= ObjectChipLimit && Element.VillagerNumber >= 0 && !IsVillagerMet(Element.VillagerNumber))
                {
                    return false;
                }
            }

            return true;
        }

        private bool IsVillagerMet(int Villager)
        {
            return Villager < 0 || Villager >= GeoramaGround.VillagerSaveCount || Ground.ArrayVillagerTalk[Villager] != 0;
        }

        /// <summary>
        /// AtraTipCanDisplay: an object chip tied to a villager stays hidden until he has said what his home needs.
        /// </summary>
        private bool IsSlotShown(int Plot, int Slot)
        {
            GeoramaElement Element = GetElement(Plot, Slot);
            if (Element.Id >= ObjectChipLimit || Element.VillagerNumber < 0 || Element.VillagerNumber >= GeoramaGround.VillagerSaveCount)
            {
                return true;
            }

            return (Ground.ArrayVillagerFlags[Element.VillagerNumber] & GeoramaGround.AskedHomeFlag) != 0;
        }

        /// <summary>
        /// AtoraTipStatusSearch: -1 unused, 0 free or set, 1 needs the slot beside it, 2 the slot above; +10 when that slot is not set, +10
        /// more when its own prerequisite is not; 50 hidden.
        /// </summary>
        private int GetSlotStatus(int Plot, int Slot)
        {
            GeoramaElement Element = GetElement(Plot, Slot);
            if (!Element.IsUsed)
            {
                return -1;
            }

            if (!IsSlotShown(Plot, Slot))
            {
                return 50;
            }

            int Link = Element.RequiredElement;
            if (Link < 0 || IsEnabled(Plot, Slot))
            {
                return 0;
            }

            int Status = 1;
            if (Link < 3 && Slot >= 3)
            {
                Status = 2;
            }

            if (!IsEnabled(Plot, Link))
            {
                Status += 10;
                int LinkLink = GetElement(Plot, Link).RequiredElement;
                if (LinkLink >= 0 && !IsEnabled(Plot, LinkLink))
                {
                    Status += 10;
                }
            }

            return Status;
        }

        #endregion

        #region Keys

        /// <summary>
        /// A board tick (MenuAtoraSelectKey) with the pressed keys as ShopBoardMenu pad bits.
        /// </summary>
        public void Update(int PadBits)
        {
            ++VibeTicks;
            BracketPhase = (BracketPhase + 1) % 30;
            ++HeyTicks;
            ++SealTicks;
            if (Step != Steps.Run)
            {
                ++StepCount;
            }

            ScrollY += GetScrollStep(ScrollBase - PlateHeight * BoardPos - ScrollY);
            ListY += (ListRestY - ListCellSize * ListTopRow - ListY) / 4f;
            if (IsWarningShown)
            {
                if ((PadBits & (ShopBoardMenu.PadCross | ShopBoardMenu.PadCircle)) != 0)
                {
                    IsWarningShown = false;
                }

                return;
            }

            switch (Step)
            {
                case Steps.FadeIn:
                    if (StepCount > FadeInTicks)
                    {
                        Step = Steps.Run;
                    }
                    return;

                case Steps.FadeOut:
                    return;

                case Steps.CompleteFlash:
                    if (StepCount > FlashTicks || FullAlphaFlash() < FlashEnd)
                    {
                        Step = Steps.Run;
                    }
                    return;

                case Steps.MemoryFadeOut:
                    if (StepCount > MemoryFadeOutTicks)
                    {
                        Step = Steps.MemoryPlay;
                        StartedMemory = GetBoardPlot();
                        Memory.Open(Device, StartedMemory, ArrayMemoryMessage, Music, PreviousMusic);
                    }
                    return;

                case Steps.MemoryPlay:
                    if (Memory.Update(PadBits))
                    {
                        Step = Steps.MemoryFadeIn;
                        StepCount = 0;
                    }
                    return;

                case Steps.MemoryFadeIn:
                    if (StepCount > MemoryFadeInTicks)
                    {
                        Step = Steps.Run;
                    }
                    return;

                case Steps.ChangeTown:
                    if (StepCount > ChangeTownTicks)
                    {
                        Step = Steps.Run;
                    }
                    break;
            }

            int OldBoardPos = BoardPos;
            int OldSlot = SlotCursor;
            int OldCell = ListCursor;
            bool WasOnList = IsOnList;
            if (IsOnList)
            {
                UpdateList(PadBits);
            }
            else
            {
                UpdateBoard(PadBits);
            }

            // A part made whole keeps its sparkle though the cursor goes back to its plate.
            bool IsBoardFree = Step == Steps.Run || Step == Steps.ChangeTown;
            if ((OldBoardPos != BoardPos || OldSlot != SlotCursor || OldCell != ListCursor || WasOnList != IsOnList) && IsBoardFree)
            {
                SoundToPlay = DungeonSoundNumbers.MenuCursor;
            }

            if (IsBoardFree && !IsWarningShown && Result == BoardResults.None)
            {
                TurnTown(PadBits);
            }

            if (Result == BoardResults.Close)
            {
                Step = Steps.FadeOut;
                StepCount = 0;
            }
        }

        /// <summary>
        /// ATORA_SELECT_CHANGE_PAGE: R1 shows the next town's board and L1 the one before, round from the furthest to Norune; refused with a chip
        /// held. The keys go on while the plates and chips fade in (ATORA_STEP_CHANGE_MAP).
        /// </summary>
        private void TurnTown(int PadBits)
        {
            int Turn = 0;
            if ((PadBits & ShopBoardMenu.PadR1) != 0)
            {
                ++Turn;
            }

            if ((PadBits & ShopBoardMenu.PadL1) != 0)
            {
                --Turn;
            }

            if (Turn == 0)
            {
                return;
            }

            if (HeldChip != GeoramaGround.NoChip)
            {
                SoundToPlay = DungeonSoundNumbers.MenuRefuse;
                return;
            }

            int TownIndex = ListTownGround.IndexOf(Ground);
            if (TownIndex < 0 || ListTownGround.Count < 2)
            {
                return;
            }

            ShowTown(ListTownGround[(TownIndex + Turn + ListTownGround.Count) % ListTownGround.Count], new List<string>());
            Step = Steps.ChangeTown;
            StepCount = 0;
            SoundToPlay = DungeonSoundNumbers.MenuConfirm;
        }

        /// <summary>
        /// The plates' scroll, half the way and half of that again rounded toward the odd step (DrawMenuAtoraSelect's integer easing).
        /// </summary>
        private static int GetScrollStep(int Distance)
        {
            int Step = Distance / 2;
            int Odd = Step % 2;
            return Step / 2 + Odd;
        }

        private int FullAlphaFlash()
        {
            return 128 - FlashFade * StepCount;
        }

        /// <summary>
        /// AtoraBoardKey: the board side.
        /// </summary>
        private void UpdateBoard(int PadBits)
        {
            int Plot = GetBoardPlot();
            if ((PadBits & ShopBoardMenu.PadUp) != 0)
            {
                MoveBoardUp();
            }
            else if ((PadBits & ShopBoardMenu.PadDown) != 0)
            {
                MoveBoardDown();
            }
            else if ((PadBits & ShopBoardMenu.PadLeft) != 0)
            {
                --SlotCursor;
                if (SlotCursor <= 0 || SlotCursor == 3)
                {
                    SlotCursor = PlateSlot;
                }
            }
            else if ((PadBits & ShopBoardMenu.PadRight) != 0)
            {
                if (Plot == GeoramaEditor.NoPlot || IsCompletionDue(Plot) || !IsSlotMovable(Plot, SlotCursor))
                {
                    GoToList();
                }
                else
                {
                    ++SlotCursor;
                    if (SlotCursor == 4 || SlotCursor == SlotCount + 1)
                    {
                        GoToList();
                    }
                }
            }

            if (IsOnList)
            {
                return;
            }

            Plot = GetBoardPlot();
            if (IsCompletionDue(Plot))
            {
                SlotCursor = PlateSlot;
            }

            bool IsArrow = (PadBits & (ShopBoardMenu.PadUp | ShopBoardMenu.PadDown | ShopBoardMenu.PadLeft | ShopBoardMenu.PadRight)) != 0;
            if ((PadBits & ShopBoardMenu.PadCross) != 0 && !IsArrow && Plot != GeoramaEditor.NoPlot)
            {
                PressBoardCross(Plot);
            }
            else if ((PadBits & ShopBoardMenu.PadCircle) != 0)
            {
                PressCircle();
            }
        }

        private void MoveBoardUp()
        {
            if (SlotCursor == PlateSlot)
            {
                if (BoardPos > 0)
                {
                    --BoardPos;
                }

                return;
            }

            if (SlotCursor >= 4)
            {
                SlotCursor -= 3;
                return;
            }

            if (BoardPos == 0)
            {
                return;
            }

            --BoardPos;
            int Plot = GetBoardPlot();
            SlotCursor += 3;
            int To = GoToPos(Plot, SlotCursor - 1, 3);
            if (IsSlotMovable(Plot, To))
            {
                SlotCursor = To + 1;
                return;
            }

            SlotCursor -= 3;
            To = GoToPos(Plot, SlotCursor - 1, 0);
            SlotCursor = PlateSlot;
            if (IsSlotMovable(Plot, To))
            {
                SlotCursor = To + 1;
            }
        }

        private void MoveBoardDown()
        {
            if (SlotCursor == PlateSlot)
            {
                if (BoardPos < BoardLength - 1)
                {
                    ++BoardPos;
                }

                return;
            }

            if (SlotCursor <= 3)
            {
                int Plot = GetBoardPlot();
                SlotCursor += 3;
                int To = GoToPos(Plot, SlotCursor - 1, 3);
                if (IsSlotMovable(Plot, To))
                {
                    SlotCursor = To + 1;
                    return;
                }

                if (BoardPos >= BoardLength - 1)
                {
                    return;
                }
            }

            if (BoardPos >= BoardLength - 1)
            {
                return;
            }

            ++BoardPos;
            int NextPlot = GetBoardPlot();
            SlotCursor -= 3;
            int Next = GoToPos(NextPlot, SlotCursor - 1, 0);
            SlotCursor = PlateSlot;
            if (IsSlotMovable(NextPlot, Next))
            {
                SlotCursor = Next + 1;
            }
        }

        private void GoToList()
        {
            IsOnList = true;
            ListCursor = Math.Min(ListTopRow * ListColumnCount + ListColumnCount, ChipListCount - 1);
        }

        /// <summary>
        /// Cross on the board: the plate hands the part over, a slot gives its chip or takes the held one.
        /// </summary>
        private void PressBoardCross(int Plot)
        {
            GeoramaPartState State = Ground.ArrayPartState[Plot];
            if (OpenMode == OpenModes.Warn)
            {
                SoundToPlay = DungeonSoundNumbers.MenuRefuse;
                IsWarningShown = true;
                return;
            }

            if (SlotCursor == PlateSlot)
            {
                if (HeldChip == GeoramaGround.NoChip && State.Placed < State.Stock && IsPlacingTown())
                {
                    SoundToPlay = DungeonSoundNumbers.MenuConfirm;
                    Result = BoardResults.Place;
                    ResultPlot = Plot;
                    return;
                }

                if (HeldChip == GeoramaGround.NoChip && Ground.Town.HasMemories && Ground.CheckComplete(Plot))
                {
                    StartMemory();
                    return;
                }

                SoundToPlay = DungeonSoundNumbers.MenuRefuse;
                return;
            }

            int Slot = SlotCursor - 1;
            if (Ground.CheckComplete(Plot))
            {
                SoundToPlay = DungeonSoundNumbers.MenuRefuse;
                return;
            }

            GeoramaElement Element = GetElement(Plot, Slot);
            if (HeldChip == GeoramaGround.NoChip)
            {
                if (!IsEnabled(Plot, Slot) || IsRequiredByAnother(Plot, Slot))
                {
                    SoundToPlay = DungeonSoundNumbers.MenuRefuse;
                    return;
                }

                HeldChip = Element.Id;
                State.ArrayElementEnabled[Slot] = false;
                IsHeldFromList = false;
                HeldFromPlot = Plot;
                HeldFromSlot = Slot;
                ++Ground.Revision;
                SoundToPlay = DungeonSoundNumbers.AttachmentRemove;
                return;
            }

            bool IsFitting = HeldChip == Element.Id && !IsEnabled(Plot, Slot) && (Element.RequiredElement < 0 || IsEnabled(Plot, Element.RequiredElement))
                && IsSlotShown(Plot, Slot);
            if (!IsFitting)
            {
                SoundToPlay = DungeonSoundNumbers.MenuRefuse;
                return;
            }

            State.ArrayElementEnabled[Slot] = true;
            HeldChip = GeoramaGround.NoChip;
            ++Ground.Revision;
            if (Ground.CheckComplete(Plot))
            {
                SoundToPlay = DungeonSoundNumbers.Sparkle;
                Step = Steps.CompleteFlash;
                StepCount = 0;
                SlotCursor = PlateSlot;
            }
            else
            {
                SoundToPlay = DungeonSoundNumbers.AttachmentSet;
            }
        }

        /// <summary>
        /// Whether the shown town's parts can go to the placement editor: the edit menu's board, on the town it is open in (NowEditMap).
        /// </summary>
        private bool IsPlacingTown()
        {
            return OpenMode == OpenModes.Place && Ground == OpenedGround;
        }

        /// <summary>
        /// ATORA_STEP_EVENT_START on the castle's board: the board and its music fade out before the memory's scene.
        /// </summary>
        private void StartMemory()
        {
            Step = Steps.MemoryFadeOut;
            StepCount = 0;
            if (Music != null)
            {
                PreviousMusic = Music.MusicSet;
                Music.FadeTo(DungeonMusic.NoMusic, MemoryMusicFadeTicks);
            }
        }

        /// <summary>
        /// A set slot of the part at this index or later that needs this one.
        /// </summary>
        private bool IsRequiredByAnother(int Plot, int Slot)
        {
            for (int S = Slot; S < SlotCount; ++S)
            {
                if (IsEnabled(Plot, S) && GetElement(Plot, S).RequiredElement == Slot)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Circle: the held chip goes back where it came from, else the board closes.
        /// </summary>
        private void PressCircle()
        {
            SoundToPlay = DungeonSoundNumbers.MenuRefuse;
            if (HeldChip == GeoramaGround.NoChip)
            {
                Result = BoardResults.Close;
                return;
            }

            if (IsHeldFromList)
            {
                int There = Ground.ArrayChip[HeldFromCell];
                Ground.ArrayChip[HeldFromCell] = HeldChip;
                HeldChip = There;
                return;
            }

            Ground.ArrayPartState[HeldFromPlot].ArrayElementEnabled[HeldFromSlot] = true;
            ++Ground.Revision;
            HeldChip = GeoramaGround.NoChip;
            int Position = ListPlot.IndexOf(HeldFromPlot);
            if (Position >= 0)
            {
                BoardPos = Position;
            }
        }

        /// <summary>
        /// AtoraTipKey: the chip list.
        /// </summary>
        private void UpdateList(int PadBits)
        {
            if ((PadBits & ShopBoardMenu.PadUp) != 0)
            {
                if (ListCursor >= ListColumnCount)
                {
                    ListCursor -= ListColumnCount;
                }
            }
            else if ((PadBits & ShopBoardMenu.PadDown) != 0)
            {
                if (ListCursor < ChipListCount - ListColumnCount)
                {
                    ListCursor += ListColumnCount;
                }
            }
            else if ((PadBits & ShopBoardMenu.PadRight) != 0)
            {
                if (ListCursor % ListColumnCount < ListColumnCount - 1)
                {
                    ++ListCursor;
                }
            }
            else if ((PadBits & ShopBoardMenu.PadLeft) != 0)
            {
                if (ListCursor % ListColumnCount == 0 && ListPlot.Count > 0)
                {
                    LeaveList();
                    return;
                }

                if (ListCursor % ListColumnCount != 0)
                {
                    --ListCursor;
                }
            }

            if (ListCursor / ListColumnCount < ListTopRow)
            {
                ListTopRow = ListCursor / ListColumnCount;
            }
            else if (ListCursor / ListColumnCount > ListTopRow + ListVisibleRows - 1)
            {
                ListTopRow = ListCursor / ListColumnCount - (ListVisibleRows - 1);
            }

            if ((PadBits & ShopBoardMenu.PadCross) != 0)
            {
                int Cell = Ground.ArrayChip[ListCursor];
                if (Cell == HeldChip)
                {
                    SoundToPlay = DungeonSoundNumbers.MenuRefuse;
                    return;
                }

                Ground.ArrayChip[ListCursor] = HeldChip;
                HeldChip = Cell;
                IsHeldFromList = true;
                HeldFromCell = ListCursor;
                SoundToPlay = DungeonSoundNumbers.MenuConfirm;
            }
            else if ((PadBits & ShopBoardMenu.PadCircle) != 0)
            {
                PressCircle();
            }
            else if ((PadBits & ShopBoardMenu.PadSquare) != 0)
            {
                SortChips();
                SoundToPlay = DungeonSoundNumbers.MenuConfirm;
            }
        }

        /// <summary>
        /// Left from the list's first column: back to the part's top slots (from the first two shown rows) or its bottom ones.
        /// </summary>
        private void LeaveList()
        {
            IsOnList = false;
            int Plot = GetBoardPlot();
            if (Plot == GeoramaEditor.NoPlot || IsCompletionDue(Plot))
            {
                SlotCursor = PlateSlot;
                return;
            }

            int From = 5;
            if (ListCursor < ListTopRow * ListColumnCount + 2 * ListColumnCount)
            {
                From = 2;
            }

            int Slot = GoToPos(Plot, From, 0);
            SlotCursor = PlateSlot;
            if (IsSlotMovable(Plot, Slot))
            {
                SlotCursor = Slot + 1;
            }
        }

        /// <summary>
        /// SeitonAtoraTipBoard: the chips by number, objects or villagers first, empty cells last; when nothing moves the other group goes
        /// first instead.
        /// </summary>
        private void SortChips()
        {
            for (int Try = 0; Try < 3; ++Try)
            {
                bool IsMoved = false;
                for (int I = 0; I < ChipListCount; ++I)
                {
                    for (int J = I + 1; J < ChipListCount; ++J)
                    {
                        if (GetChipRank(Ground.ArrayChip[I]) > GetChipRank(Ground.ArrayChip[J]))
                        {
                            int Swapped = Ground.ArrayChip[I];
                            Ground.ArrayChip[I] = Ground.ArrayChip[J];
                            Ground.ArrayChip[J] = Swapped;
                            IsMoved = true;
                        }
                    }
                }

                if (IsMoved)
                {
                    return;
                }

                ChipSortKind = 3 - ChipSortKind;
            }
        }

        private int GetChipRank(int Chip)
        {
            if (Chip == GeoramaGround.NoChip)
            {
                return int.MaxValue;
            }

            int Group = 1;
            if (Chip >= ObjectChipLimit)
            {
                Group = 2;
            }

            int GroupRank = 1;
            if (Group != ChipSortKind)
            {
                GroupRank = 2;
            }

            return GroupRank * 1000 + Chip;
        }

        /// <summary>
        /// The board's help: the part's message, a slot's chip or hint, "???" for a slot whose prerequisite is missing or hidden, a list
        /// cell's chip; 0 for nothing.
        /// </summary>
        public int GetHelpMessage(out bool IsMenuMessage)
        {
            IsMenuMessage = false;
            if (Step == Steps.FadeIn || IsMemoryRunning)
            {
                return 0;
            }

            int TownBase = MessageBase + MessagesPerTown * TownNumber;
            if (IsOnList)
            {
                int Chip = Ground.ArrayChip[ListCursor];
                if (Chip == GeoramaGround.NoChip)
                {
                    Chip = HeldChip;
                }

                return GetChipMessage(TownBase, Chip);
            }

            int Plot = GetBoardPlot();
            if (Plot == GeoramaEditor.NoPlot)
            {
                return 0;
            }

            if (SlotCursor == PlateSlot)
            {
                return TownBase + Ground.GetPlotMessage(Plot);
            }

            int Slot = SlotCursor - 1;
            int Status = GetSlotStatus(Plot, Slot);
            if (Status >= 10)
            {
                IsMenuMessage = true;
                return UnknownSlotMessage;
            }

            int Message = GetChipMessage(TownBase, GetElement(Plot, Slot).Id);
            if (!IsEnabled(Plot, Slot))
            {
                Message += EmptySlotMessageOffset;
            }

            return Message;
        }

        private int GetChipMessage(int TownBase, int Chip)
        {
            if (Chip < 0 || Chip >= GeoramaTown.ChipKindCount)
            {
                return 0;
            }

            int Message = TownBase + ChipMessageOffset + Ground.Town.ArrayChipMessage[Chip];
            if (Chip >= ObjectChipLimit)
            {
                Message += ChipMessageOffset;
            }

            return Message;
        }

        #endregion

        #region Drawing

        private int GetAlpha()
        {
            int Alpha = 0x80;
            if (Step == Steps.FadeIn)
            {
                Alpha = FadeStep * StepCount;
            }
            else if (Step == Steps.FadeOut)
            {
                Alpha = 0x80 - FadeStep * StepCount;
            }
            else if (Step == Steps.ChangeTown)
            {
                Alpha = ChangeTownStep * StepCount;
            }

            return Math.Min(Math.Max(Alpha, 0), 0x80);
        }

        /// <summary>
        /// DrawAtoraSelect: the plates, the "OK" sign, the completion flash, the chip list with the town's tabs, frame, scroll bar and count,
        /// the part names, then the cursor and the held chip.
        /// </summary>
        public void Draw(CustomSpriteBatch g)
        {
            if (Step == Steps.MemoryPlay)
            {
                Memory.Draw(g);
                return;
            }

            DrawBoard(g);
            DrawMemoryFade(g);
            if (IsWarningShown)
            {
                Interface.DrawCentredMessage(g, ArrayMenuMessage, WarningMessage, string.Empty, FullWarningAlpha);
            }
        }

        /// <summary>
        /// AllFadeForMenu: the black over the board as a memory starts and once it has ended, under the menu's icons.
        /// </summary>
        private void DrawMemoryFade(CustomSpriteBatch g)
        {
            int Fade = 0;
            if (Step == Steps.MemoryFadeOut)
            {
                Fade = MemoryFadeStep * StepCount;
            }
            else if (Step == Steps.MemoryFadeIn)
            {
                Fade = BrightSkyInterface.FullIntensity - MemoryFadeStep * StepCount;
            }

            Fade = Math.Min(Math.Max(Fade, 0), BrightSkyInterface.FullIntensity);
            if (Fade > 0)
            {
                Interface.FillBox(g, 0, 0, BrightSkyInterface.ScreenWidth, BrightSkyInterface.ScreenHeight, BrightSkyInterface.GetColor(0, 0, 0, Fade));
            }
        }

        private void DrawBoard(CustomSpriteBatch g)
        {
            if (SozaiSheet == null)
            {
                return;
            }

            int Alpha = GetAlpha();
            for (int K = 0; K < BoardLength; ++K)
            {
                int Y = ScrollY + PlateHeight * K;
                if (K < ListPlot.Count)
                {
                    DrawPlate(g, PlateX, Y, ListPlot[K], Alpha);
                }
                else
                {
                    DrawEmptyPlate(g, PlateX, Y, Alpha);
                }
            }

            DrawOkSign(g, Alpha);
            if (Step == Steps.CompleteFlash)
            {
                int FlashAlpha = FullAlphaFlash();
                if (FlashAlpha > 0)
                {
                    Interface.DrawAdditiveSprite(g, SozaiSheet, new Rectangle(52, 139, 268, 130), 140, 448, 116, 64, FlashAlpha);
                }
            }

            DrawChipList(g, Alpha);
            DrawPartNames(g, Alpha);
            DrawTownArrows(g);
            if (Step == Steps.Run || Step == Steps.CompleteFlash)
            {
                DrawCursor(g);
            }
        }

        /// <summary>
        /// AtoraBoardFadeEffect as a mask: the plates show fully in the window from 120 to 277, fading out over 60 texels above and 90
        /// below it.
        /// </summary>
        private static int GetWindowAlpha(int Y, int Alpha)
        {
            if (Y < WindowTop || Y > WindowBottom)
            {
                return 0;
            }

            if (Y < WindowFullTop)
            {
                return Alpha * (Y - WindowTop) / (WindowFullTop - WindowTop);
            }

            if (Y > WindowFullBottom)
            {
                return Alpha * (WindowBottom - Y) / (WindowBottom - WindowFullBottom);
            }

            return Alpha;
        }

        private void DrawPlateSprite(CustomSpriteBatch g, Texture2D Sheet, int X, int Y, int Width, int Height, int U, int V, int SourceWidth,
            int SourceHeight, Color Tint, int Alpha)
        {
            int Top = Math.Max(Y, WindowTop);
            int Bottom = Math.Min(Y + Height, WindowBottom);
            if (Bottom <= Top || Sheet == null || Height <= 0)
            {
                return;
            }

            int Shown = GetWindowAlpha((Top + Bottom) / 2, Alpha);
            if (Shown <= 0)
            {
                return;
            }

            int SourceTop = V + (Top - Y) * SourceHeight / Height;
            int SourceBottom = V + (Bottom - Y) * SourceHeight / Height;
            Color SpriteColor = new Color(Tint.R, Tint.G, Tint.B, (byte)Math.Min(255, Shown * 2));
            g.Draw(Sheet, new Rectangle(X, Top, Width, Bottom - Top), new Rectangle(U, SourceTop, SourceWidth, Math.Max(SourceBottom - SourceTop, 1)), SpriteColor);
        }

        /// <summary>
        /// DrawAtora: the plate (golden once whole), the copies gauge and "left / all" count, the picture, and the six slots: link arrows,
        /// covers for unmet prerequisites, sockets, set chips (tinted once whole) and the "!" of villagers not met; or the wobbling seal of a
        /// due completion event.
        /// </summary>
        private void DrawPlate(CustomSpriteBatch g, int X, int Y, int Plot, int Alpha)
        {
            if (Y < -100 || Y > 460)
            {
                return;
            }

            GeoramaPartData Data = Ground.Town.ArrayPartData[Plot];
            GeoramaPartState State = Ground.ArrayPartState[Plot];
            bool IsWhole = Ground.CheckComplete(Plot);
            int PlateV = 0;
            if (IsWhole)
            {
                PlateV = 120;
            }

            DrawPlateSprite(g, SozaiSheet, X, Y, 256, 120, 0, PlateV, 256, 121, Color.White, Alpha);
            if (State.Stock > 0 && !Ground.Town.HasMemories)
            {
                int Empty = 83 - State.Placed * 83 / State.Stock;
                if (Empty > 0)
                {
                    DrawPlateSprite(g, SozaiSheet, X + 12, Y + 107 - Empty, 12, Empty, 244, 323 - Empty, 12, Empty, Color.White, Alpha);
                }

                DrawCopies(g, X, Y, State.Stock - State.Placed, State.Stock, Alpha);
            }

            int Picture = Data.PictureNumber;
            int PictureX = X + 32;
            int PictureY = Y + 8;
            if (Ground.Town.HasMemories)
            {
                PictureX = X + 20;
                PictureY = Y + 12;
            }

            if (IsWhole || !Ground.Town.HasMemories)
            {
                DrawPlateSprite(g, SozaiSheet, PictureX, PictureY, PictureSize, PictureSize, 260 + PictureSize * (Picture / PictureColumns),
                    PictureSize * (Picture % PictureColumns), PictureSize, PictureSize, Color.White, Alpha);
            }

            if (!Data.ArrayElement[0].IsUsed)
            {
                DrawPlateSprite(g, SozaiSheet, X + 136, Y - 1, 120, 93, 0, 240, 120, 92, Color.White, Alpha);
                DrawPlateSprite(g, SozaiSheet, X + 136, Y + 7, 100, 28, 0, 356, 100, 28, Color.White, Alpha);
                return;
            }

            if (IsCompletionDue(Plot))
            {
                int ElementCount = 0;
                foreach (GeoramaElement ActiveElement in Data.ArrayElement)
                {
                    if (ActiveElement.IsUsed)
                    {
                        ++ElementCount;
                    }
                }

                double Wobble = Math.Cos(Math.PI * SealTicks / (160 + ElementCount / 2));
                int SealX = (int)(X + 112 - 6 + 6 * Wobble + 8 * Math.Cos(Math.PI * SealTicks / (180 + ElementCount)));
                int SealY = (int)(Y + 6 + 2 * Wobble + 4 * Math.Sin(Math.PI * SealTicks / (140 + ElementCount)));
                DrawPlateSprite(g, CompleteSheet, SealX, SealY, (int)(128 + 6 * Wobble), (int)(88 + 3 * Wobble), 0, 40, 128, 88, Color.White, Alpha);
                return;
            }

            for (int S = 0; S < SlotCount; ++S)
            {
                DrawSlot(g, X + 120 + 44 * (S % 3), Y + 8 + 45 * (S / 3), Plot, S, IsWhole, Alpha);
            }
        }

        /// <summary>
        /// The copies left and in all at the plate's top.
        /// </summary>
        private void DrawCopies(CustomSpriteBatch g, int X, int Y, int Left, int All, int Alpha)
        {
            int Shown = GetWindowAlpha(Y + 11, Alpha);
            if (Shown <= 0)
            {
                return;
            }

            Interface.DrawPartCount(g, X, Y, Left, All, BrightSkyInterface.GetColor(0x80, 0x80, 0x80, Shown));
        }

        private void DrawSlot(CustomSpriteBatch g, int X, int Y, int Plot, int Slot, bool IsWhole, int Alpha)
        {
            GeoramaElement Element = GetElement(Plot, Slot);
            if (!Element.IsUsed)
            {
                return;
            }

            int Status = GetSlotStatus(Plot, Slot);
            if (Status > 0 && Status < 50 && (Status < 20 || Status > 48))
            {
                bool IsBeside = Status % 10 == 1;
                int ArrowU = 172;
                int DeltaX = 12;
                int DeltaY = -12;
                if (IsBeside)
                {
                    ArrowU += 12;
                    DeltaX = -10;
                    DeltaY = 8;
                }

                int ArrowV = 390;
                int ArrowHeight = 14;
                if ((VibeTicks + Slot * 37) % SlotBlinkCycle > SlotBlinkShown)
                {
                    DeltaY += 3;
                    ArrowV = 404;
                    ArrowHeight = 10;
                }

                DrawPlateSprite(g, SozaiSheet, X + DeltaX, Y + DeltaY, 12, ArrowHeight, ArrowU, ArrowV, 12, ArrowHeight, Color.White, Alpha);
            }

            if (Status >= 10)
            {
                DrawPlateSprite(g, SozaiSheet, X, Y, 36, 35, 220, 346, 36, 37, Color.White, Alpha);
            }

            Point Cell = GetChipCell(Element.Id);
            if ((Element.RequiredElement < 0 || Status < 3) && Status != 50)
            {
                Texture2D HoleSheet = HoleGraySheet;
                Color HoleColor = Color.White;
                if (IsWhole)
                {
                    HoleSheet = HoleGoldSheet;
                    HoleColor = BrightSkyInterface.GetColor(0x8C, 0x80, 0x50, 0x80);
                }

                Point Socket = Cell;
                if (Element.Id >= ObjectChipLimit)
                {
                    Socket = new Point(PersonSocketU, PersonSocketV);
                }

                DrawPlateSprite(g, HoleSheet, X, Y, ChipSize, ChipSize, Socket.X, Socket.Y, ChipSize, 37, HoleColor, Alpha);
            }

            if (IsEnabled(Plot, Slot))
            {
                Color ChipColor = Color.White;
                if (IsWhole)
                {
                    ChipColor = BrightSkyInterface.GetColor(0x80, 0x44, 0x00, 0x80);
                }

                DrawPlateSprite(g, GetChipSheet(Element.Id), X, Y, ChipSize, 35, Cell.X, Cell.Y, ChipSize, 35, ChipColor, Alpha);
                if (!IsWhole && Element.VillagerNumber >= 0 && !IsVillagerMet(Element.VillagerNumber) && HeyTicks % (Element.Id + HeyCycleBase) < HeyShown)
                {
                    DrawPlateSprite(g, CompleteSheet, X - 9, Y - 7, 32, 21, 226, 0, 32, 22, Color.White, Alpha);
                }
            }
        }

        private Texture2D GetChipSheet(int Chip)
        {
            if (Chip >= ObjectChipLimit)
            {
                return PersonChipSheet;
            }

            return ObjectChipSheet;
        }

        /// <summary>
        /// A chip's cell in its sheet: 7 cells of 36 to a row.
        /// </summary>
        private Point GetChipCell(int Chip)
        {
            int Picture = 0;
            if (Chip >= 0 && Chip < GeoramaTown.ChipKindCount)
            {
                Picture = Ground.Town.ArrayChipPicture[Chip];
            }

            return new Point((Picture % ChipColumns) * ChipSize, (Picture / ChipColumns) * ChipSize);
        }

        /// <summary>
        /// DrawAtoraNothing: an empty plate (a 9-slice of the sozai sheet) with its "NOTHING" caption.
        /// </summary>
        private void DrawEmptyPlate(CustomSpriteBatch g, int X, int Y, int Alpha)
        {
            if (Y < -100 || Y > 460)
            {
                return;
            }

            DrawPlateSprite(g, SozaiSheet, X, Y, 18, 18, 184, 346, 18, 18, Color.White, Alpha);
            DrawPlateSprite(g, SozaiSheet, X + 238, Y, 18, 18, 202, 346, 18, 18, Color.White, Alpha);
            DrawPlateSprite(g, SozaiSheet, X, Y + 102, 18, 18, 184, 364, 18, 18, Color.White, Alpha);
            DrawPlateSprite(g, SozaiSheet, X + 238, Y + 102, 18, 18, 202, 364, 18, 18, Color.White, Alpha);
            DrawPlateSprite(g, SozaiSheet, X + 18, Y, 220, 18, 200, 346, 4, 18, Color.White, Alpha);
            DrawPlateSprite(g, SozaiSheet, X + 18, Y + 102, 220, 18, 200, 364, 4, 18, Color.White, Alpha);
            DrawPlateSprite(g, SozaiSheet, X, Y + 18, 18, 84, 184, 360, 18, 4, Color.White, Alpha);
            DrawPlateSprite(g, SozaiSheet, X + 238, Y + 18, 18, 84, 202, 360, 18, 4, Color.White, Alpha);
            DrawPlateSprite(g, SozaiSheet, X + 64, Y + 44, 132, 30, 124, 418, 132, 30, Color.White, Alpha);
        }

        /// <summary>
        /// The "OK" sign bobbing under the chosen plate while a copy of its part is left to place and the board has settled; on a whole memory
        /// the sign beside it in the sheet, which offers its scene.
        /// </summary>
        private void DrawOkSign(CustomSpriteBatch g, int Alpha)
        {
            int Plot = GetBoardPlot();
            if (IsOnList || Plot == GeoramaEditor.NoPlot || Math.Abs(ScrollY - (ScrollBase - PlateHeight * BoardPos)) > 4 || CompleteSheet == null)
            {
                return;
            }

            int SignU = 0;
            if (Ground.Town.HasMemories && Ground.CheckComplete(Plot))
            {
                SignU = MemorySignU;
            }
            else if (!IsPlacingTown() || Ground.ArrayPartState[Plot].Placed == Ground.ArrayPartState[Plot].Stock)
            {
                return;
            }

            int Y = (int)(208 + 8 * Math.Sin(Math.PI * ((VibeTicks % 89) - 45) / 45));
            g.Draw(CompleteSheet, new Rectangle(131, Y + 1, 80, 32), new Rectangle(SignU, 0, 80, 32), BrightSkyInterface.GetColor(6, 6, 6, Alpha * 80 >> 7));
            g.Draw(CompleteSheet, new Rectangle(128, Y, 80, 32), new Rectangle(SignU, 0, 80, 32), BrightSkyInterface.GetAlpha(Alpha));
        }

        /// <summary>
        /// The chip list: 120 cells of the personal board sheet, shaded across, the chips from obtip and obperson, the town's tab over its bar
        /// and its name, the frame, the scroll bar and the count of chips over 120.
        /// </summary>
        private void DrawChipList(CustomSpriteBatch g, int Alpha)
        {
            // As the town changes only its chips fade in over the board.
            Color ChipColor = BrightSkyInterface.GetAlpha(Alpha);
            if (Step == Steps.ChangeTown)
            {
                Alpha = BrightSkyInterface.FullIntensity;
            }

            Color BoardColor = BrightSkyInterface.GetAlpha(Alpha);
            for (int R = 0; R < ListRowCount; ++R)
            {
                int RowY = (int)ListY + R * ListCellSize;
                if (RowY > ListClipBottom)
                {
                    break;
                }

                for (int C = 0; C < ListColumnCount; ++C)
                {
                    int Shade = 0x80 - 9 * C + C * (C - 1) / 2;
                    DrawListClipped(g, Interface.PersonalBoardSheet, ListX + C * ListCellSize, RowY, 0x20, 0x14, ListCellSize, ListCellSize,
                        BrightSkyInterface.GetColor(Shade, Shade, Shade, Alpha));
                    int Chip = Ground.ArrayChip[R * ListColumnCount + C];
                    if (Chip != GeoramaGround.NoChip)
                    {
                        Point Cell = GetChipCell(Chip);
                        DrawListClipped(g, GetChipSheet(Chip), 362 + ListCellSize * C, RowY + 1, Cell.X, Cell.Y, ChipSize, ChipSize, ChipColor);
                    }
                }
            }

            if (VillageTagSheet != null && VillageNameSheet != null)
            {
                DrawTownTabs(g, BoardColor);
                Interface.DrawStretchedSprite(g, VillageNameSheet, new Rectangle(340, 31, 256, 39), 0, TownNumber * 40, 256, 40, BoardColor);
            }

            Texture2D Board = Interface.PersonalBoardSheet;
            Interface.DrawStretchedSprite(g, Board, new Rectangle(340, 121, 20, 191), 0, 0, 20, 192, BoardColor);
            Interface.DrawStretchedSprite(g, Board, new Rectangle(360, 121, 200, 20), 20, 0, 200, 20, BoardColor);
            Interface.DrawStretchedSprite(g, Board, new Rectangle(560, 121, 36, 191), 220, 0, 36, 192, BoardColor);
            Interface.DrawStretchedSprite(g, Board, new Rectangle(360, 281, 200, 31), 20, 160, 200, 32, BoardColor);
            int BarY = 142 + 114 * ListTopRow / ListRowCount;
            Interface.DrawSprite(g, Board, 572, BarY, 174, 20, 8, 4, BoardColor);
            Interface.DrawStretchedSprite(g, Board, new Rectangle(572, BarY + 4, 8, 12), 174, 24, 8, 4, BoardColor);
            Interface.DrawSprite(g, Board, 572, BarY + 15, 174, 28, 8, 4, BoardColor);
            Interface.DrawStretchedSprite(g, Board, new Rectangle(550, 81, 48, 47), 256, 144, 48, 48, BoardColor);
            int Count = 0;
            for (int C = 0; C < ChipListCount; ++C)
            {
                if (Ground.ArrayChip[C] != GeoramaGround.NoChip)
                {
                    ++Count;
                }
            }

            if (HeldChip != GeoramaGround.NoChip)
            {
                ++Count;
            }

            Interface.DrawNumber(g, Board, ChipListCount, 589, 106, 0x90, 0xDC, 12, 12, 1, BoardColor);
            Interface.DrawNumber(g, Board, Count, 584, 86, 0x90, 0xDC, 12, 12, 1, BoardColor);
        }

        /// <summary>
        /// PersonalBoardTagDraw: the tabs of the towns, each over the one further from the shown town, whose own comes last over the bar.
        /// </summary>
        private void DrawTownTabs(CustomSpriteBatch g, Color BoardColor)
        {
            int TownIndex = ListTownGround.IndexOf(Ground);
            for (int T = 0; T < TownIndex; ++T)
            {
                DrawTownTab(g, ListTownGround[T].Town.TownNumber, BoardColor);
            }

            for (int T = ListTownGround.Count - 1; T > TownIndex && TownIndex >= 0; --T)
            {
                DrawTownTab(g, ListTownGround[T].Town.TownNumber, BoardColor);
            }

            Interface.DrawStretchedSprite(g, VillageTagSheet, new Rectangle(340, 102, 256, 19), 0, 0x90, 256, 20, BoardColor);
            DrawTownTab(g, TownNumber, BoardColor);
        }

        private void DrawTownTab(CustomSpriteBatch g, int Town, Color BoardColor)
        {
            Interface.DrawStretchedSprite(g, VillageTagSheet, new Rectangle(340 + 26 * Town, 74, TownTabWidth, TownTabHeight - 1), (Town % 2) * TownTabWidth,
                (Town / 2) * TownTabHeight, TownTabWidth, TownTabHeight, BoardColor);
        }

        /// <summary>
        /// The two arrows bobbing beside the town's name once there is another town to turn to.
        /// </summary>
        private void DrawTownArrows(CustomSpriteBatch g)
        {
            if (ListTownGround.Count < 2)
            {
                return;
            }

            int Alpha = GetAlpha();
            if (Step == Steps.ChangeTown)
            {
                Alpha = BrightSkyInterface.FullIntensity;
            }

            Interface.DrawPageArrows(g, TownArrowX, TownArrowY, TownArrowWidth, VibeTicks, Alpha);
        }

        private void DrawListClipped(CustomSpriteBatch g, Texture2D Sheet, int X, int Y, int U, int V, int Width, int Height, Color SpriteColor)
        {
            if (Sheet == null)
            {
                return;
            }

            int Top = Math.Max(Y, ListClipTop);
            int Bottom = Math.Min(Y + Height, ListClipBottom);
            if (Bottom <= Top)
            {
                return;
            }

            g.Draw(Sheet, new Rectangle(X, Top, Width, Bottom - Top), new Rectangle(U, V + Top - Y, Width, Bottom - Top), SpriteColor);
        }

        /// <summary>
        /// AtoraNameDraw: the names of the plates around the chosen one (SystemMes 1000 + 200 * town + its message), centred on x 186 at 92
        /// under each plate's top.
        /// </summary>
        private void DrawPartNames(CustomSpriteBatch g, int Alpha)
        {
            if (ArraySystemMessage == null)
            {
                return;
            }

            for (int I = 0; I < 3; ++I)
            {
                int Position = BoardPos - 1 + I;
                if (Position < 0 || Position >= ListPlot.Count)
                {
                    continue;
                }

                int Y = ScrollY + 92 + PlateHeight * Position;
                int Shown = GetWindowAlpha(Y + 8, Alpha);
                if (Y < 96 || Y > 341 || Shown <= 0)
                {
                    continue;
                }

                string Name = GetMessageText(ArraySystemMessage, MessageBase + MessagesPerTown * TownNumber + Ground.GetPlotMessage(ListPlot[Position]));
                if (Name.Length == 0)
                {
                    continue;
                }

                GaijiTextStyle Style = GaijiFont.MenuNameStyle;
                int Width = Interface.Font.MeasureWidth(Name, Style);
                Interface.DrawText(g, Name, 186 - Width / 2, Y, Style, Style.DefaultColor, Shown);
            }
        }

        /// <summary>
        /// The first line of a message, empty without one.
        /// </summary>
        public static string GetMessageText(byte[] ArrayMessage, int MessageNumber)
        {
            if (ArrayMessage == null || MessageNumber == NameMessageNothing)
            {
                return string.Empty;
            }

            short[] ArrayCode = MonsterScript.ReadMessageCodes(ArrayMessage, 0, MessageNumber);
            if (ArrayCode == null)
            {
                return string.Empty;
            }

            DungeonEventMessage Message = new DungeonEventMessage(ArrayCode);
            if (Message.ListPage.Count == 0 || Message.ListPage[0].Count == 0)
            {
                return string.Empty;
            }

            return Message.ListPage[0][0].Text;
        }

        /// <summary>
        /// The cursor: brackets on the plate (86), a slot or a list cell (36), and the hand easing a quarter of the way, pointing, over a
        /// set slot or a chip, or holding the chip.
        /// </summary>
        private void DrawCursor(CustomSpriteBatch g)
        {
            int TargetX;
            int TargetY;
            int Frame = 36;
            int FrameX;
            int FrameY;
            bool IsOverChip = false;
            int Plot = GetBoardPlot();
            if (IsOnList)
            {
                TargetX = 334 + ListCellSize * (ListCursor % ListColumnCount);
                TargetY = 138 + ListCellSize * Math.Min(Math.Max(ListCursor / ListColumnCount - ListTopRow, 0), ListVisibleRows - 1);
                FrameX = TargetX;
                FrameY = TargetY;
                IsOverChip = Ground.ArrayChip[ListCursor] != GeoramaGround.NoChip;
            }
            else if (Plot == GeoramaEditor.NoPlot)
            {
                TargetX = 76;
                TargetY = 176;
                FrameX = TargetX;
                FrameY = TargetY;
                Frame = 0;
            }
            else if (SlotCursor == PlateSlot)
            {
                TargetX = 56;
                TargetY = 176;
                FrameX = 58;
                FrameY = 161;
                Frame = 86;
                if (Ground.Town.HasMemories)
                {
                    Frame = 0;
                }
            }
            else
            {
                TargetX = 146 + 44 * ((SlotCursor + 2) % 3);
                TargetY = 167;
                if (SlotCursor > 3)
                {
                    TargetY = 210;
                }

                FrameX = TargetX + 3;
                FrameY = TargetY - 5;
                IsOverChip = IsEnabled(Plot, SlotCursor - 1);
            }

            if (Frame > 0)
            {
                Interface.DrawMenuBrackets(g, FrameX + 21, FrameY - 14, Frame, Frame, BracketPhase, BrightSkyInterface.FullIntensity);
            }

            int HandU = 0x40;
            if (HeldChip != GeoramaGround.NoChip)
            {
                HandU = 0x80;
                TargetX += 25;
                TargetY += 12;
            }
            else if (IsOverChip)
            {
                HandU = 0x60;
                TargetX += 25;
                TargetY += 12;
            }

            HandPosition.X += (TargetX - HandPosition.X) / 4f;
            HandPosition.Y += (TargetY - HandPosition.Y) / 4f;
            if (HeldChip != GeoramaGround.NoChip)
            {
                int SwayX = (int)(7 * Math.Cos(0.0805536583 * VibeTicks));
                int SwayY = (int)(5 * Math.Sin(0.116355285 * VibeTicks));
                Point Cell = GetChipCell(HeldChip);
                Texture2D ChipSheet = GetChipSheet(HeldChip);
                if (ChipSheet != null)
                {
                    g.Draw(ChipSheet, new Rectangle((int)HandPosition.X + SwayX + 7, (int)HandPosition.Y + SwayY - 11, ChipSize, ChipSize),
                        new Rectangle(Cell.X, Cell.Y, ChipSize, ChipSize), BrightSkyInterface.GetColor(10, 10, 10, 0x50));
                    g.Draw(ChipSheet, new Rectangle((int)HandPosition.X + SwayX + 2, (int)HandPosition.Y + SwayY - 14, ChipSize, ChipSize),
                        new Rectangle(Cell.X, Cell.Y, ChipSize, ChipSize), Color.White);
                }
            }

            Interface.DrawHand(g, (int)HandPosition.X, (int)HandPosition.Y, VibeTicks, HandU);
        }

        #endregion
    }
}
