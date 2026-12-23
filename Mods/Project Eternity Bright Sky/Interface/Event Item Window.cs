using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The window an event script opens to ask for an item (_ITEM_USE_WINDOW, BtMiniItemSelect and InitEventItemSelect(0x18, list, pack, 0xB4,
    /// 0xD2, filtered, 0), EventItemSelectKey and EventItemSelectDraw of menu_save.cpp): the dungeon stands still and dims to half while the
    /// bag shows on the eventmnu board, one cell per cell of the bag, five to a row and two rows at a time, with the items packed at its start.
    /// Directions move the hand (up and down by a row), Square sorts the bag, Confirm on an item gives it to the script, Cancel gives none; a
    /// confirm on an empty cell is refused. The item under the hand shows its name and description (eventuse.bin, message item + 500). The
    /// window fades in by 8 a frame while the screen dims by 4. An item of the script's list leaves the bag once given
    /// (DungeonEventScript.IsItemUsedUp); any other is given and kept.
    /// </summary>
    public class EventItemWindow
    {
        public enum WindowStates { Closed, FadeIn, Choosing, Refused }

        public const int PadUp = 1;
        public const int PadDown = 2;
        public const int PadLeft = 4;
        public const int PadRight = 8;
        public const int PadConfirm = 16;
        public const int PadCancel = 32;
        public const int PadSquare = 64;

        public const int Columns = 5;
        public const int CellWidth = 0x2A;
        public const int RowHeight = 0x28;

        /// <summary>
        /// The board's corner for the US menus (0xB4, 0xD2 with lang_y -0x10).
        /// </summary>
        public const int BoardX = 0xB4;
        public const int BoardY = 0xD2 - 0x10;

        private const int FadeInStep = 8;
        private const int DimStep = 4;
        private const int DimmedBrightness = 0x40;
        private const int RowsTop = 56;
        private const int RowsBottom = 136;
        private const int CellsLeft = 28;
        private const int CellSize = 0x28;
        private const int CellU = 0x116;
        private const int IconLeft = 32;
        private const int IconTop = 4;
        private const int MaximumIcons = 100;
        private const int CursorLeft = 6;
        private const int CursorTop = 60;
        private const int BracketShiftX = 0x10;
        private const int BracketShiftY = -9;
        private const int BracketSize = 0x24;
        private const float CursorEase = 4f;
        private const int MoveEase = 4;
        private const int MoveSnap = 4;
        private const int MessageX = 20 - 4;
        private const int MessageY = 146;
        private const int RefusalMessage = 1;
        private const int RefusalX = 0xDC;
        private const int RefusalY = 0xA0;

        /// <summary>
        /// DrawEventAndFishMenuBoard for the US: the board's extra height (kakudai_tate) and its side pieces' extra width (kakudai_yoko).
        /// </summary>
        private const int ExtraHeight = 16;
        private const int ExtraWidth = 10;
        private const int SideEdge = ExtraWidth + 6;
        private const int TopPieceHeight = 0x94;
        private const int MiddlePieceV = 0x94;
        private const int MiddlePieceHeight = 0x14;
        private const int MiddleStretch = 0x32;
        private const int BottomPieceV = 0xC6;
        private const int BottomPieceHeight = 0x1E;
        private const int ScrollBarLeft = 0xF6;
        private const int ScrollBarTop = 0x3C;
        private const float ScrollBarTravel = 68f;
        private const float ScrollBarLength = 136f;
        private const int ScrollBarV = 0xE4;
        private const int ScrollBarWidth = 8;
        private const int ScrollBarSourceHeight = 0xC;

        private readonly BrightSkyInterface Interface;
        private readonly Texture2D EventBoardSheet;
        private readonly Texture2D BaitBoardSheet;
        private readonly byte[] ArrayMessage;
        private Texture2D BoardSheet;

        /// <summary>
        /// The script that asks for a bait, which knows them; null when any item may be given.
        /// </summary>
        private DungeonEventScript BaitScript;

        public WindowStates State;
        public int StateTime;
        public int Cursor;
        public int ScrollRow;
        public Item SelectedItem;

        /// <summary>
        /// The bag's copy SelectedItem was given from, or null.
        /// </summary>
        public OwnedItem SelectedCopy;

        private ItemPack Pack;
        private float ItemMoveY;
        private float ScrollBarY;
        private Vector2 CursorPosition;
        private int VibeTicks;
        private int BracketPhase;
        private Item.ItemCategories NextSortCategory;

        public EventItemWindow(BrightSkyInterface Interface, Texture2D EventBoardSheet, Texture2D BaitBoardSheet, byte[] ArrayMessage)
        {
            this.Interface = Interface;
            this.EventBoardSheet = EventBoardSheet;
            this.BaitBoardSheet = BaitBoardSheet;
            this.ArrayMessage = ArrayMessage;
            BoardSheet = EventBoardSheet;
            BaitScript = null;
            State = WindowStates.Closed;
            Pack = null;
            SelectedItem = null;
            SelectedCopy = null;
            NextSortCategory = Item.ItemCategories.Food;
        }

        public bool IsOpen
        {
            get
            {
                return State != WindowStates.Closed;
            }
        }

        /// <summary>
        /// InitEventItemSelect: the hand on the first cell, the list at its top. With NewBaitScript it is the fishing board, which refuses
        /// anything but a bait.
        /// </summary>
        public void Open(ItemPack NewPack, DungeonEventScript NewBaitScript)
        {
            Pack = NewPack;
            BaitScript = NewBaitScript;
            BoardSheet = EventBoardSheet;
            if (BaitScript != null)
            {
                BoardSheet = BaitBoardSheet;
            }

            Cursor = 0;
            ScrollRow = 0;
            SelectedItem = null;
            SelectedCopy = null;
            StateTime = 0;
            State = WindowStates.FadeIn;
            ItemMoveY = RowsTop + BoardY - ScrollRow * RowHeight;
            ScrollBarY = ScrollBarTop + BoardY + (int)(ScrollBarTravel * ScrollRow) / GetRowCount();
            CursorPosition = GetCursorTarget();
            VibeTicks = 0;
            BracketPhase = 0;
        }

        /// <summary>
        /// EventItemSelectKey, once a frame: true once the window closes, SelectedItem holding the item given, or null for none.
        /// </summary>
        public bool Update(int Pad, DungeonSounds Sounds)
        {
            if (State == WindowStates.Closed)
            {
                return false;
            }

            bool IsDone = false;
            if (State == WindowStates.Choosing)
            {
                IsDone = UpdateChoosing(Pad, Sounds);
            }
            else if (State == WindowStates.Refused && (Pad & (PadConfirm | PadCancel)) != 0)
            {
                State = WindowStates.Choosing;
                Sounds.Play(DungeonSoundNumbers.MenuRefuse);
            }

            if (State == WindowStates.FadeIn)
            {
                ++StateTime;
                if (StateTime * FadeInStep > BrightSkyInterface.FullIntensity)
                {
                    State = WindowStates.Choosing;
                    StateTime = 0;
                }
            }

            UpdateEases();
            if (IsDone)
            {
                State = WindowStates.Closed;
            }

            return IsDone;
        }

        /// <summary>
        /// The items of the bag in the order of its cells, the empty cells left out (items[] of EventItemSelectDraw).
        /// </summary>
        public List<OwnedItem> GetItems()
        {
            List<OwnedItem> ListItem = new List<OwnedItem>();
            for (int C = 0; C < Pack.Size; ++C)
            {
                if (Pack.ArrayItem[C] != null)
                {
                    ListItem.Add(Pack.ArrayItem[C]);
                }
            }

            return ListItem;
        }

        public void Draw(CustomSpriteBatch g)
        {
            if (State == WindowStates.Closed)
            {
                return;
            }

            int Brightness = DimmedBrightness;
            int Alpha = BrightSkyInterface.FullIntensity;
            if (State == WindowStates.FadeIn)
            {
                Brightness = Math.Max(BrightSkyInterface.FullIntensity - StateTime * DimStep, DimmedBrightness);
                Alpha = Math.Min(StateTime * FadeInStep, BrightSkyInterface.FullIntensity);
            }

            Interface.FillBox(g, 0, 0, BrightSkyInterface.ScreenWidth, BrightSkyInterface.ScreenHeight,
                BrightSkyInterface.GetColor(0, 0, 0, BrightSkyInterface.FullIntensity - Brightness));

            int ClipTop = RowsTop + BoardY;
            int ClipBottom = RowsBottom + BoardY;
            int RowY = (int)ItemMoveY;
            for (int R = 0; R < Pack.Size / Columns; ++R)
            {
                DrawCellRow(g, BoardX + CellsLeft, RowY, ClipTop, ClipBottom, Alpha);
                RowY += RowHeight;
            }

            List<OwnedItem> ListItem = GetItems();
            RowY = (int)ItemMoveY;
            for (int I = 0; I < ListItem.Count && I < MaximumIcons; ++I)
            {
                int IconY = RowY + (I / Columns) * RowHeight + IconTop;
                if (IconY > ClipBottom)
                {
                    break;
                }

                DrawClippedIcon(g, ListItem[I].Definition.IconIndex, BoardX + IconLeft + (I % Columns) * CellWidth, IconY, ClipTop, ClipBottom, Alpha);
            }

            DrawBoard(g, Alpha);

            Vector2 CursorTarget = GetCursorTarget();
            Interface.DrawMenuBrackets(g, CursorTarget.X + BracketShiftX, CursorTarget.Y + BracketShiftY, BracketSize, BracketSize, BracketPhase, Alpha);
            Interface.DrawHand(g, (int)CursorPosition.X, (int)CursorPosition.Y, VibeTicks, BrightSkyInterface.PointingHandU);

            OwnedItem ShownItem = GetItemAtCursor();
            if (ShownItem != null)
            {
                DrawMessage(g, ShownItem.Definition, Alpha);
            }

            if (State == WindowStates.Refused)
            {
                FishingMessages.DrawFramed(g, Interface, FishingMessages.Create(ArrayMessage, RefusalMessage, string.Empty, new int[0]), RefusalX, RefusalY, GaijiFont.MenuStyle, Alpha);
            }
        }

        private bool UpdateChoosing(int Pad, DungeonSounds Sounds)
        {
            int OldCursor = Cursor;
            int CellCount = Pack.Size;
            if ((Pad & PadUp) != 0 && Cursor > Columns - 1)
            {
                Cursor -= Columns;
            }

            if ((Pad & PadDown) != 0 && Cursor < CellCount - Columns)
            {
                Cursor += Columns;
            }

            if ((Pad & PadLeft) != 0 && Cursor > 0)
            {
                --Cursor;
            }

            if ((Pad & PadRight) != 0 && Cursor < CellCount - 1)
            {
                ++Cursor;
            }

            if (Cursor < ScrollRow * Columns)
            {
                --ScrollRow;
            }

            if ((ScrollRow + 2) * Columns - 1 < Cursor)
            {
                ++ScrollRow;
            }

            if (OldCursor != Cursor)
            {
                Sounds.Play(DungeonSoundNumbers.MenuCursor);
            }

            if ((Pad & PadSquare) != 0)
            {
                Pack.SortItems(NextSortCategory);
                int CategoryCount = (int)Item.ItemCategories.Rotten + 1;
                NextSortCategory = (Item.ItemCategories)(((int)NextSortCategory + 1) % CategoryCount);
                Sounds.Play(DungeonSoundNumbers.MenuConfirm);
                return false;
            }

            if ((Pad & PadConfirm) != 0)
            {
                OwnedItem ChosenItem = GetItemAtCursor();
                if (ChosenItem == null)
                {
                    Sounds.Play(DungeonSoundNumbers.MenuRefuse);
                    return false;
                }

                if (BaitScript != null && !BaitScript.IsItemUsedUp(ChosenItem.Definition))
                {
                    State = WindowStates.Refused;
                    Sounds.Play(DungeonSoundNumbers.MenuRefuse);
                    return false;
                }

                SelectedItem = ChosenItem.Definition;
                SelectedCopy = ChosenItem;
                Sounds.Play(DungeonSoundNumbers.MenuConfirm);
                return true;
            }

            if ((Pad & PadCancel) != 0)
            {
                Sounds.Play(DungeonSoundNumbers.MenuRefuse);
                SelectedItem = null;
                SelectedCopy = null;
                return true;
            }

            return false;
        }

        /// <summary>
        /// The list eases a quarter of the way to its row and snaps within 4, the scroll bar a quarter, the hand a quarter.
        /// </summary>
        private void UpdateEases()
        {
            int RowTarget = RowsTop + BoardY - ScrollRow * RowHeight;
            ItemMoveY += (int)(RowTarget - ItemMoveY) >> 2;
            if (Math.Abs(ItemMoveY - RowTarget) < MoveSnap)
            {
                ItemMoveY = RowTarget;
            }

            int BarTarget = (int)((BoardY + ScrollBarTop) + (ScrollBarTravel * ScrollRow) / GetRowCount());
            ScrollBarY += (BarTarget - ScrollBarY) / MoveEase;

            CursorPosition += (GetCursorTarget() - CursorPosition) / CursorEase;
            ++VibeTicks;
            BracketPhase = (BracketPhase + 1) % BrightSkyInterface.BracketCycle;
        }

        private int GetRowCount()
        {
            return Math.Max(Pack.Size / Columns, 1);
        }

        private Vector2 GetCursorTarget()
        {
            return new Vector2(CursorLeft + BoardX + (Cursor % Columns) * CellWidth, CursorTop + BoardY + ((Cursor - ScrollRow * Columns) / Columns) * RowHeight);
        }

        private OwnedItem GetItemAtCursor()
        {
            List<OwnedItem> ListItem = GetItems();
            if (Cursor < ListItem.Count)
            {
                return ListItem[Cursor];
            }

            return null;
        }

        /// <summary>
        /// DrawEventItemBoard: five cells of the board sheet, cut to the rows shown. The game draws them one line lower, which its halved lines hide:
        /// here they start a line sooner, so that nothing shows between the board and them.
        /// </summary>
        private void DrawCellRow(CustomSpriteBatch g, int X, int Y, int ClipTop, int ClipBottom, int Alpha)
        {
            if (BoardSheet == null || Y < ClipTop - (CellSize - 1) || ClipBottom <= Y)
            {
                return;
            }

            int ClipY = Y;
            int ClipV = 0;
            int ClipHeight = CellSize;
            DungeonEntranceMenu.Clip(ref ClipY, ref ClipV, ref ClipHeight, ClipTop, ClipBottom);
            for (int C = 0; C < Columns; ++C)
            {
                Interface.DrawStretchedSprite(g, BoardSheet, new Rectangle(X + C * CellWidth, ClipY, CellSize, ClipHeight + 1), CellU, ClipV, CellSize, ClipHeight,
                    BrightSkyInterface.GetAlpha(Alpha));
            }
        }

        /// <summary>
        /// DrawIconParts with its clip: the icon and its faint shadow, cut to the rows shown.
        /// </summary>
        private void DrawClippedIcon(CustomSpriteBatch g, int IconIndex, int X, int Y, int ClipTop, int ClipBottom, int Alpha)
        {
            if (IconIndex < 0 || Y >= ClipBottom || Y + BrightSkyInterface.IconSize <= ClipTop)
            {
                return;
            }

            int ClipY = Y;
            int ClipV = (IconIndex / BrightSkyInterface.IconsPerRow) * BrightSkyInterface.IconSize;
            int ClipHeight = BrightSkyInterface.IconSize;
            DungeonEntranceMenu.Clip(ref ClipY, ref ClipV, ref ClipHeight, ClipTop, ClipBottom);
            int U = (IconIndex % BrightSkyInterface.IconsPerRow) * BrightSkyInterface.IconSize;
            Interface.DrawSprite(g, Interface.ItemIconSheet, X + 2, ClipY + 1, U, ClipV, BrightSkyInterface.IconSize, ClipHeight,
                BrightSkyInterface.GetColor(0, 0, 0, BrightSkyInterface.IconShadowAlpha * Alpha / BrightSkyInterface.FullIntensity));
            Interface.DrawSprite(g, Interface.ItemIconSheet, X, ClipY, U, ClipV, BrightSkyInterface.IconSize, ClipHeight, BrightSkyInterface.GetAlpha(Alpha));
        }

        /// <summary>
        /// DrawEventAndFishMenuBoard: the board's middle and its two side pieces each side, each a top, a stretched middle and a bottom, then the
        /// scroll bar easing to its row.
        /// </summary>
        private void DrawBoard(CustomSpriteBatch g, int Alpha)
        {
            if (BoardSheet == null)
            {
                return;
            }

            DrawBoardColumn(g, BoardX + 0x1C, 0xD2, 0x1C, 0xD2, Alpha);
            DrawBoardColumn(g, BoardX + 0x1C - SideEdge, SideEdge, 0x14, 6, Alpha);
            DrawBoardColumn(g, BoardX + 8 - SideEdge, 0x14, 0, 0x14, Alpha);
            DrawBoardColumn(g, BoardX + 0xEE, SideEdge, 0xEC, 6, Alpha);
            DrawBoardColumn(g, BoardX + 0xEE + SideEdge, 0x20, 0xF4, 0x20, Alpha);

            float BarHeight = Math.Min(ScrollBarLength / GetRowCount(), ScrollBarTravel);
            Interface.DrawStretchedSprite(g, BoardSheet, new Rectangle(BoardX + ScrollBarLeft + SideEdge, (int)ScrollBarY, ScrollBarWidth, (int)BarHeight), 0, ScrollBarV,
                ScrollBarWidth, ScrollBarSourceHeight, BrightSkyInterface.GetAlpha(Alpha));
        }

        /// <summary>
        /// DrawEventAndFishMenuBoard_Ver.
        /// </summary>
        private void DrawBoardColumn(CustomSpriteBatch g, int X, int Width, int U, int SourceWidth, int Alpha)
        {
            Color BoardColor = BrightSkyInterface.GetAlpha(Alpha);
            int Y = BoardY;
            Interface.DrawStretchedSprite(g, BoardSheet, new Rectangle(X, Y, Width, TopPieceHeight), U, 0, SourceWidth, TopPieceHeight, BoardColor);
            Y += TopPieceHeight;
            Interface.DrawStretchedSprite(g, BoardSheet, new Rectangle(X, Y, Width, ExtraHeight + MiddleStretch), U, MiddlePieceV, SourceWidth, MiddlePieceHeight,
                BoardColor);
            Y += ExtraHeight + MiddleStretch;
            Interface.DrawStretchedSprite(g, BoardSheet, new Rectangle(X, Y, Width, BottomPieceHeight), U, BottomPieceV, SourceWidth, BottomPieceHeight, BoardColor);
        }

        /// <summary>
        /// CommonMenuMes2 at (left + 16, top + 146): the item's quoted name, then its description, whose line breaks are eventuse.bin's too.
        /// </summary>
        private void DrawMessage(CustomSpriteBatch g, Item ShownItem, int Alpha)
        {
            GaijiTextStyle Style = GaijiFont.MenuStyle;
            int X = BoardX + MessageX;
            int Y = BoardY + MessageY;
            Interface.DrawText(g, "\"" + ShownItem.Name + "\"", X, Y, Style, Alpha);
            List<string> ListLine = Interface.GetDescriptionLines(ShownItem.Description, MenuMessages.HelpWidth, Style);
            for (int L = 0; L < ListLine.Count; ++L)
            {
                Interface.DrawText(g, ListLine[L], X, Y + (L + 1) * Style.CharHeight, Style, Alpha);
            }
        }
    }
}
