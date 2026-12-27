using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A town's storage (ShopNoInput from 100: InitChargeShop, ChargeShopKey, ChargeSelectKey, DrawChargeShop): the store's board on the left
    /// (ItemStorage: 60 items, 30 weapons, 30 attachments) and the player's on the right, both on the same page. Triangle sends the thing
    /// under the cursor to the other board's first free cell after a question, its icon flying there; Cross picks a thing up and puts it in
    /// a chosen cell of either board (to the store only if he may part with it). Circle puts a held thing back where it came from, or asks
    /// whether to leave. Square sorts the board the cursor is on. The store never takes the Moon Orb, a kept item, a character's starting
    /// weapon or the weapon he holds, nor any weapon of a character who has lost his starting one.
    /// The keeper says the line of shopman.bin for the shop's state, 2000 + 100 * the storage's number on (2300 for Enga).
    /// </summary>
    public class StorageShop : ShopBoardMenu
    {
        public const int FirstStorageNumber = 100;

        private const int KeeperLineBase = 2000;
        private const int KeeperLinesPerShop = 100;
        private const int StockLine = 0x14;
        private const int PersonalLine = 0x1E;
        private const int TrashLine = 0x28;
        private const int CannotChargeLine = 0x32;
        private const int OverflowLine = 0x37;
        private const int StockFullLine = 0x3A;
        private const int LeaveLine = 0x5A;
        private const int GoodbyeLine = 0x5B;
        private const int PutQuestion = 0x516;
        private const int TakeQuestion = 0x517;
        private const int PersonalPlate = 0x518;
        private const int StockPlate = 0x519;
        private const int TrashHelp = 1000;
        private const int StockIconX = 0x4A;
        private const int StockRestY = 0x8A;
        private const int StockFlyX = 0x3E;
        private const int StockFlyY = 0x90;
        private const int PutStartX = 0x156;
        private const int TakeStartX = 0x34;
        private const int FlyStartY = 0x94;
        private const int PlateX = 0xB4;
        private const int PlateY = ScreenHeight - 0x5E;
        private const int DigitHeight = 12;

        /// <summary>
        /// The storage keepers (ShopPersonReadStart, kind 0): commenu/shopchara/name.pac, its model's place (x, y, scale) and turn.
        /// </summary>
        private static readonly string[] ArrayKeeperName = { "p13a", "p31a", "p39a", "p54a", "p74a", "c03a" };
        private static readonly float[] ArrayKeeperPlace = { -7.84f, -15.5f, 0.9f, -7.3f, -9.555f, 0.25f, -7.04f, -21.21f, 1f, -7.56f, -18.967f, 1f,
            -7f, -14f, 1f, -7.3359f, -15.818726f, 0.95f };
        private static readonly float[] ArrayKeeperTurn = { 0.005f, 0.26413f, 0f, 0.05f, 0.249446f, 0f, -0.033f, 0.2382f, 0f, 0f, 0f, 0f, 0f, 0f, 0f,
            0f, 0f, 0f };

        private ItemStorage Storage;
        private int StockTopRow;
        private float StockY;

        /// <summary>
        /// Where the held thing came from: the store (EMPTY) or the player's board (SHOP_GOOD), its page and cell, for Circle.
        /// </summary>
        private bool IsHeldFromStock;
        private int HeldFromPage;
        private int HeldFromCell;

        public StorageShop(BrightSkyInterface Interface, Random Randomizer)
            : base(Interface, Randomizer, 0x84, 0x8A, 0x169, 0x118, 0x12C, 0x90, 0x90)
        {
            Storage = null;
            StockTopRow = 0;
            StockY = StockRestY;
            IsHeldFromStock = false;
            HeldFromPage = PageItems;
            HeldFromCell = NoCell;
        }

        private static int GetKeeperIndex(int ShopNumber)
        {
            int Index = ShopNumber - FirstStorageNumber;
            if (Index < 0 || Index >= ArrayKeeperName.Length)
            {
                return 0;
            }

            return Index;
        }

        /// <summary>
        /// The keeper's pack for a storage number (100 to 105).
        /// </summary>
        public static string GetKeeperPackPath(int ShopNumber)
        {
            return KeeperFolder + ArrayKeeperName[GetKeeperIndex(ShopNumber)] + KeeperExtension;
        }

        /// <summary>
        /// InitChargeShop: the cursor on the player's first cell, the store's board at its first row, the keeper at its place.
        /// </summary>
        public void Open(int ShopNumber, ItemStorage Storage, ItemPack Pack, WeaponStock[] ArrayStock, OwnedWeapon[] ArrayEquipped, bool[] ArrayJoined,
            Weapon[] ArrayDefaultWeapon, Weapon[] ArrayRepairedDefault, DungeonPlayer Player, byte[] ArrayMenuMessage, byte[] ArrayKeeperMessage,
            DungeonEventCharacter KeeperCharacter)
        {
            this.Storage = Storage;
            StockTopRow = 0;
            StockY = StockRestY;
            int Keeper3 = GetKeeperIndex(ShopNumber) * 3;
            OpenMenu(ShopNumber - FirstStorageNumber, Pack, ArrayStock, ArrayEquipped, ArrayJoined, ArrayDefaultWeapon, ArrayRepairedDefault, Player,
                ArrayMenuMessage, ArrayKeeperMessage, KeeperCharacter, new Vector3(ArrayKeeperPlace[Keeper3], ArrayKeeperPlace[Keeper3 + 1], 1f),
                new Vector3(ArrayKeeperTurn[Keeper3], ArrayKeeperTurn[Keeper3 + 1], ArrayKeeperTurn[Keeper3 + 2]), ArrayKeeperPlace[Keeper3 + 2]);
            Side = Sides.Personal;
        }

        #region Keys

        /// <summary>
        /// ChargeShopKey's talk modes, then the keys in mode NONE.
        /// </summary>
        protected override void UpdateTalk(int PadBits)
        {
            bool IsCross = (PadBits & PadCross) != 0;
            bool IsCircle = (PadBits & PadCircle) != 0;
            bool IsTriangle = (PadBits & PadTriangle) != 0;
            bool IsArrow = (PadBits & (PadUp | PadDown | PadLeft | PadRight)) != 0;
            switch (TalkMode)
            {
                case TalkModes.Greeting:
                    Keeper.Window.IsPageArrowShown = true;
                    if (PadBits != 0)
                    {
                        TalkMode = TalkModes.None;
                        SoundToPlay = DungeonSoundNumbers.MenuRefuse;
                        Keeper.Window.IsPageArrowShown = false;
                    }
                    return;

                case TalkModes.StockFull:
                case TalkModes.CannotCharge:
                case TalkModes.InventoryOverflow:
                    Keeper.Window.IsPageArrowShown = true;
                    if (IsCross || IsCircle || (TalkMode == TalkModes.StockFull && IsArrow))
                    {
                        SetTalk(TalkModes.None, false);
                        SoundToPlay = DungeonSoundNumbers.MenuRefuse;
                        Keeper.Window.IsPageArrowShown = false;
                    }
                    return;

                case TalkModes.PutPrompt:
                    if (IsCircle)
                    {
                        TalkMode = TalkModes.None;
                        SoundToPlay = DungeonSoundNumbers.MenuRefuse;
                    }
                    else if (IsTriangle || IsCross)
                    {
                        Deposit();
                        SetTalk(TalkModes.None, false);
                        SoundToPlay = DungeonSoundNumbers.MenuConfirm;
                    }
                    return;

                case TalkModes.TakePrompt:
                    if (IsTriangle || IsCross)
                    {
                        TakeOut();
                        SetTalk(TalkModes.None, false);
                        SoundToPlay = DungeonSoundNumbers.MenuConfirm;
                    }
                    else if (IsCircle)
                    {
                        TalkMode = TalkModes.None;
                        SoundToPlay = DungeonSoundNumbers.MenuRefuse;
                    }
                    return;

                case TalkModes.Goodbye:
                    Keeper.Window.IsPageArrowShown = true;
                    if (IsCross || IsCircle)
                    {
                        TalkMode = TalkModes.FadeOut;
                        StepCount = 0;
                        Keeper.Window.IsPageArrowShown = false;
                        SoundToPlay = DungeonSoundNumbers.MenuConfirm;
                    }
                    return;

                case TalkModes.LeavePrompt:
                    if (IsCross)
                    {
                        SetTalk(TalkModes.None, false);
                        SoundToPlay = DungeonSoundNumbers.MenuConfirm;
                    }
                    else if (IsCircle)
                    {
                        SetTalk(TalkModes.Goodbye, true);
                        SoundToPlay = DungeonSoundNumbers.MenuRefuse;
                        Keeper.Window.IsPageArrowShown = false;
                    }
                    return;
            }

            if (TalkMode == TalkModes.None)
            {
                UpdateBrowsing(PadBits);
            }
        }

        /// <summary>
        /// NONE: the side's keys, then Circle on either side.
        /// </summary>
        private void UpdateBrowsing(int PadBits)
        {
            if (Side == Sides.Stock)
            {
                UpdateStock(PadBits);
            }
            else
            {
                UpdatePersonal(PadBits);
            }

            if ((PadBits & PadCircle) != 0)
            {
                PressCircle();
            }
        }

        /// <summary>
        /// ChargeSelectKey: the store's board's arrows, its page keys while nothing is held, Cross, Triangle and Square.
        /// </summary>
        private void UpdateStock(int PadBits)
        {
            if (Held == null && UpdatePageKeys(PadBits))
            {
                LimitStockCursor();
            }

            int Count = ItemStorage.GetCapacity(Page);
            if ((PadBits & PadUp) != 0)
            {
                if (Cursor >= ColumnCount)
                {
                    Cursor -= ColumnCount;
                }

                if (Cursor / ColumnCount < StockTopRow)
                {
                    --StockTopRow;
                }
            }
            else if ((PadBits & PadDown) != 0)
            {
                if (Cursor < Count - ColumnCount)
                {
                    Cursor += ColumnCount;
                }

                if (StockTopRow + VisibleRowCount - 1 < Cursor / ColumnCount)
                {
                    ++StockTopRow;
                }
            }
            else if ((PadBits & PadLeft) != 0)
            {
                if (Cursor % ColumnCount != 0)
                {
                    --Cursor;
                }
            }
            else if ((PadBits & PadRight) != 0)
            {
                if (Cursor % ColumnCount == ColumnCount - 1)
                {
                    Side = Sides.Personal;
                    IsTrashSelected = false;
                    Cursor = (PersonalTopRow + (Cursor / ColumnCount - StockTopRow)) * ColumnCount;
                    LimitPersonalCursor();
                    return;
                }

                ++Cursor;
            }

            if ((PadBits & PadCross) != 0)
            {
                PressStockCross();
            }
            else if ((PadBits & PadTriangle) != 0)
            {
                RequestTakeOut();
            }
            else if ((PadBits & PadSquare) != 0)
            {
                Storage.Sort(Page);
                SoundToPlay = DungeonSoundNumbers.MenuConfirm;
            }
        }

        /// <summary>
        /// ChargeShopLimmitCheck: after a page change the store's cursor stays within the page's cells and its rows within the page.
        /// </summary>
        private void LimitStockCursor()
        {
            int Count = ItemStorage.GetCapacity(Page);
            int LastTop = Math.Max(Count / ColumnCount - VisibleRowCount, 0);
            if (Side == Sides.Stock && Cursor > Count - 1)
            {
                while (Cursor >= Count)
                {
                    Cursor -= ColumnCount;
                }

                StockTopRow = Math.Max(Cursor / ColumnCount - (VisibleRowCount - 1), 0);
                StockY = StockRestY - StockTopRow * CellSize;
                return;
            }

            if (LastTop < StockTopRow)
            {
                StockTopRow = LastTop;
                StockY = StockRestY - StockTopRow * CellSize;
            }
        }

        /// <summary>
        /// Cross on the store's board: the held thing and the cell trade places, so a thing is stored or taken out in the cell chosen; one
        /// of the player's things only if he may part with it, and only on its own page.
        /// </summary>
        private void PressStockCross()
        {
            if (Held != null && !IsEnableCharge(Held))
            {
                SoundToPlay = DungeonSoundNumbers.MenuRefuse;
                SetTalk(TalkModes.CannotCharge, true);
                return;
            }

            if (Held != null && Held.Page != Page)
            {
                return;
            }

            ShopGoods Cell = Storage.GetCell(Page, Cursor);
            if (Held == null && Cell == null)
            {
                SoundToPlay = DungeonSoundNumbers.MenuRefuse;
                return;
            }

            Storage.SetCell(Page, Cursor, Held);
            Held = Cell;
            HeldState = EmptyState;
            if (Held != null)
            {
                IsHeldFromStock = true;
                HeldFromPage = Page;
                HeldFromCell = Cursor;
            }

            SoundToPlay = DungeonSoundNumbers.MenuConfirm;
        }

        /// <summary>
        /// Triangle on the store's board: the thing under the cursor asked to come out, if the player has room for it.
        /// </summary>
        private void RequestTakeOut()
        {
            if (Held != null)
            {
                SoundToPlay = DungeonSoundNumbers.MenuRefuse;
                return;
            }

            ShopGoods Target = Storage.GetCell(Page, Cursor);
            if (Target == null)
            {
                SetTalk(TalkModes.None, false);
                SoundToPlay = DungeonSoundNumbers.MenuRefuse;
                return;
            }

            int Used = GetCarriedCount(Target);
            if (FlyingGoods != null)
            {
                ++Used;
            }

            if (Used >= GetCapacity(Target) || GetBoardSpace(Target) == NoCell)
            {
                SetTalk(TalkModes.InventoryOverflow, true);
                SoundToPlay = DungeonSoundNumbers.MenuRefuse;
                return;
            }

            TalkMode = TalkModes.TakePrompt;
            SoundToPlay = DungeonSoundNumbers.MenuConfirm;
        }

        /// <summary>
        /// The player's board in NONE: its page keys while nothing is held, its arrows, then Cross (trash or cell), Square or Triangle.
        /// </summary>
        private void UpdatePersonal(int PadBits)
        {
            if (Held == null && UpdatePageKeys(PadBits))
            {
                LimitStockCursor();
            }

            if (MovePersonalCursor(PadBits))
            {
                Side = Sides.Stock;
                Cursor = (StockTopRow + (Cursor / ColumnCount - PersonalTopRow)) * ColumnCount + ColumnCount - 1;
                LimitStockCursor();
                return;
            }

            if ((PadBits & PadCross) != 0)
            {
                if (IsTrashSelected)
                {
                    PressTrash(true);
                }
                else
                {
                    PressPersonalCross();
                }
            }
            else if ((PadBits & PadSquare) != 0)
            {
                SortPersonalPage();
            }
            else if ((PadBits & PadTriangle) != 0)
            {
                RequestDeposit();
            }
        }

        /// <summary>
        /// Cross on a cell of the player's board: the held thing and the cell trade places (PersonalBoardItemGetorSwap).
        /// </summary>
        private void PressPersonalCross()
        {
            ShopGoods Cell = GetCell(Page, Cursor);
            if ((Held == null && Cell == null) || !CanDropInPersonalCell(Cursor))
            {
                SoundToPlay = DungeonSoundNumbers.MenuRefuse;
                return;
            }

            SetCell(Page, Cursor, Held);
            Held = Cell;
            HeldState = ShopGoodState;
            if (Held == null)
            {
                HeldState = EmptyState;
            }
            else
            {
                IsHeldFromStock = false;
                HeldFromPage = Page;
                HeldFromCell = Cursor;
            }

            SoundToPlay = DungeonSoundNumbers.MenuConfirm;
        }

        /// <summary>
        /// Triangle on the player's board: the thing under the cursor asked to go into the store, if he may part with it and the store has
        /// room.
        /// </summary>
        private void RequestDeposit()
        {
            if (IsTrashSelected || Held != null)
            {
                SoundToPlay = DungeonSoundNumbers.MenuRefuse;
                return;
            }

            ShopGoods Target = GetCell(Page, Cursor);
            bool IsEnabled = true;
            if (Target != null && Target.Kind == ShopGoods.GoodsKinds.Weapon && (IsDefaultWeapon(Target.Weapon.Definition) || IsEquipped(Target)))
            {
                SetTalk(TalkModes.CannotCharge, true);
                IsEnabled = false;
            }

            if (IsEnabled && Target != null && !IsEnableCharge(Target))
            {
                SetTalk(TalkModes.CannotCharge, true);
                IsEnabled = false;
            }

            if (GetStockSpace(Page) == NoCell)
            {
                IsEnabled = false;
                SetTalk(TalkModes.StockFull, true);
            }

            if (Target == null)
            {
                SetTalk(TalkModes.None, false);
                IsEnabled = false;
            }

            if (IsEnabled)
            {
                TalkMode = TalkModes.PutPrompt;
                SoundToPlay = DungeonSoundNumbers.MenuConfirm;
            }
            else
            {
                SoundToPlay = DungeonSoundNumbers.MenuRefuse;
            }
        }

        /// <summary>
        /// The store's first free cell of a page, past the one a flying icon will take.
        /// </summary>
        private int GetStockSpace(int ActivePage)
        {
            int Skipped = NoCell;
            if (FlyingGoods != null && IsFlyingToStock && FlyingGoods.Page == ActivePage)
            {
                Skipped = FlyingCell;
            }

            return Storage.GetFirstSpace(ActivePage, Skipped);
        }

        /// <summary>
        /// Circle in NONE: with nothing held the shop asks whether to leave; a held thing goes back to the cell it came from (swapping with
        /// what is there now, on the store's board).
        /// </summary>
        private void PressCircle()
        {
            SoundToPlay = DungeonSoundNumbers.MenuRefuse;
            if (Held == null)
            {
                SetTalk(TalkModes.LeavePrompt, true);
                return;
            }

            if (IsHeldFromStock)
            {
                ShopGoods There = Storage.GetCell(HeldFromPage, HeldFromCell);
                Storage.SetCell(HeldFromPage, HeldFromCell, Held);
                Held = There;
                if (Held == null)
                {
                    HeldState = EmptyState;
                }

                return;
            }

            if (GetCell(HeldFromPage, HeldFromCell) == null && HeldFromPage == Held.Page)
            {
                SetCell(HeldFromPage, HeldFromCell, Held);
                Held = null;
                HeldState = EmptyState;
                return;
            }

            ReturnHeldToFreeCell();
        }

        /// <summary>
        /// The deposit (PUT prompt): the thing leaves the player's cell and flies to the store's first free cell of its page.
        /// </summary>
        private void Deposit()
        {
            LandFlyingGoods();
            ShopGoods Target = GetCell(Page, Cursor);
            int Space = GetStockSpace(Page);
            if (Target == null || Space == NoCell)
            {
                return;
            }

            SetCell(Page, Cursor, null);
            Vector2 Start = new Vector2((Cursor % ColumnCount) * CellSize + PutStartX, (Cursor / ColumnCount - PersonalTopRow) * CellSize + FlyStartY);
            StartFlying(Target, Space, Start, true, StockTopRow);
        }

        /// <summary>
        /// The take-out (TAKE prompt): the thing leaves the store's cell and flies to the player's first free cell of its page.
        /// </summary>
        private void TakeOut()
        {
            LandFlyingGoods();
            ShopGoods Target = Storage.GetCell(Page, Cursor);
            if (Target == null)
            {
                return;
            }

            int Space = GetBoardSpace(Target);
            if (Space == NoCell)
            {
                return;
            }

            Storage.SetCell(Page, Cursor, null);
            Vector2 Start = new Vector2((Cursor % ColumnCount) * CellSize + TakeStartX, (Cursor / ColumnCount - StockTopRow) * CellSize + FlyStartY);
            StartFlying(Target, Space, Start, false, PersonalTopRow);
        }

        protected override Vector2 GetFlyTarget()
        {
            if (!IsFlyingToStock)
            {
                return base.GetFlyTarget();
            }

            int Icon = FlyingCell - StockTopRow * ColumnCount;
            return new Vector2((Icon % ColumnCount) * CellSize + StockFlyX, (Icon / ColumnCount) * CellSize + StockFlyY);
        }

        protected override void LandFlyingGoods()
        {
            if (FlyingGoods != null && IsFlyingToStock)
            {
                Storage.SetCell(FlyingGoods.Page, FlyingCell, FlyingGoods);
                FlyingGoods = null;
                FlyingCell = NoCell;
                return;
            }

            base.LandFlyingGoods();
        }

        protected override void StepBoards()
        {
            StockY += (StockRestY - StockTopRow * CellSize - StockY) / 4f;
            base.StepBoards();
        }

        /// <summary>
        /// A thing still held as the shop fades out goes back where it came from.
        /// </summary>
        protected override void PutHeldBack()
        {
            if (Held != null)
            {
                PressCircle();
            }
        }

        protected override void OnFadedOut()
        {
            LandFlyingGoods();
            if (Held != null)
            {
                PressCircle();
            }
        }

        public override int GetKeeperLine()
        {
            int Offset = 0;
            switch (TalkMode)
            {
                case TalkModes.None:
                    if (Side == Sides.Stock)
                    {
                        Offset = StockLine;
                    }
                    else if (IsTrashSelected)
                    {
                        Offset = TrashLine;
                    }
                    else
                    {
                        Offset = PersonalLine;
                    }
                    break;

                case TalkModes.CannotCharge:
                    Offset = CannotChargeLine;
                    break;

                case TalkModes.InventoryOverflow:
                    Offset = OverflowLine;
                    break;

                case TalkModes.StockFull:
                    Offset = StockFullLine;
                    break;

                case TalkModes.LeavePrompt:
                    Offset = LeaveLine;
                    break;

                case TalkModes.Goodbye:
                case TalkModes.FadeOut:
                    Offset = GoodbyeLine;
                    break;
            }

            return KeeperLineBase + KeeperLinesPerShop * ShopNumber + Offset;
        }

        #endregion

        #region Drawing

        /// <summary>
        /// DrawChargeShop's boards: the store's board, the arrows while nothing is held, the cursor (not while leaving), the sign and the
        /// flying icon.
        /// </summary>
        protected override void DrawBoards(CustomSpriteBatch g)
        {
            DrawStockBoard(g);
            if (Held == null)
            {
                DrawPageArrows(g);
            }

            if (TalkMode != TalkModes.Goodbye && TalkMode != TalkModes.LeavePrompt)
            {
                bool IsOverGoods = (Side == Sides.Stock && Storage.GetCell(Page, Cursor) != null)
                    || (Side == Sides.Personal && !IsTrashSelected && GetCell(Page, Cursor) != null);
                DrawCellCursor(g, IsOverGoods, StockTopRow);
            }

            Interface.DrawSprite(g, Interface.ShopBoardSheet, 0x4C, 0x2A, 0x14, 0x78, 0xC8, 0x28);
            DrawFlyingGoods(g);
        }

        /// <summary>
        /// ChargeShopBoardDraw: the store's cells and things, its tabs (no label), frame, scroll bar and its count over its capacity.
        /// </summary>
        private void DrawStockBoard(CustomSpriteBatch g)
        {
            int Count = ItemStorage.GetCapacity(Page);
            DrawCells(g, Interface.ShopBoardSheet, Count, StockCellX, StockY, false);
            for (int C = 0; C < Count; ++C)
            {
                ShopGoods Goods = Storage.GetCell(Page, C);
                if (Goods != null)
                {
                    DrawGoodsClipped(g, Goods, StockIconX + (C % ColumnCount) * CellSize, (int)StockY + 6 + (C / ColumnCount) * CellSize);
                }
            }

            DrawTabs(g, Interface.ShopBoardSheet, StockX, false);
            DrawFrame(g, Interface.ShopBoardSheet, StockX);
            DrawScrollBar(g, Interface.ShopBoardSheet, StockX, Count, StockTopRow);
            Interface.DrawStretchedSprite(g, Interface.ShopBoardSheet, new Rectangle(StockX + 0xD2, BoardTop - 0x28 + 1, 0x30, 0x2F), 0x100, 0x90, 0x30, 0x30,
                Color.White);
            Interface.DrawNumber(g, Interface.ShopBoardSheet, Count, StockX + 0xF7, BoardTop - 0xE, 0x90, 0xDC, 12, DigitHeight + 1, 1, Color.White);
            Interface.DrawNumber(g, Interface.ShopBoardSheet, Storage.GetCount(Page), StockX + 0xF2, BoardTop - 0x22, 0x90, 0xDC, 12, DigitHeight + 1, 1,
                Color.White);
        }

        /// <summary>
        /// Over the keeper: the board's plate while nothing is held, and the deposit or take-out question.
        /// </summary>
        protected override void DrawOverKeeper(CustomSpriteBatch g)
        {
            if (Held == null)
            {
                int Plate = StockPlate;
                if (Side == Sides.Personal)
                {
                    Plate = PersonalPlate;
                }

                DrawMenuWindow(g, Plate, PlateX, PlateY, PlateRows);
            }

            if (TalkMode == TalkModes.PutPrompt)
            {
                DrawMenuWindow(g, PutQuestion, 0x96, 0xBE, QuestionRows);
            }
            else if (TalkMode == TalkModes.TakePrompt)
            {
                DrawMenuWindow(g, TakeQuestion, 0x14A, 0xBE, QuestionRows);
            }
        }

        protected override int GetHelpMessage()
        {
            if (Side == Sides.Personal && IsTrashSelected && Held == null && GetCell(Page, Cursor) == null)
            {
                return TrashHelp;
            }

            return 0;
        }

        protected override ShopGoods GetShownGoods()
        {
            ShopGoods Shown = null;
            if (Side == Sides.Stock)
            {
                Shown = Storage.GetCell(Page, Cursor);
            }
            else
            {
                Shown = GetCell(Page, Cursor);
            }

            if (Shown == null)
            {
                return Held;
            }

            return Shown;
        }

        #endregion
    }
}
