using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A town's item shop (ShopNoInput below 100: InitItemShop2, ItemShopKey2, ItemShopDraw2). The shop's board on the left holds its goods,
    /// one to a cell, 20 from its list and 10 free cells. Cross picks a thing up and puts it down: goods put on the player's board are marked
    /// to buy, his own things put on the shop's board are marked to sell, and the check button settles all of it at once (CheckBuyItemFunc2,
    /// IncludeBuyItem2), after which the shop's board is filled again from its list, so its goods never run out. Triangle buys or sells one
    /// thing at once after a question. Circle puts a held thing back, then goes to the check button, then asks whether to leave. Square sorts
    /// the page. What cannot be sold: the Moon Orb and every item the game keeps (kind 0x10: keys, cakes, the Fishing Rod...), a character's
    /// starting weapon, the weapon he holds, and any weapon of a character who no longer has his starting one.
    /// The keeper says the line of shopman.bin for the shop's state, 4000 + 100 * the shop's number on. Money is kept within 0 to 65535.
    /// </summary>
    public class ItemShop : ShopBoardMenu
    {
        public const int StockCellCount = 30;
        public const int GoodsListCount = 20;

        private const int KeeperLineBase = 4000;
        private const int KeeperLinesPerShop = 100;
        private const int StockLine = 20;
        private const int PersonalLine = 30;
        private const int TrashLine = 40;
        private const int NothingMarkedLine = 51;
        private const int NotEnoughMoneyLine = 52;
        private const int WeaponEquippedLine = 53;
        private const int CannotSellLine = 54;
        private const int NoSpaceLine = 55;
        private const int TooMuchMoneyLine = 56;
        private const int CheckButtonLine = 60;
        private const int DealPendingLine = 65;
        private const int ConfirmDealLine = 72;
        private const int DealDoneLine = 75;
        private const int LeaveLine = 90;
        private const int GoodbyeLine = 91;
        private const int CheckButtonHelp = 0x4B3;
        private const int BuyQuestion = 0x4B4;
        private const int SellQuestion = 0x4B5;
        private const int FirstSidePlate = 0x4B6;
        private const int StockIconX = 0x48;
        private const int StockRestY = 0x7E;
        private const int FlyStartX = 0x34;
        private const int FlyStartY = 0x94;
        private const int SidePlateX = 0xB4;
        private const int SidePlateY = ScreenHeight - 0x58;

        /// <summary>
        /// The item shops' keepers (ShopPersonReadStart, kind 1): commenu/shopchara/name.pac, its model's place (x, y, scale) and turn.
        /// </summary>
        private static readonly string[] ArrayKeeperName = { "p02a", "p32a", "p35a", "p36a", "p36a", "p36a", "p36a", "p37a", "p49a", "p55a", "p75a",
            "c03a", "p41a", "p02a", "p32a", "p38a", "c03a", "c03a" };
        private static readonly float[] ArrayKeeperPlace = { -7.01f, -17f, 0.9f, -7.21f, -7.8f, 0.5f, -7.46f, -19.6f, 1f, -8.0665f, -18.923f, 1f,
            -8.0665f, -18.923f, 1f, -8.0665f, -18.923f, 1f, -8.0665f, -18.923f, 1f, -7f, -20.5f, 1f, -7.5378f, -15.362f, 0.8f, -7f, -19f, 0.8f,
            -7f, -15f, 1f, -7f, -17f, 1f, -7.6f, -18.7f, 0.8f, -7.01f, -17.2f, 0.9f, -7.21f, -7.8f, 0.5f, -7.5378f, -18.5f, 0.8f, -7f, -17f, 1f,
            -7f, -17f, 1f };
        private static readonly float[] ArrayKeeperTurn = { -0.177612f, 0.23744f, 0f, -0.177612f, 0.23744f, 0f, -0.026733f, 0.251785f, 0f,
            -0.070679f, 0.271298f, -0.02832f, -0.050537f, 0.255213f, 0f, -0.026733f, 0.251785f, 0f, -0.026733f, 0.251785f, 0f,
            -0.026733f, 0.251785f, 0f, -0.026733f, 0.251785f, 0f, -0.026733f, 0.251785f, 0f, -0.026733f, 0.251785f, 0f,
            -0.026733f, 0.251785f, 0f, -0.026733f, 0.251785f, 0f, -0.026733f, 0.251785f, 0f, -0.026733f, 0.251785f, 0f,
            -0.026733f, 0.251785f, 0f, -0.026733f, 0.251785f, 0f, 0f, 0f, 0f };

        private readonly ShopGoods[] ArrayShopCell;
        private readonly bool[] ArrayShopPlayerItem;

        /// <summary>
        /// The goods put on the player's boards and not paid for yet (SHOP_GOOD cells of ItemBoardInfo, WeaponBoardInfo, AttachBoardInfo).
        /// </summary>
        private readonly HashSet<object> SetMarked;
        private readonly List<ShopGoods> ListListedGoods;
        private int StockTopRow;
        private float StockY;

        public ItemShop(BrightSkyInterface Interface, Random Randomizer)
            : base(Interface, Randomizer, 0x78, 0x7F, 0x16A, 0x10C, 0x120, 0x84, 0x86)
        {
            ArrayShopCell = new ShopGoods[StockCellCount];
            ArrayShopPlayerItem = new bool[StockCellCount];
            SetMarked = new HashSet<object>();
            ListListedGoods = new List<ShopGoods>();
            StockTopRow = 0;
            StockY = StockRestY;
        }

        /// <summary>
        /// The keeper's pack for a shop number (commenu/shopchara/name.pac).
        /// </summary>
        public static string GetKeeperPackPath(int ShopNumber)
        {
            return KeeperFolder + ArrayKeeperName[Math.Min(Math.Max(ShopNumber, 0), ArrayKeeperName.Length - 1)] + KeeperExtension;
        }

        /// <summary>
        /// ShopNoInput and InitItemShop2: the shop's goods from its list, the player's boards on his things, the cursor on the first good,
        /// and the keeper at its place.
        /// </summary>
        public void Open(int ShopNumber, DungeonShop Shop, ItemPack Pack, WeaponStock[] ArrayStock, OwnedWeapon[] ArrayEquipped, bool[] ArrayJoined,
            Weapon[] ArrayDefaultWeapon, Weapon[] ArrayRepairedDefault, DungeonPlayer Player, byte[] ArrayMenuMessage, byte[] ArrayKeeperMessage,
            DungeonEventCharacter KeeperCharacter)
        {
            this.ArrayDefaultWeapon = ArrayDefaultWeapon;
            this.ArrayRepairedDefault = ArrayRepairedDefault;
            ListListedGoods.Clear();
            if (Shop != null)
            {
                foreach (DungeonBoxItem ActiveGoods in Shop.ListGoods)
                {
                    ListListedGoods.Add(CreateListedGoods(ActiveGoods));
                }
            }

            SetMarked.Clear();
            Restock();
            StockTopRow = 0;
            StockY = StockRestY;
            int Shop3 = Math.Min(Math.Max(ShopNumber, 0), ArrayKeeperName.Length - 1) * 3;
            OpenMenu(ShopNumber, Pack, ArrayStock, ArrayEquipped, ArrayJoined, ArrayDefaultWeapon, ArrayRepairedDefault, Player, ArrayMenuMessage,
                ArrayKeeperMessage, KeeperCharacter, new Vector3(ArrayKeeperPlace[Shop3], ArrayKeeperPlace[Shop3 + 1], 1f),
                new Vector3(ArrayKeeperTurn[Shop3], ArrayKeeperTurn[Shop3 + 1], ArrayKeeperTurn[Shop3 + 2]), ArrayKeeperPlace[Shop3 + 2]);
            Side = Sides.Stock;
        }

        /// <summary>
        /// ItemShopGoodInitialize's goods: a new copy of each listed thing, an item at its fresh volume, a weapon at its base, an attachment.
        /// </summary>
        private ShopGoods CreateListedGoods(DungeonBoxItem ListedGoods)
        {
            if (ListedGoods.Kind == DungeonBoxItem.BoxItemKinds.Weapon)
            {
                return new ShopGoods(new OwnedWeapon(new Weapon(ListedGoods.Path), false));
            }

            if (ListedGoods.Kind == DungeonBoxItem.BoxItemKinds.Attachment)
            {
                return new ShopGoods(new Attachment(ListedGoods.Path));
            }

            return new ShopGoods(OwnedItem.CreateFresh(new Item(ListedGoods.Path), Randomizer));
        }

        /// <summary>
        /// ItemShopGoodInitialize: the shop's board holds its list again, new copies, the ten last cells empty.
        /// </summary>
        private void Restock()
        {
            for (int C = 0; C < StockCellCount; ++C)
            {
                ArrayShopCell[C] = null;
                ArrayShopPlayerItem[C] = false;
            }

            for (int G = 0; G < ListListedGoods.Count && G < GoodsListCount; ++G)
            {
                ArrayShopCell[G] = CopyGoods(ListListedGoods[G]);
            }
        }

        /// <summary>
        /// A new copy of goods: an item at a fresh volume, a weapon at its base that may be Durable or Fragile, an attachment.
        /// </summary>
        private ShopGoods CopyGoods(ShopGoods Goods)
        {
            if (Goods.Kind == ShopGoods.GoodsKinds.Item)
            {
                return new ShopGoods(OwnedItem.CreateFresh(Goods.Item.Definition, Randomizer));
            }

            if (Goods.Kind == ShopGoods.GoodsKinds.Weapon)
            {
                return new ShopGoods(OwnedWeapon.CreateFresh(Goods.Weapon.Definition, IsDefaultWeapon(Goods.Weapon.Definition), Randomizer));
            }

            return new ShopGoods(new Attachment(Goods.Attachment.RelativePath));
        }

        #region Marks

        /// <summary>
        /// A cell's state: goods not paid for, the player's own thing, or empty.
        /// </summary>
        private int GetCellState(int ActivePage, int Cell)
        {
            ShopGoods Goods = GetCell(ActivePage, Cell);
            if (Goods == null)
            {
                return EmptyState;
            }

            if (SetMarked.Contains(Goods.Owned))
            {
                return ShopGoodState;
            }

            return PlayerItemState;
        }

        /// <summary>
        /// Why a thing of the player's may not be sold: the weapon he holds, or what IsEnableCharge refuses and his starting weapon.
        /// </summary>
        private TalkModes GetSellRefusal(ShopGoods Goods)
        {
            if (Goods.Kind == ShopGoods.GoodsKinds.Weapon && IsEquipped(Goods))
            {
                return TalkModes.WeaponEquipped;
            }

            if (!IsEnableCharge(Goods) || (Goods.Kind == ShopGoods.GoodsKinds.Weapon && IsDefaultWeapon(Goods.Weapon.Definition)))
            {
                return TalkModes.CannotSell;
            }

            return TalkModes.None;
        }

        /// <summary>
        /// BuyMoneyCheck2: what the marked goods cost.
        /// </summary>
        public int GetBuyTotal()
        {
            int Total = 0;
            for (int P = PageItems; P <= PageAttachments; ++P)
            {
                int CellCount = GetCellCount(P);
                for (int C = 0; C < CellCount; ++C)
                {
                    ShopGoods Goods = GetCell(P, C);
                    if (Goods != null && SetMarked.Contains(Goods.Owned))
                    {
                        Total += Goods.GetPrice(false);
                    }
                }
            }

            return Total;
        }

        /// <summary>
        /// SellMoneyCheck2: what the player's things put on the shop's board fetch.
        /// </summary>
        public int GetSellTotal()
        {
            int Total = 0;
            for (int C = 0; C < StockCellCount; ++C)
            {
                if (ArrayShopCell[C] != null && ArrayShopPlayerItem[C])
                {
                    Total += ArrayShopCell[C].GetPrice(true);
                }
            }

            return Total;
        }

        /// <summary>
        /// CheckBuyItemFunc2: 1 with nothing marked, 2 with things to sell, 4 with goods to buy, 8 when the bought items would not fit.
        /// </summary>
        private int GetDealFlags()
        {
            int Flags = 1;
            for (int C = 0; C < StockCellCount; ++C)
            {
                if (ArrayShopCell[C] != null && ArrayShopPlayerItem[C])
                {
                    Flags |= 2;
                }
            }

            if (SetMarked.Count > 0)
            {
                Flags |= 4;
            }

            if ((Flags & 4) != 0 && Pack.HeldCount > Pack.Size)
            {
                Flags = 8;
            }

            return Flags;
        }

        #endregion

        #region Keys

        /// <summary>
        /// ItemShopKey2's talk modes, then the shopping keys in mode NONE.
        /// </summary>
        protected override void UpdateTalk(int PadBits)
        {
            bool IsCross = (PadBits & PadCross) != 0;
            bool IsCircle = (PadBits & PadCircle) != 0;
            bool IsTriangle = (PadBits & PadTriangle) != 0;
            switch (TalkMode)
            {
                case TalkModes.Greeting:
                    if (IsCross || IsCircle || (PadBits & (PadUp | PadDown | PadLeft | PadRight)) != 0)
                    {
                        TalkMode = TalkModes.None;
                        Keeper.Window.IsPageArrowShown = false;
                    }
                    return;

                case TalkModes.SellPrompt:
                    if (IsTriangle || IsCross)
                    {
                        SellAtCursor();
                    }
                    else if (IsCircle)
                    {
                        SetTalk(TalkModes.None, false);
                        SoundToPlay = DungeonSoundNumbers.MenuRefuse;
                    }
                    return;

                case TalkModes.BuyPrompt:
                    if (IsTriangle || IsCross)
                    {
                        BuyAtCursor();
                    }
                    else if (IsCircle)
                    {
                        SetTalk(TalkModes.None, false);
                        SoundToPlay = DungeonSoundNumbers.MenuRefuse;
                    }
                    return;

                case TalkModes.DealPending:
                case TalkModes.InventoryOverflow:
                    Keeper.Window.IsPageArrowShown = true;
                    if (IsCross)
                    {
                        SetTalk(TalkModes.None, false);
                        SoundToPlay = DungeonSoundNumbers.MenuConfirm;
                        Keeper.Window.IsPageArrowShown = false;
                    }
                    else if (IsCircle)
                    {
                        SoundToPlay = DungeonSoundNumbers.MenuRefuse;
                        Keeper.Window.IsPageArrowShown = false;
                        SetTalk(TalkModes.None, false);
                        CancelMarks();
                    }
                    return;

                case TalkModes.CannotSell:
                case TalkModes.WeaponEquipped:
                    if (IsCross || IsCircle)
                    {
                        TalkMode = TalkModes.None;
                        ReturnHeldToFreeCell();
                        SoundToPlay = DungeonSoundNumbers.MenuRefuse;
                    }
                    return;

                case TalkModes.NoSpace:
                case TalkModes.DealDone:
                case TalkModes.NotEnoughMoney:
                case TalkModes.TooMuchMoney:
                case TalkModes.NothingMarked:
                    Keeper.Window.IsPageArrowShown = true;
                    if (IsCross || IsCircle)
                    {
                        SoundToPlay = DungeonSoundNumbers.MenuRefuse;
                        SetTalk(TalkModes.None, false);
                        Keeper.Window.IsPageArrowShown = false;
                    }
                    return;

                case TalkModes.Goodbye:
                    Keeper.Window.IsPageArrowShown = true;
                    if (IsCross || IsCircle)
                    {
                        TalkMode = TalkModes.FadeOut;
                        StepCount = 0;
                        Keeper.Window.IsPageArrowShown = false;
                        SoundToPlay = DungeonSoundNumbers.MenuRefuse;
                    }
                    return;

                case TalkModes.LeavePrompt:
                    Keeper.Window.IsPageArrowShown = true;
                    if (IsCross)
                    {
                        SetTalk(TalkModes.None, false);
                        SoundToPlay = DungeonSoundNumbers.MenuConfirm;
                    }
                    else if (IsCircle)
                    {
                        SetTalk(TalkModes.Goodbye, true);
                        SoundToPlay = DungeonSoundNumbers.MenuConfirm;
                    }
                    return;

                case TalkModes.ConfirmDeal:
                    if (IsCross)
                    {
                        SetTalk(TalkModes.DealDone, true);
                        SettleDeal();
                        SoundToPlay = DungeonSoundNumbers.Purchase;
                    }
                    else if (IsCircle)
                    {
                        SetTalk(TalkModes.None, false);
                        SoundToPlay = DungeonSoundNumbers.MenuRefuse;
                    }
                    return;
            }

            UpdateShopping(PadBits);
        }

        /// <summary>
        /// talk_mode NONE: the side's keys, then Circle (when no Cross or Triangle acted) or Square.
        /// </summary>
        private void UpdateShopping(int PadBits)
        {
            bool IsKeyUsed = false;
            if (Side == Sides.CheckButton)
            {
                IsKeyUsed = UpdateCheckButton(PadBits);
            }
            else if (Side == Sides.Stock)
            {
                IsKeyUsed = UpdateStock(PadBits);
            }
            else
            {
                IsKeyUsed = UpdatePersonal(PadBits);
            }

            if (!IsKeyUsed && (PadBits & PadCircle) != 0)
            {
                PressCircle();
            }
            else if ((PadBits & PadSquare) != 0)
            {
                SortPersonalPage();
            }
        }

        /// <summary>
        /// ItemShopSelectKey2: the shop's board. True when Cross or Triangle acted (key_used).
        /// </summary>
        private bool UpdateStock(int PadBits)
        {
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
                if (Cursor >= StockCellCount - ColumnCount)
                {
                    Side = Sides.CheckButton;
                    return false;
                }

                Cursor += ColumnCount;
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
                    return false;
                }

                ++Cursor;
            }

            UpdatePageKeys(PadBits);
            if ((PadBits & PadCross) != 0)
            {
                PressStockCross();
                return true;
            }

            if ((PadBits & PadTriangle) != 0)
            {
                PressStockTriangle();
                return true;
            }

            return false;
        }

        /// <summary>
        /// Cross on the shop's board: the held thing and the cell trade places; the player's own things may only go there if he may part
        /// with them.
        /// </summary>
        private void PressStockCross()
        {
            ShopGoods Cell = ArrayShopCell[Cursor];
            if (Cell == null && Held == null)
            {
                SoundToPlay = DungeonSoundNumbers.MenuRefuse;
                return;
            }

            if (Held != null && HeldState != ShopGoodState)
            {
                TalkModes Refusal = GetSellRefusal(Held);
                if (Refusal != TalkModes.None)
                {
                    SoundToPlay = DungeonSoundNumbers.MenuRefuse;
                    SetTalk(Refusal, true);
                    return;
                }
            }

            bool IsCellPlayerItem = ArrayShopPlayerItem[Cursor];
            ArrayShopCell[Cursor] = Held;
            ArrayShopPlayerItem[Cursor] = Held != null && HeldState != ShopGoodState;
            Held = Cell;
            HeldState = ShopGoodState;
            if (IsCellPlayerItem)
            {
                HeldState = PlayerItemState;
            }

            if (Held == null)
            {
                HeldState = EmptyState;
            }
            else
            {
                Page = Held.Page;
            }

            SoundToPlay = DungeonSoundNumbers.MenuConfirm;
        }

        /// <summary>
        /// Triangle on the shop's board: one good bought at once, after the question, if the money and the room are there.
        /// </summary>
        private void PressStockTriangle()
        {
            ShopGoods Cell = ArrayShopCell[Cursor];
            if (Held != null || Cell == null || ArrayShopPlayerItem[Cursor])
            {
                SoundToPlay = DungeonSoundNumbers.MenuRefuse;
                return;
            }

            bool IsEnabled = true;
            if (Player.Money < Cell.GetPrice(false))
            {
                IsEnabled = false;
                SetTalk(TalkModes.NotEnoughMoney, true);
            }

            if (GetBoardSpace(Cell) == NoCell || GetUsedCount(Cell) >= GetCapacity(Cell))
            {
                IsEnabled = false;
                SetTalk(TalkModes.NoSpace, true);
            }

            if (IsEnabled)
            {
                TalkMode = TalkModes.BuyPrompt;
                SoundToPlay = DungeonSoundNumbers.MenuConfirm;
            }
            else
            {
                SoundToPlay = DungeonSoundNumbers.MenuRefuse;
            }
        }

        /// <summary>
        /// The quick buy's fullness count: the things of that kind the player carries, the flying one, and his own ones of that kind (and
        /// owner) on the shop's board, which would come back.
        /// </summary>
        private int GetUsedCount(ShopGoods Goods)
        {
            int Used = GetCarriedCount(Goods);
            if (FlyingGoods != null)
            {
                ++Used;
            }

            for (int C = 0; C < StockCellCount; ++C)
            {
                ShopGoods Cell = ArrayShopCell[C];
                if (Cell != null && ArrayShopPlayerItem[C] && Cell.Kind == Goods.Kind
                    && (Cell.Kind != ShopGoods.GoodsKinds.Weapon || Cell.Weapon.Definition.Owner == Goods.Weapon.Definition.Owner))
                {
                    ++Used;
                }
            }

            return Used;
        }

        /// <summary>
        /// The player's board's keys. True when Triangle acted.
        /// </summary>
        private bool UpdatePersonal(int PadBits)
        {
            UpdatePageKeys(PadBits);
            if (MovePersonalCursor(PadBits))
            {
                Side = Sides.Stock;
                Cursor = (StockTopRow + (Cursor / ColumnCount - PersonalTopRow)) * ColumnCount + ColumnCount - 1;
                return false;
            }

            if ((PadBits & PadCross) != 0)
            {
                if (IsTrashSelected)
                {
                    PressTrash(false);
                }
                else
                {
                    PressPersonalCross();
                }

                return false;
            }

            if ((PadBits & PadTriangle) != 0)
            {
                PressPersonalTriangle();
                return true;
            }

            return false;
        }

        /// <summary>
        /// Cross on a cell of the player's board: the held thing and the cell trade places (PersonalBoardItemGetorSwap), goods dropped there
        /// marked to buy.
        /// </summary>
        private void PressPersonalCross()
        {
            ShopGoods Cell = GetCell(Page, Cursor);
            if ((Held == null && Cell == null) || !CanDropInPersonalCell(Cursor))
            {
                SoundToPlay = DungeonSoundNumbers.MenuRefuse;
                return;
            }

            int CellState = GetCellState(Page, Cursor);
            if (Held != null && HeldState == ShopGoodState)
            {
                SetMarked.Add(Held.Owned);
            }
            else if (Held != null)
            {
                SetMarked.Remove(Held.Owned);
            }

            SetCell(Page, Cursor, Held);
            Held = Cell;
            HeldState = CellState;
            if (Held == null)
            {
                HeldState = EmptyState;
            }
            else
            {
                SetMarked.Remove(Held.Owned);
            }

            SoundToPlay = DungeonSoundNumbers.MenuConfirm;
        }

        /// <summary>
        /// Triangle on the player's board: one of his things sold at once, after the question.
        /// </summary>
        private void PressPersonalTriangle()
        {
            if (Held != null || IsTrashSelected)
            {
                SoundToPlay = DungeonSoundNumbers.MenuRefuse;
                return;
            }

            ShopGoods Target = GetCell(Page, Cursor);
            if (Target == null || SetMarked.Contains(Target.Owned))
            {
                SoundToPlay = DungeonSoundNumbers.MenuRefuse;
                return;
            }

            TalkModes Refusal = GetSellRefusal(Target);
            if (Refusal == TalkModes.None && Player.Money + Math.Max(Target.GetPrice(true), 1) > MaximumMoney)
            {
                Refusal = TalkModes.TooMuchMoney;
            }

            if (Refusal != TalkModes.None)
            {
                SetTalk(Refusal, true);
                SoundToPlay = DungeonSoundNumbers.MenuRefuse;
                return;
            }

            TalkMode = TalkModes.SellPrompt;
            SoundToPlay = DungeonSoundNumbers.MenuConfirm;
        }

        /// <summary>
        /// CheckSideKey2: the check button. True when Cross acted.
        /// </summary>
        private bool UpdateCheckButton(int PadBits)
        {
            if ((PadBits & (PadUp | PadLeft)) != 0)
            {
                Side = Sides.Stock;
                IsTrashSelected = false;
                Cursor = (StockTopRow + VisibleRowCount - 1) * ColumnCount + 3;
                return false;
            }

            if ((PadBits & PadCross) != 0)
            {
                PressCheck();
                return true;
            }

            if ((PadBits & PadRight) != 0)
            {
                Side = Sides.Personal;
                IsTrashSelected = false;
                Cursor = (PersonalTopRow + VisibleRowCount - 1) * ColumnCount;
                LimitPersonalCursor();
            }

            return false;
        }

        private void PressCheck()
        {
            if (Held != null)
            {
                SoundToPlay = DungeonSoundNumbers.MenuRefuse;
                return;
            }

            int Flags = GetDealFlags();
            if (Flags == 1)
            {
                SetTalk(TalkModes.NothingMarked, true);
                SoundToPlay = DungeonSoundNumbers.MenuRefuse;
                return;
            }

            if ((Flags & 8) != 0)
            {
                SetTalk(TalkModes.InventoryOverflow, true);
                SoundToPlay = DungeonSoundNumbers.MenuRefuse;
                return;
            }

            int Balance = Player.Money + GetSellTotal() - GetBuyTotal();
            if (Balance < 0)
            {
                SetTalk(TalkModes.NotEnoughMoney, true);
                SoundToPlay = DungeonSoundNumbers.MenuRefuse;
            }
            else if (Balance > MaximumMoney)
            {
                SetTalk(TalkModes.TooMuchMoney, true);
                SoundToPlay = DungeonSoundNumbers.MenuRefuse;
            }
            else
            {
                SetTalk(TalkModes.ConfirmDeal, true);
                SoundToPlay = DungeonSoundNumbers.MenuConfirm;
            }
        }

        /// <summary>
        /// Circle while shopping: a held good goes back to the shop, a held thing of the player's back to his first free cell; with nothing
        /// held, the cursor goes to the check button, and there the shop asks whether to leave (or reminds of the marks).
        /// </summary>
        private void PressCircle()
        {
            SoundToPlay = DungeonSoundNumbers.MenuRefuse;
            if (Held == null)
            {
                if (Side != Sides.CheckButton)
                {
                    Side = Sides.CheckButton;
                    IsTrashSelected = false;
                    return;
                }

                int Flags = GetDealFlags();
                if (Flags == 1)
                {
                    SetTalk(TalkModes.LeavePrompt, true);
                }
                else if ((Flags & 6) != 0)
                {
                    SetTalk(TalkModes.DealPending, true);
                }
                else
                {
                    SetTalk(TalkModes.InventoryOverflow, true);
                }

                return;
            }

            if (HeldState == ShopGoodState)
            {
                for (int C = 0; C < StockCellCount; ++C)
                {
                    if (ArrayShopCell[C] == null)
                    {
                        ArrayShopCell[C] = Held;
                        ArrayShopPlayerItem[C] = false;
                        Held = null;
                        HeldState = EmptyState;
                        return;
                    }
                }

                return;
            }

            ReturnHeldToFreeCell();
        }

        /// <summary>
        /// The quick sale (SELL_PROMPT, Cross or Triangle): the thing at the cursor is gone and its price is the player's.
        /// </summary>
        private void SellAtCursor()
        {
            ShopGoods Target = GetCell(Page, Cursor);
            if (Target != null)
            {
                SetCell(Page, Cursor, null);
                Player.Money = Math.Min(Player.Money + Target.GetPrice(true), MaximumMoney);
            }

            SetTalk(TalkModes.None, false);
            SoundToPlay = DungeonSoundNumbers.Purchase;
        }

        /// <summary>
        /// The quick purchase (BUY_PROMPT, Cross or Triangle): a new copy of the good flies from its cell to the player's first free cell,
        /// where it lands as his; the shop's cell keeps its good.
        /// </summary>
        private void BuyAtCursor()
        {
            LandFlyingGoods();
            ShopGoods Cell = ArrayShopCell[Cursor];
            if (Cell == null)
            {
                SetTalk(TalkModes.None, false);
                return;
            }

            ShopGoods Bought = CopyGoods(Cell);
            int Space = GetBoardSpace(Bought);
            if (Space == NoCell)
            {
                SetTalk(TalkModes.NoSpace, true);
                return;
            }

            Page = Bought.Page;
            StartFlying(Bought, Space, new Vector2((Cursor % ColumnCount) * CellSize + FlyStartX, (Cursor / ColumnCount - StockTopRow) * CellSize + FlyStartY),
                false, PersonalTopRow);
            Player.Money -= Cell.GetPrice(false);
            SetTalk(TalkModes.None, false);
            SoundToPlay = DungeonSoundNumbers.Purchase;
        }

        /// <summary>
        /// IncludeBuyItem2: the things put up for sale are gone, the marked goods are the player's, the money takes the balance, and the
        /// shop's board is filled again from its list.
        /// </summary>
        private void SettleDeal()
        {
            int Balance = GetSellTotal() - GetBuyTotal();
            SetMarked.Clear();
            Player.Money = Math.Min(Math.Max(Player.Money + Balance, 0), MaximumMoney);
            Restock();
        }

        protected override void PutHeldBack()
        {
            if (HeldState == ShopGoodState)
            {
                Held = null;
                HeldState = EmptyState;
            }

            ReturnHeldToFreeCell();
        }

        protected override void OnFadedOut()
        {
            CancelMarks();
        }

        /// <summary>
        /// ShopCancelGoodReturn2: the marked goods leave the player's boards, his things on the shop's board go back to his first free cells
        /// (those without room stay, past the listed goods), and the shop's board is filled again from its list.
        /// </summary>
        private void CancelMarks()
        {
            for (int P = PageItems; P <= PageAttachments; ++P)
            {
                int CellCount = GetCellCount(P);
                for (int C = 0; C < CellCount; ++C)
                {
                    ShopGoods Goods = GetCell(P, C);
                    if (Goods != null && SetMarked.Contains(Goods.Owned))
                    {
                        SetCell(P, C, null);
                    }
                }
            }

            SetMarked.Clear();
            List<ShopGoods> ListKept = new List<ShopGoods>();
            for (int C = 0; C < StockCellCount; ++C)
            {
                if (ArrayShopCell[C] != null && ArrayShopPlayerItem[C])
                {
                    int Space = GetBoardSpace(ArrayShopCell[C]);
                    if (Space == NoCell)
                    {
                        ListKept.Add(ArrayShopCell[C]);
                    }
                    else
                    {
                        SetCell(ArrayShopCell[C].Page, Space, ArrayShopCell[C]);
                    }
                }
            }

            Restock();
            int Free = GoodsListCount;
            foreach (ShopGoods ActiveKept in ListKept)
            {
                while (Free < StockCellCount && ArrayShopCell[Free] != null)
                {
                    ++Free;
                }

                if (Free < StockCellCount)
                {
                    ArrayShopCell[Free] = ActiveKept;
                    ArrayShopPlayerItem[Free] = true;
                }
            }
        }

        protected override void StepBoards()
        {
            StockY += (StockRestY - StockTopRow * CellSize - StockY) / 4f;
            base.StepBoards();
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
                    else if (Side == Sides.CheckButton)
                    {
                        Offset = CheckButtonLine;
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

                case TalkModes.NothingMarked:
                    Offset = NothingMarkedLine;
                    break;

                case TalkModes.NotEnoughMoney:
                    Offset = NotEnoughMoneyLine;
                    break;

                case TalkModes.WeaponEquipped:
                    Offset = WeaponEquippedLine;
                    break;

                case TalkModes.CannotSell:
                    Offset = CannotSellLine;
                    break;

                case TalkModes.NoSpace:
                case TalkModes.InventoryOverflow:
                    Offset = NoSpaceLine;
                    break;

                case TalkModes.TooMuchMoney:
                    Offset = TooMuchMoneyLine;
                    break;

                case TalkModes.DealPending:
                    Offset = DealPendingLine;
                    break;

                case TalkModes.ConfirmDeal:
                    Offset = ConfirmDealLine;
                    break;

                case TalkModes.DealDone:
                    Offset = DealDoneLine;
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
        /// ItemShopDraw2's boards: the balance, the shop's board, the arrows, the flying icon, the cursor, the sign and the tickets.
        /// </summary>
        protected override void DrawBoards(CustomSpriteBatch g)
        {
            DrawBalance(g);
            DrawStockBoard(g);
            DrawPageArrows(g);
            DrawFlyingGoods(g);
            if (Side == Sides.CheckButton)
            {
                Interface.DrawMenuBrackets(g, 0xD0, 0x118, 0x64, 0x26, BracketPhase, BrightSkyInterface.FullIntensity);
                DrawHand(g, 0xB2, 0x122, false);
            }
            else
            {
                bool IsOverGoods = (Side == Sides.Stock && ArrayShopCell[Cursor] != null)
                    || (Side == Sides.Personal && !IsTrashSelected && GetCell(Page, Cursor) != null);
                DrawCellCursor(g, IsOverGoods, StockTopRow);
            }

            Interface.DrawSprite(g, Interface.ShopBoardSheet, 0x4C, 0x2A, 0x14, 0x50, 0xA2, 0x28);
            DrawBigTicket(g);
            DrawMarkedTickets(g);
        }

        /// <summary>
        /// Over the keeper: the side's plate while nothing is held, and the buy or sell question.
        /// </summary>
        protected override void DrawOverKeeper(CustomSpriteBatch g)
        {
            if (Held == null)
            {
                DrawMenuWindow(g, FirstSidePlate + (int)Side, SidePlateX, SidePlateY, PlateRows);
            }

            if (TalkMode == TalkModes.BuyPrompt)
            {
                DrawMenuWindow(g, BuyQuestion, 324, 0xBE, QuestionRows);
            }
            else if (TalkMode == TalkModes.SellPrompt)
            {
                DrawMenuWindow(g, SellQuestion, 150, 0xBE, QuestionRows);
            }
        }

        protected override int GetHelpMessage()
        {
            if (Side == Sides.CheckButton)
            {
                return CheckButtonHelp;
            }

            return 0;
        }

        protected override ShopGoods GetShownGoods()
        {
            if (Side == Sides.Stock && ArrayShopCell[Cursor] != null)
            {
                return ArrayShopCell[Cursor];
            }

            if (Side == Sides.Personal && !IsTrashSelected && GetCell(Page, Cursor) != null)
            {
                return GetCell(Page, Cursor);
            }

            return Held;
        }

        /// <summary>
        /// DrawMoneyCheckBoard2: the marks' balance, sold less bought, its digits and sign coloured by its sign.
        /// </summary>
        private void DrawBalance(CustomSpriteBatch g)
        {
            Interface.DrawStretchedSprite(g, Interface.ShopBoardSheet, new Rectangle(0x1C8, 0x121, 0x60, 0x1B), 0xD0, 0xC0, 0x60, 0x1C, Color.White);
            int Balance = GetSellTotal() - GetBuyTotal();
            int DigitRow = 0xDC;
            if (Balance < 0)
            {
                DigitRow = 0xE8;
            }
            else if (Balance > 0)
            {
                DigitRow = 0xF4;
            }

            int Value = Math.Abs(Balance);
            Interface.DrawNumber(g, Interface.ShopBoardSheet, Value, 0x21C, 0x127, 0, DigitRow, 12, 12, 1, Color.White);
            int LeftX = 0x21C - Value.ToString().Length * 11 - 1;
            if (Balance < 0)
            {
                Interface.DrawSprite(g, Interface.ShopBoardSheet, LeftX - 0xC, 0x127, 0x84, 0xE8, 12, 12);
            }
            else if (Balance > 0)
            {
                Interface.DrawSprite(g, Interface.ShopBoardSheet, LeftX - 0xC, 0x127, 0x78, 0xF4, 12, 12);
            }
        }

        /// <summary>
        /// DrawItemShopBoard2: the shop's cells and goods with their small tickets (red for the player's things), its title tab, frame,
        /// scroll bar and check button.
        /// </summary>
        private void DrawStockBoard(CustomSpriteBatch g)
        {
            DrawCells(g, Interface.ShopBoardSheet, StockCellCount, StockCellX, StockY, false);
            for (int C = 0; C < StockCellCount; ++C)
            {
                ShopGoods Goods = ArrayShopCell[C];
                if (Goods == null)
                {
                    continue;
                }

                int X = StockIconX + (C % ColumnCount) * CellSize;
                int Y = (int)StockY + 6 + (C / ColumnCount) * CellSize;
                DrawGoodsClipped(g, Goods, X, Y);
                if (!(Side == Sides.Stock && C == Cursor))
                {
                    DrawSmallTicket(g, ArrayShopPlayerItem[C], X, Y);
                }
            }

            Interface.DrawSprite(g, Interface.ShopBoardSheet, StockX, 0x65, 0x100, 0x7C, 0x80, 0x14);
            Interface.DrawSprite(g, Interface.ShopBoardSheet, StockX + 0x80, 0x65, 0x180, 0x1C, 0x80, 0x14);
            DrawFrame(g, Interface.ShopBoardSheet, StockX);
            DrawScrollBar(g, Interface.ShopBoardSheet, StockX, StockCellCount, StockTopRow);
            Interface.DrawSprite(g, Interface.ShopBoardSheet, 0xDA, 0x122, 0x130, 0x90, 0x60, 0x20);
        }

        /// <summary>
        /// DrawSmallSellTicket: the tag under a good, red for a thing of the player's up for sale.
        /// </summary>
        private void DrawSmallTicket(CustomSpriteBatch g, bool IsSelling, int X, int Y)
        {
            int V = 0xB0;
            if (IsSelling)
            {
                V = 0xBC;
            }

            DrawClipped(g, Interface.ShopBoardSheet, X + 0x16, Y + 0x18, 0x130, V, 0x10, 0xC, Color.White);
        }

        /// <summary>
        /// DrawBigSellTicket: the price tag of the good under the cursor, or of the thing asked about.
        /// </summary>
        private void DrawTicket(CustomSpriteBatch g, bool IsSelling, int Money, int X, int Y)
        {
            int U = 0x1A0;
            int DigitV = 0xB0;
            if (IsSelling)
            {
                U = 0x1CC;
                DigitV = 0xBC;
            }

            Interface.DrawSprite(g, Interface.ShopBoardSheet, X + 0x12, Y + 0x14, U, 0xB0, 0x2C, 0x20);
            Interface.DrawNumber(g, Interface.ShopBoardSheet, Math.Max(Money, 1), X + 0x12 + 0x24, Y + 0x14 + 0xE, 0x140, DigitV, 8, 12, 0, Color.White);
        }

        private void DrawBigTicket(CustomSpriteBatch g)
        {
            if (Side == Sides.Stock && ArrayShopCell[Cursor] != null)
            {
                bool IsSelling = ArrayShopPlayerItem[Cursor];
                DrawTicket(g, IsSelling, ArrayShopCell[Cursor].GetPrice(IsSelling), (Cursor % ColumnCount) * CellSize + 0x4A,
                    (int)(6 + StockY + (Cursor / ColumnCount) * CellSize));
            }
            else if (Side == Sides.Personal && TalkMode == TalkModes.SellPrompt && GetCell(Page, Cursor) != null)
            {
                DrawTicket(g, true, GetCell(Page, Cursor).GetPrice(true), (Cursor % ColumnCount) * CellSize + PersonalIconX,
                    (int)(6 + PersonalY) + (Cursor / ColumnCount) * CellSize);
            }
        }

        /// <summary>
        /// DrawSellTicket22: the tags of the marked goods on the player's page, the big one under the cursor.
        /// </summary>
        private void DrawMarkedTickets(CustomSpriteBatch g)
        {
            int CellCount = GetCellCount(Page);
            for (int C = 0; C < CellCount; ++C)
            {
                ShopGoods Goods = GetCell(Page, C);
                if (Goods == null || !SetMarked.Contains(Goods.Owned))
                {
                    continue;
                }

                int X = PersonalIconX + (C % ColumnCount) * CellSize;
                int Y = (int)(6 + PersonalY) + (C / ColumnCount) * CellSize;
                if (C == Cursor && Side == Sides.Personal && !IsTrashSelected)
                {
                    DrawTicket(g, false, Goods.GetPrice(false), X, Y);
                }
                else
                {
                    DrawSmallTicket(g, false, X, Y);
                }
            }
        }

        #endregion
    }
}
