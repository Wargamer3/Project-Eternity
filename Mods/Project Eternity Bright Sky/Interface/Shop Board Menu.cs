using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What the town's item shops and storage shops share (ShopMenuInit, the personal board, ShopCurDraw, ShopModelMsgFunc,
    /// ShopFadeoutDraw): the shop's board on the left (the derived class's), the player's board on the right (his items, his party's weapons
    /// two rows a character, or his attachments, L1 and R1 turning the page), the trash, the money, the hand cursor, the help window and the
    /// keeper with his balloon. The shop fades in over 21 ticks, greets, and fades out over 27 once left.
    /// The layout is the PAL disc's on the 640 by 480 screen; the storage's boards stand 12 lower than the item shop's.
    /// </summary>
    public abstract class ShopBoardMenu
    {
        public enum TalkModes { None, FadeIn, FadeOut, Greeting, CannotSell, WeaponEquipped, DealPending, InventoryOverflow, NoSpace, ConfirmDeal,
            BuyPrompt, SellPrompt, DealDone, NotEnoughMoney, TooMuchMoney, NothingMarked, LeavePrompt, Goodbye, CannotCharge, StockFull, PutPrompt,
            TakePrompt }

        public enum Sides { Stock, Personal, CheckButton }

        public const int PadUp = 0x1;
        public const int PadDown = 0x2;
        public const int PadLeft = 0x4;
        public const int PadRight = 0x8;
        public const int PadCross = 0x10;
        public const int PadCircle = 0x20;
        public const int PadTriangle = 0x40;
        public const int PadSquare = 0x80;
        public const int PadL1 = 0x100;
        public const int PadR1 = 0x200;

        public const int PageItems = 0;
        public const int PageWeapons = 1;
        public const int PageAttachments = 2;
        public const int PageCount = 3;
        public const int CharacterCount = 6;
        public const int MaximumMoney = 0xFFFF;

        /// <summary>
        /// The shop files: its menu messages (itemshop.bin: plates, questions, help) and its keepers' lines (shopman.bin), and their models.
        /// </summary>
        public const string MenuMessagePath = "commenu/itemshop.bin";
        public const string KeeperMessagePath = "commenu/shopman.bin";
        public const string KeeperFolder = "commenu/shopchara/";
        public const string KeeperExtension = ".pac";
        public const string KeeperConfigName = "info.cfg";

        protected const int ColumnCount = 5;
        protected const int VisibleRowCount = 4;
        protected const int CellSize = 0x28;
        protected const int WeaponRowCells = 10;
        protected const int AttachmentCellCount = 40;
        protected const int EmptyState = 0;
        protected const int ShopGoodState = 1;
        protected const int PlayerItemState = 2;
        protected const int NoCell = -1;
        protected const int FullAlpha = 0x80;
        protected const int PersonalX = 0x154;
        protected const int PersonalCellX = 0x168;
        protected const int StockX = 0x32;
        protected const int StockCellX = 0x46;
        protected const int StockCursorX = 0x22;
        protected const int PersonalCursorX = 0x144;
        protected const int FlySnap = 4;

        private const int FadeInTicks = 20;
        private const int FadeOutTicks = 26;
        private const int AlphaStep = 8;
        private const int DimBrightness = 0x40;
        private const int FadeStep = 3;
        private const int FadeOutBrightStep = 4;
        private const int HandHeldShiftX = 34;
        private const int HandHeldShiftY = 20;
        private const int TrashAnimationTicks = 16;
        private const int BracketCycle = 30;

        /// <summary>
        /// The PAL values (the data is the PAL disc's, on a 640 by 480 screen): the trash cursor 0xE2 right, the help window at y 352 and
        /// its text 20 and 12 in.
        /// </summary>
        private const int TrashCursorShift = 0xE2;
        protected const int HelpWindowX = 318;
        protected const int HelpWindowY = 352;
        protected const int HelpTextX = HelpWindowX + 20;
        protected const int HelpTextY = HelpWindowY + 12;
        protected const int ScreenHeight = 480;

        /// <summary>
        /// The cells' shading across a row, left edge of each of the five (DrawPerBoardDraw's 0x80 to 0x5D), as one shade a cell.
        /// </summary>
        private static readonly int[] ArrayCellShade = { 0x7B, 0x73, 0x6B, 0x65, 0x5F };

        public readonly ShopKeeper Keeper;
        public TalkModes TalkMode;
        public Sides Side;
        public int Page;
        public int Cursor;
        public bool IsTrashSelected;
        public int ShopNumber;

        protected readonly BrightSkyInterface Interface;
        protected readonly Random Randomizer;

        /// <summary>
        /// The boards' layout: the top of the frames, the player's board's rest row y, its first icon's x, the trash's, the money's and
        /// the cursor's y, and where a flying icon lands on the player's board.
        /// </summary>
        protected readonly int BoardTop;
        protected readonly int ClipTop;
        protected readonly int ClipBottom;
        protected readonly int PersonalRestY;
        protected readonly int PersonalIconX;
        protected readonly int TrashY;
        protected readonly int MoneyY;
        protected readonly int CursorBaseY;
        protected readonly int FlyTargetY;

        protected ItemPack Pack;
        protected WeaponStock[] ArrayStock;
        protected OwnedWeapon[] ArrayEquipped;
        protected bool[] ArrayJoined;
        protected Weapon[] ArrayDefaultWeapon;
        protected Weapon[] ArrayRepairedDefault;
        protected DungeonPlayer Player;
        protected byte[] ArrayMenuMessage;
        protected ShopGoods Held;
        protected int HeldState;
        protected int PersonalTopRow;
        protected float PersonalY;
        protected Vector2 HandPosition;
        protected int StepCount;
        protected int Alpha;
        protected int VibeTicks;
        protected int BracketPhase;
        protected int TrashFrame;
        protected bool IsTrashThrowing;
        protected ShopGoods FlyingGoods;
        protected int FlyingCell;
        protected bool IsFlyingToStock;
        protected Vector2 FlyingPosition;
        protected Item.ItemCategories NextSortCategory;
        protected int SoundToPlay;
        private bool IsClosed;

        protected ShopBoardMenu(BrightSkyInterface Interface, Random Randomizer, int BoardTop, int PersonalRestY, int PersonalIconX, int TrashY, int MoneyY,
            int CursorBaseY, int FlyTargetY)
        {
            this.Interface = Interface;
            this.Randomizer = Randomizer;
            this.BoardTop = BoardTop;
            ClipTop = BoardTop + 9;
            ClipBottom = BoardTop + 0xA9;
            this.PersonalRestY = PersonalRestY;
            this.PersonalIconX = PersonalIconX;
            this.TrashY = TrashY;
            this.MoneyY = MoneyY;
            this.CursorBaseY = CursorBaseY;
            this.FlyTargetY = FlyTargetY;
            Keeper = new ShopKeeper(Randomizer);
            TalkMode = TalkModes.None;
            Side = Sides.Stock;
            Page = PageItems;
            Cursor = 0;
            IsTrashSelected = false;
            ShopNumber = 0;
            Pack = null;
            ArrayStock = new WeaponStock[CharacterCount];
            ArrayEquipped = new OwnedWeapon[CharacterCount];
            ArrayJoined = new bool[CharacterCount];
            ArrayDefaultWeapon = new Weapon[CharacterCount];
            ArrayRepairedDefault = new Weapon[CharacterCount];
            Player = null;
            ArrayMenuMessage = null;
            Held = null;
            HeldState = EmptyState;
            PersonalTopRow = 0;
            PersonalY = PersonalRestY;
            HandPosition = new Vector2(PersonalX, 120f);
            StepCount = 0;
            Alpha = 0;
            VibeTicks = 0;
            BracketPhase = 0;
            TrashFrame = 0;
            IsTrashThrowing = false;
            FlyingGoods = null;
            FlyingCell = NoCell;
            IsFlyingToStock = false;
            FlyingPosition = Vector2.Zero;
            NextSortCategory = Item.ItemCategories.Food;
            SoundToPlay = -1;
            IsClosed = true;
        }

        /// <summary>
        /// The menus' pads pressed this frame, as these bits: the directions, Cross (confirm), Circle (cancel), Triangle, Square, L1 and R1.
        /// </summary>
        public static int GetPressedPadBits()
        {
            int PadBits = 0;
            if (InputHelper.InputUpPressed())
            {
                PadBits |= PadUp;
            }

            if (InputHelper.InputDownPressed())
            {
                PadBits |= PadDown;
            }

            if (InputHelper.InputLeftPressed())
            {
                PadBits |= PadLeft;
            }

            if (InputHelper.InputRightPressed())
            {
                PadBits |= PadRight;
            }

            if (InputHelper.InputConfirmPressed())
            {
                PadBits |= PadCross;
            }

            if (InputHelper.InputCancelPressed())
            {
                PadBits |= PadCircle;
            }

            if (InputHelper.InputCommand1Pressed())
            {
                PadBits |= PadTriangle;
            }

            if (InputHelper.InputSkipPressed())
            {
                PadBits |= PadSquare;
            }

            if (InputHelper.InputLButtonPressed())
            {
                PadBits |= PadL1;
            }

            if (InputHelper.InputRButtonPressed())
            {
                PadBits |= PadR1;
            }

            return PadBits;
        }

        public bool IsOpen
        {
            get
            {
                return !IsClosed;
            }
        }

        protected bool IsFading
        {
            get
            {
                return TalkMode == TalkModes.FadeIn || TalkMode == TalkModes.FadeOut;
            }
        }

        /// <summary>
        /// The menu sound the last tick asked for (ComMenuSePlay), -1 for none; read once.
        /// </summary>
        public int TakeSound()
        {
            int Sound = SoundToPlay;
            SoundToPlay = -1;
            return Sound;
        }

        /// <summary>
        /// ShopMenuInit: the player's things, his party's weapons by character number (each one's ten, the one he holds, whether he has
        /// joined, his starting weapon broken and repaired), the messages, and the keeper at its place, greeting after the fade.
        /// </summary>
        protected void OpenMenu(int ShopNumber, ItemPack Pack, WeaponStock[] ArrayStock, OwnedWeapon[] ArrayEquipped, bool[] ArrayJoined,
            Weapon[] ArrayDefaultWeapon, Weapon[] ArrayRepairedDefault, DungeonPlayer Player, byte[] ArrayMenuMessage, byte[] ArrayKeeperMessage,
            DungeonEventCharacter KeeperCharacter, Vector3 KeeperPosition, Vector3 KeeperTurn, float KeeperScale)
        {
            this.ShopNumber = ShopNumber;
            this.Pack = Pack;
            this.ArrayStock = ArrayStock;
            this.ArrayEquipped = ArrayEquipped;
            this.ArrayJoined = ArrayJoined;
            this.ArrayDefaultWeapon = ArrayDefaultWeapon;
            this.ArrayRepairedDefault = ArrayRepairedDefault;
            this.Player = Player;
            this.ArrayMenuMessage = ArrayMenuMessage;
            Held = null;
            HeldState = EmptyState;
            TalkMode = TalkModes.FadeIn;
            Page = PageItems;
            Cursor = 0;
            IsTrashSelected = false;
            PersonalTopRow = 0;
            PersonalY = PersonalRestY;
            HandPosition = new Vector2(PersonalX, 120f);
            StepCount = 0;
            Alpha = 0;
            TrashFrame = 0;
            IsTrashThrowing = false;
            FlyingGoods = null;
            FlyingCell = NoCell;
            SoundToPlay = -1;
            IsClosed = false;
            Keeper.Open(KeeperCharacter, ArrayKeeperMessage, KeeperPosition, KeeperTurn, KeeperScale);
        }

        public void Close()
        {
            IsClosed = true;
            Keeper.Close();
        }

        #region Player's board

        /// <summary>
        /// PersonalRetMax: the page's cells, the pack's size, the 60 weapon cells or the 40 attachment cells.
        /// </summary>
        public int GetCellCount(int ActivePage)
        {
            if (ActivePage == PageItems)
            {
                return Pack.Size;
            }

            if (ActivePage == PageWeapons)
            {
                return CharacterCount * WeaponRowCells;
            }

            return AttachmentCellCount;
        }

        /// <summary>
        /// What a cell of the player's board holds, as goods; null when empty.
        /// </summary>
        public ShopGoods GetCell(int ActivePage, int Cell)
        {
            if (Cell < 0 || Cell >= GetCellCount(ActivePage))
            {
                return null;
            }

            if (ActivePage == PageItems)
            {
                if (Pack.ArrayItem[Cell] == null)
                {
                    return null;
                }

                return new ShopGoods(Pack.ArrayItem[Cell]);
            }

            if (ActivePage == PageWeapons)
            {
                WeaponStock Stock = ArrayStock[Cell / WeaponRowCells];
                if (Stock == null || Stock.ArrayWeapon[Cell % WeaponRowCells] == null)
                {
                    return null;
                }

                return new ShopGoods(Stock.ArrayWeapon[Cell % WeaponRowCells]);
            }

            if (Pack.ArrayAttachment[Cell] == null)
            {
                return null;
            }

            return new ShopGoods(Pack.ArrayAttachment[Cell]);
        }

        /// <summary>
        /// Puts goods (or nothing) in a cell of the player's board; a weapon only goes in its owner's row.
        /// </summary>
        protected void SetCell(int ActivePage, int Cell, ShopGoods Goods)
        {
            if (ActivePage == PageItems)
            {
                OwnedItem NewItem = null;
                if (Goods != null)
                {
                    NewItem = Goods.Item;
                }

                Pack.ArrayItem[Cell] = NewItem;
            }
            else if (ActivePage == PageWeapons)
            {
                OwnedWeapon NewWeapon = null;
                if (Goods != null)
                {
                    NewWeapon = Goods.Weapon;
                }

                if (ArrayStock[Cell / WeaponRowCells] != null)
                {
                    ArrayStock[Cell / WeaponRowCells].ArrayWeapon[Cell % WeaponRowCells] = NewWeapon;
                }
            }
            else
            {
                Attachment NewAttachment = null;
                if (Goods != null)
                {
                    NewAttachment = Goods.Attachment;
                }

                Pack.ArrayAttachment[Cell] = NewAttachment;
            }
        }

        /// <summary>
        /// Whether a cell of the item page is kept for the quick-use slots' copies (MenuTrushMark).
        /// </summary>
        protected bool IsReservedCell(int ActivePage, int Cell)
        {
            return ActivePage == PageItems && Pack.IsMarkedCell(Cell);
        }

        /// <summary>
        /// GetBoardSpace: the first free cell of the player's board for goods on their page, a weapon in its owner's row; -1 for none.
        /// </summary>
        protected int GetBoardSpace(ShopGoods Goods)
        {
            bool IsFlyingHere = FlyingGoods != null && !IsFlyingToStock && FlyingGoods.Page == Goods.Page;
            if (Goods.Kind == ShopGoods.GoodsKinds.Weapon)
            {
                int Owner = Goods.Weapon.Definition.Owner;
                if (Owner < 0 || Owner >= CharacterCount || ArrayStock[Owner] == null)
                {
                    return NoCell;
                }

                for (int S = 0; S < WeaponRowCells; ++S)
                {
                    if (ArrayStock[Owner].ArrayWeapon[S] == null && !(IsFlyingHere && FlyingCell == Owner * WeaponRowCells + S))
                    {
                        return Owner * WeaponRowCells + S;
                    }
                }

                return NoCell;
            }

            int CellCount = GetCellCount(Goods.Page);
            for (int C = 0; C < CellCount; ++C)
            {
                if (GetCell(Goods.Page, C) == null && !IsReservedCell(Goods.Page, C) && !(IsFlyingHere && FlyingCell == C))
                {
                    return C;
                }
            }

            return NoCell;
        }

        /// <summary>
        /// IsEnableCharge: whether the player may part with something. Never the Moon Orb nor a kept item (kind 0x10); a weapon only if its
        /// owner has not joined yet or his row still holds his starting weapon, broken or repaired, and never the one he holds.
        /// </summary>
        protected bool IsEnableCharge(ShopGoods Goods)
        {
            if (Goods.Kind != ShopGoods.GoodsKinds.Weapon)
            {
                return Goods.Kind != ShopGoods.GoodsKinds.Item || !Goods.Item.Definition.HasKind(Item.ItemKinds.Kept);
            }

            if (IsEquipped(Goods))
            {
                return false;
            }

            int Owner = Goods.Weapon.Definition.Owner;
            if (Owner < 0 || Owner >= CharacterCount || !ArrayJoined[Owner] || ArrayStock[Owner] == null)
            {
                return true;
            }

            foreach (OwnedWeapon RowWeapon in ArrayStock[Owner].ArrayWeapon)
            {
                if (RowWeapon != null && IsDefaultWeapon(RowWeapon.Definition))
                {
                    return true;
                }
            }

            return false;
        }

        protected bool IsEquipped(ShopGoods Goods)
        {
            if (Goods == null || Goods.Kind != ShopGoods.GoodsKinds.Weapon)
            {
                return false;
            }

            int Owner = Goods.Weapon.Definition.Owner;
            return Owner >= 0 && Owner < CharacterCount && ArrayEquipped[Owner] == Goods.Weapon;
        }

        /// <summary>
        /// IsDefaultWeapon: a character's starting weapon, broken or repaired.
        /// </summary>
        protected bool IsDefaultWeapon(Weapon Definition)
        {
            int Owner = Definition.Owner;
            if (Owner < 0 || Owner >= CharacterCount)
            {
                return false;
            }

            return (ArrayDefaultWeapon[Owner] != null && ArrayDefaultWeapon[Owner].RelativePath == Definition.RelativePath)
                || (ArrayRepairedDefault[Owner] != null && ArrayRepairedDefault[Owner].RelativePath == Definition.RelativePath);
        }

        /// <summary>
        /// The things of a kind the player carries: his items (quick-use copies too), his attachments, or one owner's weapons.
        /// </summary>
        protected int GetCarriedCount(ShopGoods Goods)
        {
            if (Goods.Kind == ShopGoods.GoodsKinds.Item)
            {
                return Pack.HeldCount;
            }

            if (Goods.Kind == ShopGoods.GoodsKinds.Attachment)
            {
                return Pack.AttachmentCount;
            }

            if (ArrayStock[Goods.Weapon.Definition.Owner] != null)
            {
                return ArrayStock[Goods.Weapon.Definition.Owner].Count;
            }

            return 0;
        }

        protected int GetCapacity(ShopGoods Goods)
        {
            if (Goods.Kind == ShopGoods.GoodsKinds.Weapon)
            {
                return WeaponRowCells;
            }

            if (Goods.Kind == ShopGoods.GoodsKinds.Attachment)
            {
                return AttachmentCellCount;
            }

            return Pack.Size;
        }

        /// <summary>
        /// PersonalBoardLimmitCheck: the cursor kept within the page's cells, the rows scrolled to show it.
        /// </summary>
        protected void LimitPersonalCursor()
        {
            int CellCount = GetCellCount(Page);
            if (Cursor >= CellCount)
            {
                while (Cursor >= CellCount && Cursor >= ColumnCount)
                {
                    Cursor -= ColumnCount;
                }

                PersonalTopRow = Math.Max(Cursor / ColumnCount - (VisibleRowCount - 1), 0);
                PersonalY = PersonalRestY - PersonalTopRow * CellSize;
            }
            else
            {
                PersonalTopRow = Math.Min(PersonalTopRow, Math.Max(CellCount / ColumnCount - VisibleRowCount, 0));
            }

            if (Cursor / ColumnCount < PersonalTopRow)
            {
                PersonalTopRow = Cursor / ColumnCount;
            }
            else if (Cursor / ColumnCount > PersonalTopRow + VisibleRowCount - 1)
            {
                PersonalTopRow = Cursor / ColumnCount - (VisibleRowCount - 1);
            }
        }

        /// <summary>
        /// BoardModeChangeKey: L1 and R1 turn the page, wrapping. True when it turned.
        /// </summary>
        protected bool UpdatePageKeys(int PadBits)
        {
            int Step = 0;
            if ((PadBits & PadL1) != 0)
            {
                Step = -1;
            }
            else if ((PadBits & PadR1) != 0)
            {
                Step = 1;
            }

            if (Step == 0)
            {
                return false;
            }

            Page = (Page + Step + PageCount) % PageCount;
            if (Side == Sides.Personal)
            {
                LimitPersonalCursor();
            }

            SoundToPlay = DungeonSoundNumbers.MenuCursor;
            return true;
        }

        /// <summary>
        /// PersonalBoardKeySub: the player's board's arrows, Right past the last column to the trash and Left back. True when Left leaves
        /// the board from its first column.
        /// </summary>
        protected bool MovePersonalCursor(int PadBits)
        {
            int CellCount = GetCellCount(Page);
            bool IsBoardLeft = false;
            if ((PadBits & PadUp) != 0 && !IsTrashSelected)
            {
                if (Cursor >= ColumnCount)
                {
                    Cursor -= ColumnCount;
                }
            }
            else if ((PadBits & PadDown) != 0 && !IsTrashSelected)
            {
                if (Cursor < CellCount - ColumnCount)
                {
                    Cursor += ColumnCount;
                }
            }
            else if ((PadBits & PadRight) != 0 && !IsTrashSelected)
            {
                if (Cursor % ColumnCount < ColumnCount - 1)
                {
                    ++Cursor;
                }
                else
                {
                    IsTrashSelected = true;
                    SoundToPlay = DungeonSoundNumbers.MenuCursor;
                }
            }
            else if ((PadBits & PadLeft) != 0)
            {
                if (IsTrashSelected)
                {
                    IsTrashSelected = false;
                    SoundToPlay = DungeonSoundNumbers.MenuCursor;
                }
                else if (Cursor % ColumnCount == 0)
                {
                    IsBoardLeft = true;
                }
                else
                {
                    --Cursor;
                }
            }

            LimitPersonalCursor();
            return IsBoardLeft;
        }

        /// <summary>
        /// Cross on the trash: always the refusal sound; a held thing of the player's that he may throw away is gone.
        /// </summary>
        protected void PressTrash(bool CanThrowShopGood)
        {
            SoundToPlay = DungeonSoundNumbers.MenuRefuse;
            if (Held == null || (HeldState == ShopGoodState && !CanThrowShopGood))
            {
                return;
            }

            bool IsThrowable = true;
            if (Held.Kind == ShopGoods.GoodsKinds.Item)
            {
                IsThrowable = !Held.Item.Definition.HasKind(Item.ItemKinds.Kept);
            }
            else if (Held.Kind == ShopGoods.GoodsKinds.Weapon)
            {
                IsThrowable = IsEnableCharge(Held);
            }

            if (IsThrowable)
            {
                IsTrashThrowing = true;
                TrashFrame = 0;
                Held = null;
                HeldState = EmptyState;
            }
        }

        /// <summary>
        /// Whether the held thing may go into a cell of the player's board: its own page, not a cell kept for the quick-use copies, a
        /// weapon only in its owner's row.
        /// </summary>
        protected bool CanDropInPersonalCell(int Cell)
        {
            return Held == null || (Held.Page == Page && !IsReservedCell(Page, Cell)
                && !(Page == PageWeapons && Held.Weapon.Definition.Owner != Cell / WeaponRowCells));
        }

        /// <summary>
        /// The square key: the item page sorted from the next category on, or the attachments sorted.
        /// </summary>
        protected void SortPersonalPage()
        {
            if (Page == PageItems)
            {
                Pack.SortItems(NextSortCategory);
                int CategoryCount = (int)Item.ItemCategories.Rotten + 1;
                NextSortCategory = (Item.ItemCategories)(((int)NextSortCategory + 1) % CategoryCount);
            }
            else if (Page == PageAttachments)
            {
                Pack.SortAttachments();
            }

            SoundToPlay = DungeonSoundNumbers.MenuConfirm;
        }

        /// <summary>
        /// The held thing back to the first free cell of its page on the player's board; nothing happens without one.
        /// </summary>
        protected void ReturnHeldToFreeCell()
        {
            if (Held == null)
            {
                return;
            }

            int Space = GetBoardSpace(Held);
            if (Space == NoCell)
            {
                return;
            }

            SetCell(Held.Page, Space, Held);
            Held = null;
            HeldState = EmptyState;
        }

        #endregion

        #region Ticks

        /// <summary>
        /// A shop tick: the pressed keys as Pad bits. True once the shop has faded out.
        /// </summary>
        public bool Update(int PadBits)
        {
            if (IsClosed)
            {
                return true;
            }

            ++VibeTicks;
            BracketPhase = (BracketPhase + 1) % BracketCycle;
            if (TalkMode != TalkModes.None && TalkMode != TalkModes.Goodbye)
            {
                ++StepCount;
            }
            else
            {
                StepCount = 0;
            }

            int OldCursor = Cursor;
            int OldPage = Page;
            bool IsDone = UpdateFade();
            if (!IsDone && !IsFading)
            {
                UpdateTalk(PadBits);
            }

            if ((Page != OldPage || Cursor != OldCursor) && TalkMode == TalkModes.None && SoundToPlay < 0)
            {
                SoundToPlay = DungeonSoundNumbers.MenuCursor;
            }

            StepBoards();
            Keeper.Update(GetKeeperLine(), PadBits != 0, (PadBits & (PadCross | PadCircle)) != 0, TalkMode == TalkModes.None, IsFading);
            Keeper.PlaceBubble();
            if (IsDone)
            {
                Close();
            }

            return IsDone;
        }

        /// <summary>
        /// FADE_IN and FADE_OUT: the shop's alpha steps 8 a tick; the fade in ends on its 21st tick, the fade out on its 27th, which ends
        /// the shop.
        /// </summary>
        private bool UpdateFade()
        {
            if (TalkMode == TalkModes.FadeIn)
            {
                Alpha = Math.Min(Alpha + AlphaStep, FullAlpha);
                if (StepCount > FadeInTicks && Alpha >= FullAlpha)
                {
                    TalkMode = TalkModes.Greeting;
                    Keeper.Window.IsPageArrowShown = true;
                }
            }
            else if (TalkMode == TalkModes.FadeOut)
            {
                Alpha = Math.Max(Alpha - AlphaStep, 0);
                if (StepCount > FadeOutTicks && Alpha <= 0)
                {
                    OnFadedOut();
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// What the shop does once faded out, before it closes.
        /// </summary>
        protected virtual void OnFadedOut()
        {
        }

        /// <summary>
        /// The talk mode's keys, or the shopping keys in mode NONE.
        /// </summary>
        protected abstract void UpdateTalk(int PadBits);

        /// <summary>
        /// GetNowMasterMsgNo2: the keeper's line for the shop's state.
        /// </summary>
        public abstract int GetKeeperLine();

        protected void SetTalk(TalkModes NewTalkMode, bool StartsTalking)
        {
            TalkMode = NewTalkMode;
            if (StartsTalking)
            {
                Keeper.StartTalking();
            }
            else
            {
                Keeper.StopTalking();
            }
        }

        /// <summary>
        /// The boards ease toward their rows, the trash plays its throw, the flying icon moves a quarter of the way a tick (each axis snapping
        /// within 4) and lands.
        /// </summary>
        protected virtual void StepBoards()
        {
            PersonalY += (PersonalRestY - PersonalTopRow * CellSize - PersonalY) / 4f;
            if (IsTrashThrowing)
            {
                ++TrashFrame;
                if (TrashFrame > TrashAnimationTicks - 1)
                {
                    IsTrashThrowing = false;
                    TrashFrame = 0;
                }
            }

            if (FlyingGoods == null)
            {
                return;
            }

            Vector2 Target = GetFlyTarget();
            FlyingPosition.X += (int)((Target.X - (int)FlyingPosition.X) / 4f);
            FlyingPosition.Y += (int)((Target.Y - (int)FlyingPosition.Y) / 4f);
            bool IsXDone = Math.Abs((int)(FlyingPosition.X - Target.X)) < FlySnap;
            bool IsYDone = Math.Abs((int)(FlyingPosition.Y - Target.Y)) < FlySnap;
            if (IsXDone)
            {
                FlyingPosition.X = Target.X;
            }

            if (IsYDone)
            {
                FlyingPosition.Y = Target.Y;
            }

            if (IsXDone && IsYDone)
            {
                LandFlyingGoods();
            }
        }

        /// <summary>
        /// Where the flying icon lands: its cell on the player's board (or, for the storage, on the shop's).
        /// </summary>
        protected virtual Vector2 GetFlyTarget()
        {
            int Icon = FlyingCell - PersonalTopRow * ColumnCount;
            return new Vector2((Icon % ColumnCount) * CellSize + PersonalIconX, (Icon / ColumnCount) * CellSize + FlyTargetY);
        }

        /// <summary>
        /// The flying thing written into its cell.
        /// </summary>
        protected virtual void LandFlyingGoods()
        {
            if (FlyingGoods == null)
            {
                return;
            }

            SetCell(FlyingGoods.Page, FlyingCell, FlyingGoods);
            FlyingGoods = null;
            FlyingCell = NoCell;
        }

        /// <summary>
        /// Starts a thing flying to a cell of the player's board from a point; one landing off the board's shown rows lands at once.
        /// </summary>
        protected void StartFlying(ShopGoods Goods, int Cell, Vector2 Start, bool IsToStock, int TopRow)
        {
            LandFlyingGoods();
            FlyingGoods = Goods;
            FlyingCell = Cell;
            IsFlyingToStock = IsToStock;
            FlyingPosition = Start;
            int Icon = Cell - TopRow * ColumnCount;
            if (Icon < 0 || Icon >= VisibleRowCount * ColumnCount)
            {
                LandFlyingGoods();
            }
        }

        #endregion

        #region Drawing

        /// <summary>
        /// The 2D part under the keeper: the darkened game, the boards (DrawBoards), the cursor and the help window.
        /// </summary>
        public void Draw(CustomSpriteBatch g)
        {
            int Bright = DimBrightness;
            if (TalkMode == TalkModes.FadeIn)
            {
                Bright = FullAlpha - StepCount * FadeStep;
            }
            else if (TalkMode == TalkModes.FadeOut)
            {
                Bright = DimBrightness + StepCount * FadeOutBrightStep;
            }

            Bright = Math.Min(Math.Max(Bright, DimBrightness), FullAlpha);
            Interface.FillBox(g, 0, 0, BrightSkyInterface.ScreenWidth, BrightSkyInterface.ScreenHeight,
                BrightSkyInterface.GetColor(0, 0, 0, FullAlpha - Bright));

            DrawPersonalBoard(g);
            DrawTrash(g);
            Interface.DrawMoneyBoard(g, 0x163, MoneyY, Player.Money, BrightSkyInterface.FullIntensity);
            DrawBoards(g);
            Interface.DrawHelpWindow(g, HelpWindowX, HelpWindowY, 15.6f, 2.7f, BrightSkyInterface.FullIntensity);
        }

        /// <summary>
        /// The shop's own boards, arrows, flying icon, cursor and tickets.
        /// </summary>
        protected abstract void DrawBoards(CustomSpriteBatch g);

        /// <summary>
        /// What comes over the keeper: the help text, the plate and question (DrawOverKeeper), the keeper's balloon, then the fade.
        /// </summary>
        public void DrawOver(CustomSpriteBatch g)
        {
            DrawHelpText(g);
            DrawOverKeeper(g);
            if (Keeper.IsBubbleShown(IsFading))
            {
                Keeper.Bubble.Draw(g);
                if (Keeper.Bubble.IsGrown)
                {
                    Keeper.Window.DrawText(g, Interface, Keeper.Bubble.TextX, Keeper.Bubble.TextY, Keeper.Bubble.TextColumns, Keeper.Bubble.TextRows,
                        GaijiFont.ShopBalloonStyle);
                }
            }

            int Overlay = 0;
            if (TalkMode == TalkModes.FadeIn)
            {
                Overlay = FullAlpha - StepCount * FadeStep;
            }
            else if (TalkMode == TalkModes.FadeOut)
            {
                Overlay = DimBrightness + StepCount * FadeStep;
            }

            Overlay = Math.Min(Math.Max(Overlay, 0), FullAlpha);
            if (Overlay > 0)
            {
                Interface.FillBox(g, 0, 0, BrightSkyInterface.ScreenWidth, BrightSkyInterface.ScreenHeight, BrightSkyInterface.GetColor(0, 0, 0, Overlay));
            }
        }

        protected abstract void DrawOverKeeper(CustomSpriteBatch g);

        /// <summary>
        /// The keeper's balloon picture, made before the 2D pass.
        /// </summary>
        public void RenderBubble(GraphicsDevice Device)
        {
            if (Keeper.IsBubbleShown(IsFading))
            {
                Keeper.Bubble.Render(Device, Interface.BalloonPaperSheet);
            }
        }

        protected void DrawClipped(CustomSpriteBatch g, Texture2D Sheet, int X, int Y, int U, int V, int Width, int Height, Color SpriteColor)
        {
            int Top = Math.Max(Y, ClipTop);
            int Bottom = Math.Min(Y + Height, ClipBottom);
            if (Bottom <= Top)
            {
                return;
            }

            g.Draw(Sheet, new Rectangle(X, Top, Width, Bottom - Top), new Rectangle(U, V + Top - Y, Width, Bottom - Top), SpriteColor);
        }

        /// <summary>
        /// DrawIconParts within the boards' window; one cut by its edge shows faded.
        /// </summary>
        protected void DrawGoodsClipped(CustomSpriteBatch g, ShopGoods Goods, int X, int Y)
        {
            if (Y < ClipTop - 31 || Y > ClipBottom - 1)
            {
                return;
            }

            if (Y >= ClipTop && Y + BrightSkyInterface.IconSize <= ClipBottom)
            {
                Goods.DrawIcon(g, Interface, X, Y, BrightSkyInterface.FullIntensity);
            }
            else
            {
                Goods.DrawIcon(g, Interface, X, Y, BrightSkyInterface.FullIntensity / 2);
            }
        }

        /// <summary>
        /// DrawPerBoardDraw: rows of five cells from Y, shaded across, clipped to the board's window, the weapon page's characters parted.
        /// </summary>
        protected void DrawCells(CustomSpriteBatch g, Texture2D Sheet, int CellCount, int X, float Y, bool IsWeaponPage)
        {
            int RowCount = (CellCount + ColumnCount - 1) / ColumnCount;
            for (int R = 0; R < RowCount; ++R)
            {
                int RowY = (int)Y + R * CellSize;
                if (RowY > ClipBottom)
                {
                    break;
                }

                if (IsWeaponPage && R > 0 && R % 2 == 0)
                {
                    for (int C = 0; C < ColumnCount; ++C)
                    {
                        DrawClipped(g, Sheet, X - 4 + C * CellSize, RowY - 8, 0x20, 0x3C, CellSize, 0x10, GetShade(C));
                    }
                }

                for (int C = 0; C < ColumnCount && R * ColumnCount + C < CellCount; ++C)
                {
                    DrawClipped(g, Sheet, X + C * CellSize, RowY, 0x20, 0x14, CellSize, CellSize, GetShade(C));
                }
            }
        }

        private static Color GetShade(int Column)
        {
            int Shade = ArrayCellShade[Column];
            return BrightSkyInterface.GetColor(Shade, Shade, Shade, FullAlpha);
        }

        /// <summary>
        /// The player's board: its cells and icons (the cells kept for quick-use copies marked, the held weapons framed), its tabs, frame,
        /// scroll bar and count.
        /// </summary>
        private void DrawPersonalBoard(CustomSpriteBatch g)
        {
            int CellCount = GetCellCount(Page);
            DrawCells(g, Interface.PersonalBoardSheet, CellCount, PersonalCellX, PersonalY, Page == PageWeapons);
            int IconStartX = PersonalIconX;
            if (Page == PageAttachments)
            {
                IconStartX += 2;
            }
            else if (Page == PageWeapons)
            {
                IconStartX += 4;
            }

            for (int C = 0; C < CellCount; ++C)
            {
                int X = IconStartX + (C % ColumnCount) * CellSize;
                int Y = (int)PersonalY + 6 + (C / ColumnCount) * CellSize;
                ShopGoods Goods = GetCell(Page, C);
                if (Goods != null)
                {
                    DrawGoodsClipped(g, Goods, X, Y);
                    if (Page == PageWeapons && IsEquipped(Goods) && ArrayJoined[C / WeaponRowCells])
                    {
                        DrawClipped(g, Interface.PersonalBoardSheet, X - 2, Y - 4, 0x114, 0xC0, CellSize, CellSize, Color.White);
                    }
                }
                else if (IsReservedCell(Page, C))
                {
                    DrawClipped(g, Interface.PersonalBoardSheet, X, Y, 0x13C, 0xC0, BrightSkyInterface.IconSize, BrightSkyInterface.IconSize, Color.White);
                }
            }

            DrawTabs(g, Interface.PersonalBoardSheet, PersonalX, true);
            DrawFrame(g, Interface.PersonalBoardSheet, PersonalX);
            DrawScrollBar(g, Interface.PersonalBoardSheet, PersonalX, CellCount, PersonalTopRow);
            DrawPersonalCount(g, CellCount);
        }

        /// <summary>
        /// PersonalBoardTagDraw: the other pages' tabs, then the page's, and its label when asked.
        /// </summary>
        protected void DrawTabs(CustomSpriteBatch g, Texture2D Sheet, int X, bool IsLabelShown)
        {
            int[] ArrayLabelWidth = { 0x34, 0x45, 0x4E };
            int[] ArrayLabelU = { 0, 0x34, 0x79 };
            int[] ArrayLabelOffset = { 2, -8, -16 };
            int TabY = BoardTop - 0x30 + 2;
            for (int T = 0; T < PageCount; ++T)
            {
                if (T != Page)
                {
                    Interface.DrawStretchedSprite(g, Sheet, new Rectangle(X, TabY, 0x100, 0x2F), 0x100, T * 0x30, 0x100, 0x30, Color.White);
                }
            }

            Interface.DrawStretchedSprite(g, Sheet, new Rectangle(X, TabY, 0x100, 0x2F), 0x100, Page * 0x30, 0x100, 0x30, Color.White);
            if (IsLabelShown)
            {
                Interface.DrawSprite(g, Sheet, X + 0x12 + Page * 0x44 + ArrayLabelOffset[Page], BoardTop - 0x4C + 1, ArrayLabelU[Page], 0xC0,
                    ArrayLabelWidth[Page], 0x1B);
            }
        }

        /// <summary>
        /// PersonalBoardDrawWaku: a board's frame, the top strip 0x13 high (NTSC).
        /// </summary>
        protected void DrawFrame(CustomSpriteBatch g, Texture2D Sheet, int X)
        {
            Interface.DrawStretchedSprite(g, Sheet, new Rectangle(X, BoardTop + 1, 0x14, 0xBF), 0, 0, 0x14, 0xC0, Color.White);
            Interface.DrawStretchedSprite(g, Sheet, new Rectangle(X + 0x14, BoardTop + 1, 0xC8, 0x13), 0x14, 0, 0xC8, 0x14, Color.White);
            Interface.DrawStretchedSprite(g, Sheet, new Rectangle(X + 0xDC, BoardTop + 1, 0x24, 0xBF), 0xDC, 0, 0x24, 0xC0, Color.White);
            Interface.DrawStretchedSprite(g, Sheet, new Rectangle(X + 0x14, BoardTop + 0xA1, 0xC8, 0x1F), 0x14, 0xA0, 0xC8, 0x20, Color.White);
        }

        /// <summary>
        /// PersonalBoardScrlBarDraw: the bar's length from the rows, its place from the top row.
        /// </summary>
        protected void DrawScrollBar(CustomSpriteBatch g, Texture2D Sheet, int X, int CellCount, int TopRow)
        {
            int Rows = Math.Max(CellCount / ColumnCount, 1);
            int Length = (int)(456f / Rows - 8f);
            if (Length > 114)
            {
                Length = 0x69;
            }

            int BarX = X + 0xE8;
            int BarY = BoardTop + 0x16 + 114 * TopRow / Rows;
            Interface.DrawSprite(g, Sheet, BarX, BarY, 0xAE, 0x14, 8, 4);
            Interface.DrawStretchedSprite(g, Sheet, new Rectangle(BarX, BarY + 4, 8, Length + 1), 0xAE, 0x18, 8, 4, Color.White);
            Interface.DrawSprite(g, Sheet, BarX, BarY + 4 + Length, 0xAE, 0x1C, 8, 4);
        }

        /// <summary>
        /// PersonalBoardMaxDraw: the page's capacity and what it holds, held one included, in the overflow digits past the capacity.
        /// </summary>
        private void DrawPersonalCount(CustomSpriteBatch g, int CellCount)
        {
            int Used = 0;
            if (Page == PageItems)
            {
                Used = Pack.HeldCount;
            }
            else if (Page == PageAttachments)
            {
                Used = Pack.AttachmentCount;
            }
            else
            {
                for (int C = 0; C < CharacterCount; ++C)
                {
                    if (ArrayStock[C] != null)
                    {
                        Used += ArrayStock[C].Count;
                    }
                }
            }

            if (Held != null && Held.Page == Page)
            {
                ++Used;
            }

            int UsedRow = 0xDC;
            if (Used > CellCount)
            {
                UsedRow = 0xE8;
            }

            Interface.DrawStretchedSprite(g, Interface.PersonalBoardSheet, new Rectangle(PersonalX + 0xD2, BoardTop - 0x28 + 1, 0x30, 0x2F), 0x100, 0x90, 0x30, 0x30,
                Color.White);
            Interface.DrawNumber(g, Interface.PersonalBoardSheet, CellCount, PersonalX + 0xF7, BoardTop - 0xE, 0x90, 0xDC, 12, 12, 1, Color.White);
            Interface.DrawNumber(g, Interface.PersonalBoardSheet, Used, PersonalX + 0xF4, BoardTop - 0x22, 0x90, UsedRow, 12, 12, 1, Color.White);
        }

        /// <summary>
        /// CommonTrushDraw: the trash, lit when chosen, its lid flapping for 16 ticks after a throw.
        /// </summary>
        private void DrawTrash(CustomSpriteBatch g)
        {
            int TrashU = 0x190;
            if (IsTrashSelected && Side == Sides.Personal)
            {
                TrashU = 0x130;
            }

            if (IsTrashThrowing)
            {
                if (TrashFrame <= 3 || TrashFrame > 12)
                {
                    TrashU = 0x160;
                }
                else if (TrashFrame >= 7 && TrashFrame <= 9)
                {
                    TrashU = 0x1C0;
                }
                else
                {
                    TrashU = 0x190;
                }
            }

            Interface.DrawStretchedSprite(g, Interface.PersonalBoardSheet, new Rectangle(0x232, TrashY + 1, 0x30, 0x2F), TrashU, 0x90, 0x30, 0x30, Color.White);
        }

        /// <summary>
        /// ChargeShopLRDraw: the page arrows beside the side's board, bobbing 4 up and down.
        /// </summary>
        protected void DrawPageArrows(CustomSpriteBatch g)
        {
            if (Side == Sides.CheckButton)
            {
                return;
            }

            int Y = (int)(66 + 4 * Math.Sin(Math.PI * ((VibeTicks % 79) - 40) / 40));
            int LeftX = 0x38;
            int RightX = 0x38 + 0xD8;
            if (Side == Sides.Personal)
            {
                LeftX = 0x146;
                RightX = 0x146 + 0xE6;
            }

            Interface.DrawSprite(g, Interface.PersonalBoardSheet, LeftX, Y, 0x62, 0x14, 0x1A, 0x18);
            Interface.DrawSprite(g, Interface.PersonalBoardSheet, RightX, Y, 0x7C, 0x14, 0x1A, 0x18);
        }

        /// <summary>
        /// The flying icon, on its page only.
        /// </summary>
        protected void DrawFlyingGoods(CustomSpriteBatch g)
        {
            if (FlyingGoods != null && FlyingGoods.Page == Page)
            {
                FlyingGoods.DrawIcon(g, Interface, (int)FlyingPosition.X, (int)FlyingPosition.Y, BrightSkyInterface.FullIntensity);
            }
        }

        /// <summary>
        /// ShopCurDraw on a board cell or the trash: the brackets on the cell and the hand easing a quarter of the way toward it, lifted
        /// over a filled cell (IsOverGoods) and carrying the held thing.
        /// </summary>
        protected void DrawCellCursor(CustomSpriteBatch g, bool IsOverGoods, int StockTopRow)
        {
            int X = StockCursorX;
            int TopRow = StockTopRow;
            if (Side == Sides.Personal)
            {
                X = PersonalCursorX;
                TopRow = PersonalTopRow;
            }

            int CursorX = X + (Cursor % ColumnCount) * CellSize;
            int CursorY = CursorBaseY + Math.Min(Math.Max(Cursor / ColumnCount - TopRow, 0), VisibleRowCount - 1) * CellSize;
            if (Side == Sides.Personal && IsTrashSelected)
            {
                CursorX = X + TrashCursorShift;
                CursorY = CursorBaseY + 0x8C;
            }

            Interface.DrawMenuBrackets(g, CursorX + 0x1E, CursorY - 0xA, 0x26, 0x26, BracketPhase, BrightSkyInterface.FullIntensity);
            DrawHand(g, CursorX, CursorY, IsOverGoods);
        }

        protected void DrawHand(CustomSpriteBatch g, int CursorX, int CursorY, bool IsOverGoods)
        {
            int State = 0;
            if (Held != null)
            {
                State = 2;
            }
            else if (IsOverGoods)
            {
                State = 1;
            }

            if (State != 0)
            {
                CursorX += HandHeldShiftX;
                CursorY += HandHeldShiftY;
            }

            HandPosition.X += (CursorX - HandPosition.X) / 4f;
            HandPosition.Y += (CursorY - HandPosition.Y) / 4f;
            if (Held != null)
            {
                Held.DrawIcon(g, Interface, (int)HandPosition.X, (int)HandPosition.Y - 14, BrightSkyInterface.FullIntensity);
            }

            Interface.DrawHand(g, (int)HandPosition.X, (int)HandPosition.Y, VibeTicks, State * 0x20 + 0x40);
        }

        /// <summary>
        /// The help window's text: the thing shown (GetShownGoods), its name and description; or a help message of itemshop.bin.
        /// </summary>
        private void DrawHelpText(CustomSpriteBatch g)
        {
            int HelpMessage = GetHelpMessage();
            if (HelpMessage > 0)
            {
                DrawMessage(g, HelpMessage, HelpTextX, HelpTextY, GaijiFont.ItemStyle, 4);
                return;
            }

            ShopGoods Shown = GetShownGoods();
            if (Shown == null)
            {
                return;
            }

            GaijiTextStyle Style = GaijiFont.ItemStyle;
            Interface.DrawText(g, Shown.Name, HelpTextX, HelpTextY, Style, GaijiFont.Gold, BrightSkyInterface.FullIntensity);
            List<string> ListLine = Interface.Font.FitToWidth(Shown.Description, 250, Style);
            for (int L = 0; L < ListLine.Count && L < 2; ++L)
            {
                Interface.DrawText(g, ListLine[L], HelpTextX, HelpTextY + (L + 1) * Style.CharHeight, Style, BrightSkyInterface.FullIntensity);
            }
        }

        /// <summary>
        /// A message of itemshop.bin the help window shows instead of a thing (the check button's, the trash's), 0 for none.
        /// </summary>
        protected abstract int GetHelpMessage();

        /// <summary>
        /// The thing the help window describes: under the cursor, else the held one.
        /// </summary>
        protected abstract ShopGoods GetShownGoods();

        /// <summary>
        /// A system window of itemshop.bin (CommonMenuMes1, AtoraNameMes): the stay frame 16 left and 14 above the text, as wide and high
        /// as its first page.
        /// </summary>
        protected void DrawMenuWindow(CustomSpriteBatch g, int MessageNumber, int TextX, int TextY)
        {
            DungeonEventMessage Message = GetMenuMessage(MessageNumber);
            if (Message == null || Message.ListPage.Count == 0)
            {
                return;
            }

            GaijiTextStyle Style = GaijiFont.MenuStyle;
            int Columns = 0;
            foreach (DungeonEventLine ActiveLine in Message.ListPage[0])
            {
                Columns = Math.Max(Columns, ActiveLine.Text.Length);
            }

            int LineCount = Math.Max(Message.ListPage[0].Count, 1);
            Interface.DrawWindow(g, TextX - 0x10, TextY - 0xE, Style.CharWidth * Columns + 0x20, Style.CharHeight * LineCount + 0x1C, FullAlpha);
            DrawMessage(g, MessageNumber, TextX, TextY, Style, LineCount);
        }

        private void DrawMessage(CustomSpriteBatch g, int MessageNumber, int X, int Y, GaijiTextStyle Style, int Rows)
        {
            DungeonEventMessage Message = GetMenuMessage(MessageNumber);
            if (Message == null || Message.ListPage.Count == 0)
            {
                return;
            }

            List<DungeonEventLine> ListLine = Message.ListPage[0];
            for (int L = 0; L < ListLine.Count && L < Rows; ++L)
            {
                Interface.DrawText(g, ListLine[L].Text, X, Y + L * Style.CharHeight, Style, BrightSkyInterface.FullIntensity);
            }
        }

        private DungeonEventMessage GetMenuMessage(int MessageNumber)
        {
            if (ArrayMenuMessage == null)
            {
                return null;
            }

            short[] ArrayCode = MonsterScript.ReadMessageCodes(ArrayMenuMessage, 0, MessageNumber);
            if (ArrayCode == null)
            {
                return null;
            }

            return new DungeonEventMessage(ArrayCode);
        }

        #endregion
    }
}
