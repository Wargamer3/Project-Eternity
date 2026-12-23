using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The item menu Triangle opens in the dungeon (MenuItemInit), drawn from its own scripts (menu0.cfg and item.cfg) and pictures, with only
    /// the weapons of the character on the floor in use: the lens frame of the main menu slid to the left (MenuMainFrameDraw, bg16), the bag on
    /// the item board at the right (MenuItemBrdDraw and MenuItemBrdFrameDraw, six cells to a row, five rows in sight), the character's status
    /// panel (Max's form_view00, Monica's form_view01) while the cursor is on its weapons and the weapon panel (form_view1) while it is on a
    /// weapon of the bag, which turns in the lens. Confirm on a weapon of the bag swaps it with the one the character holds of its kind
    /// (EquipDirect). The party's items follow the weapons on the board, with the money board (moneybrd) at the top: Confirm on an item
    /// moves the cursor to the targets of its use (the character, its two weapons) and Confirm there uses it (MenuItemUse); Square puts it
    /// in one of the character's three active slots of its panel, and Square on an active slot puts it back. The command window of the
    /// game (Use, Active, Throw away) is replaced by these two buttons; other characters and build up are refused.
    /// </summary>
    public class ActionItemMenu
    {
        public enum MenuResults { None, Close, Refused, Cursor, Commands, Pick, Place, Drop, TakeBack, Select, Leave }

        /// <summary>
        /// The equipment cursor's places on the character's panel: its two weapons (c_w0, c_w1), its three active slots (c_i0 to c_i2) and,
        /// while an item's target is chosen, the character itself (chr_cur).
        /// </summary>
        public const int EquipmentMainWeapon = 0;
        public const int EquipmentSubWeapon = 1;
        public const int EquipmentFirstActive = 2;
        private const int ActiveSlotCount = 3;
        private const string MoneyFormName = "moneybrd";

        /// <summary>
        /// The counts of the board's items (MenuItemModeItemDraw): the menus' digits, right to left from there in the cell, in the medals'
        /// colour, that of an item held as much as it can be, or plain.
        /// </summary>
        private const string BoardDigitName = "num0";
        private const int BoardCountX = 37;
        private const int BoardCountY = 30;
        private static readonly Color MedalCountColor = BrightSkyInterface.GetColor(0xA4, 0xA4, 0x40, 0x80);
        private static readonly Color FullCountColor = BrightSkyInterface.GetColor(0x52, 0x52, 0x94, 0x80);

        private const int BoardColumns = 6;
        private const int BoardViewLines = 5;
        private const int KomaWidth = 40;
        private const int KomaHeight = 50;
        private const int BoardLeft = 16;
        private const float LensX = 158f;
        private const float LensWeaponRange = 4.2f;
        private const float LensTurnSpeed = 0.01308997f;
        private const float LensProjection = 800f;
        private const float LensFrameWidth = 640f;
        private const float LensFrameHeight = 448f;
        private const string BoardFormName = "itembrd";

        /// <summary>
        /// The carried pile's place shows at half strength; its icon hangs by the hand (have_icon).
        /// </summary>
        private const int CarriedSourceAlpha = 0x40;
        private const int CarriedIconOffset = -12;
        /// <summary>
        /// ItemMenuFormNameTbl: each character's status panel, by its number (Max, Monica).
        /// </summary>
        private static readonly string[] ArrayCharacterFormName = new string[] { "form_view00", "form_view01" };
        private const string WeaponFormName = "form_view1";
        private const string RodFormName = "form_view4";
        private const int RodAbilityCount = 5;

        /// <summary>
        /// Where the hand points an ability of the rod's page from, and no page.
        /// </summary>
        private const int AbilityHandX = -44;
        private const int AbilityHandY = -4;
        public const int NoAbility = -1;
        private const string InAction = "中へ";
        private const string OutAction = "外へ";
        private const string BackgroundSheetName = "bg16";
        private const string BoardSheetName = "mt0";
        private const string CursorSheetName = "mnmain";
        private const string CursorFormName = "cursor0";
        private const string CursorPartName = "cursor0";
        private const string BagCursorOffsetName = "cur_off2";
        private const string EquipmentCursorOffsetName = "cur_off1";
        private const float CursorMoveRate = 2f;

        /// <summary>
        /// The weapon's name: 4 below its form's name place, in ClsMes's default colour (0x80686A6B) on the PS2 scale.
        /// </summary>
        private const int NameLineDrop = 4;

        /// <summary>
        /// GetItemMessageNo(item, 1): an item's text in allmenu.mes is its message number plus 10000, its name on the first line.
        /// </summary>
        private const int DescriptionMessageBase = 10000;
        private const int NameRed = 0x6B;
        private const int NameGreen = 0x6A;
        private const int NameBlue = 0x68;
        private const int NameAlpha = 0x80;

        /// <summary>
        /// menu_long_hand: the hand of mnmain MenuCursorDraw puts at the cursor.
        /// </summary>
        private static readonly Rectangle HandSource = new Rectangle(62, 1, 40, 24);

        /// <summary>
        /// MenuItemBrdFrameDraw's pieces of mt0, and which go where along the top and bottom (frmtbl0) and the sides (frmtbl1).
        /// </summary>
        private static readonly Rectangle[] ArrayFramePiece = { new Rectangle(0, 0, 32, 32), new Rectangle(32, 0, 32, 32), new Rectangle(64, 0, 32, 32),
            new Rectangle(96, 0, 32, 32), new Rectangle(0, 32, 32, 32), new Rectangle(96, 32, 32, 32), new Rectangle(0, 64, 32, 32),
            new Rectangle(96, 64, 32, 32), new Rectangle(0, 96, 32, 32), new Rectangle(32, 96, 32, 32), new Rectangle(64, 96, 32, 32),
            new Rectangle(96, 96, 32, 32) };

        private static readonly int[] ArrayTopBottomPiece = { 0, 1, 2, 1, 2, 1, 2, 3, 8, 9, 10, 9, 10, 9, 10, 11 };
        private static readonly int[] ArraySidePiece = { 4, 6, 4, 6, 4, 5, 7, 5, 7, 5 };
        private static readonly Rectangle KomaSource = new Rectangle(32, 32, 40, 50);
        private static readonly Rectangle ScrollBarTop = new Rectangle(96, 128, 22, 11);
        private static readonly Rectangle ScrollBarMiddle = new Rectangle(96, 138, 22, 4);
        private static readonly Rectangle ScrollBarBottom = new Rectangle(96, 140, 22, 12);
        private static readonly Rectangle ScrollBarCursor = new Rectangle(118, 128, 8, 30);

        /// <summary>
        /// The weapon panel's numbers (WepStatusInfoStatusVolStrTable): attack, durable, then the eight elements.
        /// </summary>
        private static readonly string[] ArrayStatusPart = { "st0", "st1", "el0", "el1", "el2", "el3", "el4", "el5", "el6", "el7" };

        private readonly BrightSky2Interface Interface;
        private readonly MenuLayout Layout;
        private readonly Dictionary<string, Texture2D> DicSheetByName;
        private readonly MenuMessageBank Messages;
        private readonly Dictionary<string, int> DicNumberByPart;
        private readonly Dictionary<string, int> DicWidthByPart;
        private readonly Dictionary<string, int> DicIconByPart;
        private readonly Dictionary<string, Texture2D> DicIconSheetByPart;
        private readonly List<string> ListHiddenPart;
        private readonly Vector3 LensCamera;
        private readonly Vector3 LensReference;
        private readonly Vector3 LensWeaponPosition;

        private Vector2 BoardPosition;
        private Vector2 CharacterFormPosition;
        private string CharacterFormName;
        private Vector2 WeaponFormPosition;
        private Vector2 MoneyFormPosition;
        private float BoardScrollY;
        private float ScrollBarY;
        private float ScrollCursorLength;
        private int TopLine;
        private int Counter;
        private Vector2 CursorPosition;
        private float LensTurn;

        public bool IsOpen;
        public int Cursor;
        public bool IsOnEquipment;
        public int EquipmentCursor;

        public bool IsOnActiveSlot
        {
            get
            {
                return IsOnEquipment && EquipmentCursor >= EquipmentFirstActive;
            }
        }

        /// <summary>
        /// The rod's ability the hand is on while its points are given (NoAbility outside), and the text told then.
        /// </summary>
        public int RodAbility;
        public string RodText;

        /// <summary>
        /// have_item: the bag slot of the pile carried on the cursor (-1 for none) and its item, whose icon the hand holds; the pile stays in its slot,
        /// faded, until it is put down.
        /// </summary>
        public int CarriedSlot;
        public DarkCloud2ItemInfo CarriedInfo;

        /// <summary>
        /// CItemSelect (_GOTO_USE_ITEM): the board only chooses an item, Confirm on it gives Select; the character's panel is not reached.
        /// </summary>
        public bool IsSelecting;

        /// <summary>
        /// The board of a shop's bag side: Confirm on a weapon or an item gives Select, Left off the first column gives Leave.
        /// </summary>
        public bool IsShopping;

        /// <summary>
        /// Where the board's cursor points on the screen, for the command window.
        /// </summary>
        public Point CursorPlace
        {
            get
            {
                return new Point((int)CursorPosition.X, (int)CursorPosition.Y);
            }
        }

        public ActionItemMenu(GraphicsDevice Device, BrightSky2Interface Interface, List<string> ListLoadError)
        {
            this.Interface = Interface;
            Layout = new MenuLayout();
            DicSheetByName = new Dictionary<string, Texture2D>();
            DicNumberByPart = new Dictionary<string, int>();
            DicWidthByPart = new Dictionary<string, int>();
            DicIconByPart = new Dictionary<string, int>();
            DicIconSheetByPart = new Dictionary<string, Texture2D>();
            ListHiddenPart = new List<string>();

            string[] ArrayScript = { BrightSky2Content.CommonMenuScriptName, BrightSky2Content.ItemMenuScriptName };
            foreach (string ScriptName in ArrayScript)
            {
                string ScriptPath = BrightSky2Content.DataPath + BrightSky2Content.MenuDataFolder + ScriptName;
                if (System.IO.File.Exists(ScriptPath))
                {
                    Layout.AddScript(System.Text.CodePagesEncodingProvider.Instance.GetEncoding(932).GetString(System.IO.File.ReadAllBytes(ScriptPath)));
                }
                else
                {
                    ListLoadError.Add("Missing " + ScriptPath);
                }
            }

            string[] ArraySheet = { "item0", "mt0", "mnmain", "menueff0", BackgroundSheetName };
            foreach (string SheetName in ArraySheet)
            {
                DicSheetByName[SheetName] = BrightSky2Interface.LoadSheet(Device, BrightSky2Content.GetTexturePath(BrightSky2Content.MenuTextureFolder, SheetName),
                    ListLoadError);
            }

            DicSheetByName["itemicon"] = Interface.ItemIconSheet;
            Messages = new MenuMessageBank(BrightSky2Content.DataPath + BrightSky2Content.MenuDataFolder + BrightSky2Content.MenuMessageName, Interface.Font,
                ListLoadError);
            LensCamera = new Vector3(0f, 0f, 100f);
            LensReference = new Vector3(0f, 0f, -100f);
            LensWeaponPosition = new Vector3(-16f, 7.5f, -10f);
            CharacterFormName = ArrayCharacterFormName[0];
            RodAbility = NoAbility;
            RodText = string.Empty;
            Close();
        }

        /// <summary>
        /// MenuItemInit for a character (its number picks its status panel): the forms where their scripts put them, the cursor on the bag's
        /// first cell.
        /// </summary>
        public void Open(int CharacterNumber)
        {
            CharacterFormName = ArrayCharacterFormName[0];
            if (CharacterNumber >= 0 && CharacterNumber < ArrayCharacterFormName.Length)
            {
                CharacterFormName = ArrayCharacterFormName[CharacterNumber];
            }

            IsOpen = true;
            Cursor = 0;
            TopLine = 0;
            IsOnEquipment = false;
            EquipmentCursor = 0;
            CarriedSlot = -1;
            CarriedInfo = null;
            IsSelecting = false;
            IsShopping = false;
            Counter = 0;
            LensTurn = 0f;
            BoardPosition = GetStart(BoardFormName);
            CharacterFormPosition = GetStart(CharacterFormName);
            WeaponFormPosition = GetStart(WeaponFormName);
            MoneyFormPosition = GetStart(MoneyFormName);
            BoardScrollY = GetBoardTop(0);
            CursorPosition = GetCursorTarget();
            ScrollBarY = 0f;
            ScrollCursorLength = 256f;
        }

        public void Close()
        {
            IsOpen = false;
        }

        /// <summary>
        /// The board as a shop shows it, without the rest of the menu.
        /// </summary>
        public void OpenShop()
        {
            Open(0);
            IsOpen = false;
            IsShopping = true;
        }

        /// <summary>
        /// The row in sight the cursor is on, from 0.
        /// </summary>
        public int ShownRow
        {
            get
            {
                return Cursor / BoardColumns - TopLine;
            }
        }

        /// <summary>
        /// The cursor comes onto the board from its left, on a row in sight.
        /// </summary>
        public void EnterBoard(int Row)
        {
            Cursor = (TopLine + Math.Min(Row, BoardViewLines - 1)) * BoardColumns;
            CursorPosition = GetCursorTarget();
        }

        /// <summary>
        /// One frame of the board while the cursor is elsewhere.
        /// </summary>
        public void StepBoard(int EntryCount)
        {
            ++Counter;
            SlideForms(Math.Max(1, (EntryCount + BoardColumns - 1) / BoardColumns));
        }

        /// <summary>
        /// GetPosMenuItemBrdKoma: the corner of the cell under the cursor.
        /// </summary>
        public Point GetCursorCell()
        {
            return new Point((int)BoardPosition.X + BoardLeft + (Cursor % BoardColumns) * KomaWidth,
                (int)(GetBoardTop(TopLine) + (Cursor / BoardColumns) * KomaHeight));
        }

        /// <summary>
        /// The board of a shop with the party's weapons and items, and its money board.
        /// </summary>
        public void DrawShopBoard(CustomSpriteBatch g, List<OwnedWeapon> ListWeapon, PartyBag Bag, DarkCloud2ItemTable ItemTable, bool IsMoneyShown)
        {
            DrawBoard(g, ListWeapon, Bag, GetBoardItems(Bag), ItemTable);
            if (!IsMoneyShown)
            {
                return;
            }

            DicNumberByPart.Clear();
            DicNumberByPart["num"] = Bag.Money;
            Interface.BeginMenu(g, false, Rectangle.Empty);
            DrawForm(g, Layout.GetForm(MoneyFormName), MoneyFormPosition);
            g.End();
        }

        /// <summary>
        /// The hand on the board, with the pile it carries.
        /// </summary>
        public void DrawShopCursor(CustomSpriteBatch g)
        {
            Interface.BeginMenu(g, false, Rectangle.Empty);
            DrawCursor(g);
            g.End();
        }

        private Vector2 GetStart(string FormName)
        {
            MenuForm ActiveForm = Layout.GetForm(FormName);
            if (ActiveForm == null)
            {
                return Vector2.Zero;
            }

            return ActiveForm.StartPosition;
        }

        /// <summary>
        /// MenuItemBrdUnderBrdPosY_Next: the first row of the bag, raised 50 for each row scrolled away.
        /// </summary>
        private float GetBoardTop(int Line)
        {
            return BoardPosition.Y + 26f - KomaHeight * Line;
        }

        /// <summary>
        /// One frame of the menu (CMenuItemInfo::PushKey): the keys (cursor, Confirm for the command window or to put the carried pile down,
        /// Square to pick a pile up (TAKE_ALL) or to take back an active item, Cancel or Triangle to put the carried pile back or to leave,
        /// L1 and R1 for the pages it does not have) and the forms sliding toward their places. The board holds WeaponCount weapons, then
        /// ItemCount items; HasActiveSlots tells whether the character has active slots.
        /// </summary>
        public MenuResults Update(int WeaponCount, int ItemCount, bool HasActiveSlots, bool IsLeftPressed, bool IsRightPressed, bool IsUpPressed,
            bool IsDownPressed, bool IsConfirmPressed, bool IsCancelPressed, bool IsPagePressed, bool IsSquarePressed)
        {
            ++Counter;
            LensTurn += LensTurnSpeed;
            MenuResults Result = MenuResults.None;
            int BagCount = WeaponCount + ItemCount;
            int LineCount = Math.Max(1, (BagCount + BoardColumns - 1) / BoardColumns);

            if (IsCancelPressed)
            {
                if (CarriedSlot >= 0)
                {
                    return MenuResults.Drop;
                }

                return MenuResults.Close;
            }

            if (IsPagePressed)
            {
                Result = MenuResults.Refused;
            }

            if (IsOnEquipment)
            {
                Result = UpdateEquipment(HasActiveSlots, IsLeftPressed, IsRightPressed, IsUpPressed, IsDownPressed, IsConfirmPressed, IsSquarePressed, Result);
            }
            else
            {
                int OldCursor = Cursor;
                if (IsUpPressed)
                {
                    Cursor -= BoardColumns;
                }
                else if (IsDownPressed)
                {
                    Cursor += BoardColumns;
                }
                else if (IsRightPressed && Cursor % BoardColumns != BoardColumns - 1)
                {
                    ++Cursor;
                }
                else if (IsLeftPressed)
                {
                    if (Cursor % BoardColumns == 0 && IsShopping && CarriedSlot < 0)
                    {
                        Result = MenuResults.Leave;
                    }
                    else if (Cursor % BoardColumns == 0 && (IsSelecting || IsShopping))
                    {
                        Result = MenuResults.Refused;
                    }
                    else if (Cursor % BoardColumns == 0)
                    {
                        IsOnEquipment = true;
                        Result = MenuResults.Cursor;
                    }
                    else
                    {
                        --Cursor;
                    }
                }

                while (Cursor < 0)
                {
                    Cursor += BoardColumns;
                }

                while (Cursor >= LineCount * BoardColumns)
                {
                    Cursor -= BoardColumns;
                }

                if (OldCursor != Cursor)
                {
                    Result = MenuResults.Cursor;
                }

                int CursorLine = Cursor / BoardColumns;
                if (CursorLine < TopLine)
                {
                    TopLine = CursorLine;
                }

                if (CursorLine >= TopLine + BoardViewLines)
                {
                    TopLine = CursorLine - BoardViewLines + 1;
                }

                if (IsSelecting)
                {
                    if (IsConfirmPressed && Cursor >= WeaponCount && Cursor < BagCount)
                    {
                        Result = MenuResults.Select;
                    }
                    else if (IsConfirmPressed)
                    {
                        Result = MenuResults.Refused;
                    }
                }
                else if ((IsConfirmPressed || IsSquarePressed) && CarriedSlot >= 0)
                {
                    Result = MenuResults.Place;
                }
                else if (IsConfirmPressed)
                {
                    if (Cursor < BagCount && IsShopping)
                    {
                        Result = MenuResults.Select;
                    }
                    else if (Cursor < BagCount)
                    {
                        Result = MenuResults.Commands;
                    }
                    else
                    {
                        Result = MenuResults.Refused;
                    }
                }
                else if (IsSquarePressed)
                {
                    if (Cursor >= WeaponCount && Cursor < BagCount)
                    {
                        Result = MenuResults.Pick;
                    }
                    else
                    {
                        Result = MenuResults.Refused;
                    }
                }
            }

            SlideForms(LineCount);
            return Result;
        }

        /// <summary>
        /// The cursor on the character's panel: up and down between its weapons and its active slots, left and right along them, right off
        /// the last back to the board; Square on an active slot takes its item back, and on a rod
        /// its bait.
        /// </summary>
        private MenuResults UpdateEquipment(bool HasActiveSlots, bool IsLeftPressed, bool IsRightPressed, bool IsUpPressed, bool IsDownPressed,
            bool IsConfirmPressed, bool IsSquarePressed, MenuResults Result)
        {
            bool IsOnActive = EquipmentCursor >= EquipmentFirstActive;
            if ((IsUpPressed || IsDownPressed) && HasActiveSlots)
            {
                if (IsOnActive)
                {
                    EquipmentCursor = Math.Min(EquipmentCursor - EquipmentFirstActive, EquipmentSubWeapon);
                }
                else
                {
                    EquipmentCursor = EquipmentFirstActive + EquipmentCursor;
                }

                return MenuResults.Cursor;
            }

            if (IsUpPressed || IsDownPressed)
            {
                EquipmentCursor = EquipmentSubWeapon - EquipmentCursor;
                return MenuResults.Cursor;
            }

            int RowEnd = EquipmentSubWeapon;
            int RowStart = EquipmentMainWeapon;
            if (IsOnActive)
            {
                RowStart = EquipmentFirstActive;
                RowEnd = EquipmentFirstActive + ActiveSlotCount - 1;
            }

            if (IsRightPressed)
            {
                if (EquipmentCursor >= RowEnd)
                {
                    IsOnEquipment = false;
                }
                else
                {
                    ++EquipmentCursor;
                }

                return MenuResults.Cursor;
            }

            if (IsLeftPressed && EquipmentCursor > RowStart)
            {
                --EquipmentCursor;
                return MenuResults.Cursor;
            }

            if (IsConfirmPressed)
            {
                if (IsOnActive && CarriedSlot >= 0)
                {
                    return MenuResults.Place;
                }

                return MenuResults.Refused;
            }

            if (IsSquarePressed)
            {
                if (IsOnActive && CarriedSlot >= 0)
                {
                    return MenuResults.Place;
                }

                if (IsOnActive || EquipmentCursor == EquipmentMainWeapon)
                {
                    return MenuResults.TakeBack;
                }

                return MenuResults.Refused;
            }

            return Result;
        }

        /// <summary>
        /// The forms sliding toward their places and the board scrolling to the cursor's line.
        /// </summary>
        private void SlideForms(int LineCount)
        {
            BoardPosition = Slide(BoardFormName, BoardPosition, InAction);
            MoneyFormPosition = Slide(MoneyFormName, MoneyFormPosition, InAction);
            BoardScrollY += (GetBoardTop(TopLine) - BoardScrollY) / 4f;
            float HiddenLines = Math.Max(1f, LineCount - BoardViewLines);
            ScrollCursorLength = 256f / HiddenLines;
            float ScrollBarNext = (252f - ScrollCursorLength) * Math.Min(TopLine, HiddenLines) / HiddenLines;
            ScrollBarY += (ScrollBarNext - ScrollBarY) / 4f;

            if (IsOnEquipment)
            {
                CharacterFormPosition = Slide(CharacterFormName, CharacterFormPosition, InAction);
                WeaponFormPosition = Slide(WeaponFormName, WeaponFormPosition, OutAction);
            }
            else
            {
                CharacterFormPosition = Slide(CharacterFormName, CharacterFormPosition, OutAction);
                WeaponFormPosition = Slide(WeaponFormName, WeaponFormPosition, InAction);
            }

            CursorPosition += (GetCursorTarget() - CursorPosition) / CursorMoveRate;
        }

        /// <summary>
        /// CalcMenu1 toward the form's FORM_ACTDEF place: a share 1 / rate of what is left each frame.
        /// </summary>
        private Vector2 Slide(string FormName, Vector2 Position, string ActionName)
        {
            MenuForm ActiveForm = Layout.GetForm(FormName);
            Vector4 Action;
            if (ActiveForm == null || !ActiveForm.DicActionByName.TryGetValue(ActionName, out Action))
            {
                return Position;
            }

            Vector2 Next = Position;
            Next.X += (Action.X - Position.X) / Math.Max(1f, Action.Z);
            Next.Y += (Action.Y - Position.Y) / Math.Max(1f, Action.W);
            return Next;
        }

        /// <summary>
        /// The menu's back, over the dungeon: black, then the main frame with its lens. The lens model goes over it, under DrawPanels.
        /// </summary>
        public void DrawBack(CustomSpriteBatch g)
        {
            Interface.BeginMenu(g, false, Rectangle.Empty);
            Interface.FillBox(g, 0, 0, BrightSky2Interface.ScreenWidth, BrightSky2Interface.MenuHeight, Color.Black);
            DrawBackground(g);
            g.End();
        }

        /// <summary>
        /// The menu's panels: the bag's weapons then its items on the board, the money board, the character's life, weapons and active items
        /// on its status panel, the shown weapon's form_view1 (or the item's name) and the cursor.
        /// </summary>
        public void DrawPanels(CustomSpriteBatch g, int Life, int MaximumLife, int Defence, OwnedWeapon MainWeapon,
            OwnedWeapon SubWeapon, List<OwnedWeapon> ListBag, PartyBag Bag, DarkCloud2ItemTable ItemTable, int CharacterNumber)
        {
            List<int> ListItemSlot = GetBoardItems(Bag);
            DrawBoard(g, ListBag, Bag, ListItemSlot, ItemTable);

            Interface.BeginMenu(g, false, Rectangle.Empty);
            DicNumberByPart.Clear();
            DicNumberByPart["num"] = Bag.Money;
            DrawForm(g, Layout.GetForm(MoneyFormName), MoneyFormPosition);
            SetCharacterValues(Life, MaximumLife, Defence, MainWeapon, SubWeapon);
            SetFishingValues(MainWeapon, Bag, ItemTable, CharacterNumber);
            SetActiveItems(Bag.GetActiveItems(CharacterNumber), ItemTable);
            DrawForm(g, Layout.GetForm(CharacterFormName), CharacterFormPosition);
            OwnedWeapon ShownWeapon = GetShownWeapon(MainWeapon, SubWeapon, ListBag);
            if (!IsOnEquipment && ShownWeapon != null)
            {
                if (DarkCloud2FishingRod.IsRod(ShownWeapon))
                {
                    SetRodValues(ShownWeapon);
                    DrawForm(g, Layout.GetForm(RodFormName), WeaponFormPosition);
                }
                else
                {
                    SetWeaponValues(ShownWeapon);
                    DrawForm(g, Layout.GetForm(WeaponFormName), WeaponFormPosition);
                }
            }

            DrawCursor(g);
            g.End();

            if (RodAbility != NoAbility)
            {
                DrawWeaponName(g, RodText);
                return;
            }

            if (ShownWeapon != null)
            {
                DrawWeaponName(g, ShownWeapon.Name);
                return;
            }

            int ItemPlace = Cursor - ListBag.Count;
            if (ItemPlace >= 0 && ItemPlace < ListItemSlot.Count && !IsOnEquipment)
            {
                PartyBagSlot Slot = Bag.ArraySlot[ListItemSlot[ItemPlace]];
                string Name = ItemTable.GetName(Slot.ItemNumber);
                string Description = Name;
                DarkCloud2ItemInfo Info = ItemTable.GetInfo(Slot.ItemNumber);
                if (Info != null)
                {
                    string Message = Messages.GetText(Info.MessageNumber + DescriptionMessageBase);
                    if (Message.Length > 0)
                    {
                        Description = ActionCommandWindow.Fill(Message, Name, Slot.Count);
                    }
                }

                DrawWeaponName(g, Description);
            }
        }

        /// <summary>
        /// The places of the bag's board that hold an item, in their order: the board's items follow the weapons in the menu.
        /// </summary>
        public static List<int> GetBoardItems(PartyBag Bag)
        {
            List<int> ListItemSlot = new List<int>();
            for (int S = 0; S < Bag.ArraySlot.Length; ++S)
            {
                if (!Bag.ArraySlot[S].IsEmpty)
                {
                    ListItemSlot.Add(S);
                }
            }

            return ListItemSlot;
        }

        /// <summary>
        /// MenuPosFormValueSet's active items: the icons of item0 to item2 and their counts (item0num to item2num) when more than one.
        /// </summary>
        private void SetActiveItems(PartyBagSlot[] ArrayActive, DarkCloud2ItemTable ItemTable)
        {
            for (int A = 0; A < ActiveSlotCount; ++A)
            {
                string Part = "item" + A;
                if (ArrayActive == null || A >= ArrayActive.Length || ArrayActive[A].IsEmpty)
                {
                    ListHiddenPart.Add(Part);
                    continue;
                }

                DicIconByPart[Part] = ItemTable.GetIcon(ArrayActive[A].ItemNumber);
                DicIconSheetByPart[Part] = Interface.ItemIconSheet;
                if (ArrayActive[A].Count > 1)
                {
                    DicNumberByPart[Part + "num"] = ArrayActive[A].Count;
                }
            }
        }

        /// <summary>
        /// The weapon the panel and the lens show: the one under the cursor on the board, or the held one the cursor marks.
        /// </summary>
        public OwnedWeapon GetShownWeapon(OwnedWeapon MainWeapon, OwnedWeapon SubWeapon, List<OwnedWeapon> ListBag)
        {
            if (IsOnEquipment)
            {
                if (EquipmentCursor == EquipmentMainWeapon)
                {
                    return MainWeapon;
                }

                if (EquipmentCursor == EquipmentSubWeapon)
                {
                    return SubWeapon;
                }

                return null;
            }

            if (Cursor >= 0 && Cursor < ListBag.Count)
            {
                return ListBag[Cursor];
            }

            return null;
        }

        /// <summary>
        /// MenuMainFrameDraw once slid left: bg16's 704 x 416 drawn with its lens at (158, 240) of the screen.
        /// </summary>
        private void DrawBackground(CustomSpriteBatch g)
        {
            Texture2D Background = GetSheet(BackgroundSheetName);
            if (Background == null)
            {
                return;
            }

            g.Draw(Background, new Rectangle((int)LensX - 350, 0, 704, BrightSky2Interface.MenuHeight), new Rectangle(0, 0, 704, 416), Color.White);
        }

        /// <summary>
        /// The item board form (MENUFORM_DTYPE_ITEMBRD): the cells, the bag's weapons then its items in them (with their counts when more
        /// than one), then the frame and the scroll bar over them.
        /// </summary>
        private void DrawBoard(CustomSpriteBatch g, List<OwnedWeapon> ListBag, PartyBag Bag, List<int> ListItemSlot, DarkCloud2ItemTable ItemTable)
        {
            Texture2D BoardSheet = GetSheet(BoardSheetName);
            if (BoardSheet == null)
            {
                return;
            }

            int BoardX = (int)BoardPosition.X + BoardLeft;
            int BoardY = (int)BoardPosition.Y + 20;
            Rectangle Clip = new Rectangle(BoardX, BoardY - 2, 245, 254);
            Color White = BrightSkyInterface.GetAlpha(0x80);

            Interface.BeginMenu(g, false, Clip);
            int EntryCount = ListBag.Count + ListItemSlot.Count;
            int LineCount = Math.Max(BoardViewLines, (EntryCount + BoardColumns - 1) / BoardColumns);
            int RowY = (int)BoardScrollY;
            for (int R = 0; R < LineCount; ++R)
            {
                for (int C = 0; C < BoardColumns; ++C)
                {
                    g.Draw(BoardSheet, new Rectangle(BoardX + C * KomaWidth, RowY, KomaWidth, KomaHeight), KomaSource, White);
                    int Index = R * BoardColumns + C;
                    if (Index < ListBag.Count)
                    {
                        DrawWeaponIcon(g, ListBag[Index], BoardX + 4 + C * KomaWidth, RowY + 4, 32, 40, White);
                    }
                    else if (Index < EntryCount)
                    {
                        int SlotIndex = ListItemSlot[Index - ListBag.Count];
                        PartyBagSlot Slot = Bag.ArraySlot[SlotIndex];
                        Color IconColor = White;
                        if (SlotIndex == CarriedSlot)
                        {
                            IconColor = BrightSkyInterface.GetAlpha(CarriedSourceAlpha);
                        }

                        Interface.DrawItemIcon(g, ItemTable.GetInfo(Slot.ItemNumber), BoardX + 4 + C * KomaWidth, RowY + 4, IconColor);
                    }
                }

                RowY += KomaHeight;
            }

            RowY = (int)BoardScrollY;
            for (int R = 0; R < LineCount; ++R)
            {
                for (int C = 0; C < BoardColumns; ++C)
                {
                    int Index = R * BoardColumns + C - ListBag.Count;
                    if (Index < 0 || Index >= ListItemSlot.Count)
                    {
                        continue;
                    }

                    PartyBagSlot Slot = Bag.ArraySlot[ListItemSlot[Index]];
                    bool IsMedalHolder = Slot.ItemNumber == DarkCloud2ItemTable.ItemMedalHolder;
                    int ShownCount = Slot.Count;
                    if (IsMedalHolder)
                    {
                        ShownCount = Bag.Medals;
                    }

                    if (ShownCount > 1 || IsMedalHolder)
                    {
                        Color CountColor = White;
                        if (IsMedalHolder)
                        {
                            CountColor = MedalCountColor;
                        }
                        else if (Bag.GetCount(Slot.ItemNumber) >= ItemTable.GetInfo(Slot.ItemNumber).Maximum)
                        {
                            CountColor = FullCountColor;
                        }

                        Rectangle DigitSource;
                        Texture2D DigitSheet = GetPicture(BoardDigitName, out DigitSource);
                        if (DigitSheet != null)
                        {
                            DrawDigits(g, DigitSheet, DigitSource, BoardX + C * KomaWidth + BoardCountX, RowY + BoardCountY, ShownCount, DigitSource.Width, 0, CountColor);
                        }
                    }
                }

                RowY += KomaHeight;
            }

            g.End();

            Interface.BeginMenu(g, false, Rectangle.Empty);
            DrawBoardFrame(g, BoardSheet, (int)BoardPosition.X, (int)BoardPosition.Y);
            g.End();
        }

        /// <summary>
        /// MenuItemBrdFrameDraw: the top and the bottom rows of 40 wide pieces, the shadowed bottom edge, the sides and the scroll bar.
        /// </summary>
        private void DrawBoardFrame(CustomSpriteBatch g, Texture2D BoardSheet, int X, int Y)
        {
            Color White = BrightSkyInterface.GetAlpha(0x80);
            Color Shadow = BrightSkyInterface.GetColor(0, 0, 0, 0x80 * 2 / 3);
            int PieceIndex = 0;
            int PutY = Y;
            for (int I = 0; I < 2; ++I)
            {
                int PutX = X;
                g.Draw(BoardSheet, new Rectangle(PutX, PutY, 32, 40), ArrayFramePiece[ArrayTopBottomPiece[PieceIndex++]], White);
                g.Draw(BoardSheet, new Rectangle(PutX + 32, PutY, 8, 40), ArrayFramePiece[ArrayTopBottomPiece[PieceIndex++]], White);
                PutX += 40;
                for (int J = 0; J < 5; ++J)
                {
                    g.Draw(BoardSheet, new Rectangle(PutX, PutY, 40, 40), ArrayFramePiece[ArrayTopBottomPiece[PieceIndex++]], White);
                    PutX += 40;
                }

                g.Draw(BoardSheet, new Rectangle(PutX - 8, PutY, 6, 40), ArrayFramePiece[ArrayTopBottomPiece[PieceIndex - 1]], White);
                g.Draw(BoardSheet, new Rectangle(PutX - 2, PutY, 32, 40), ArrayFramePiece[ArrayTopBottomPiece[PieceIndex++]], White);
                PutY += 250;
            }

            PieceIndex = 0;
            int SideX = X;
            for (int I = 0; I < 2; ++I)
            {
                int SideY = Y + 40;
                for (int J = 0; J < 5; ++J)
                {
                    g.Draw(BoardSheet, new Rectangle(SideX, SideY, 32, 40), ArrayFramePiece[ArraySidePiece[PieceIndex++]], White);
                    SideY += 40;
                }

                g.Draw(BoardSheet, new Rectangle(SideX, SideY, 32, 10), ArrayFramePiece[ArraySidePiece[PieceIndex - 1]], White);
                SideX += 238;
            }

            int BarX = X + 260;
            int[] ArrayBarHeight = { ScrollBarTop.Height, 0x102, ScrollBarBottom.Height };
            Rectangle[] ArrayBar = { ScrollBarTop, ScrollBarMiddle, ScrollBarBottom };
            for (int Layer = 0; Layer < 2; ++Layer)
            {
                int Offset = 4;
                Color LayerColor = Shadow;
                if (Layer == 1)
                {
                    Offset = 0;
                    LayerColor = White;
                }

                int BarY = Y + 9;
                for (int B = 0; B < ArrayBar.Length; ++B)
                {
                    g.Draw(BoardSheet, new Rectangle(BarX + Offset, BarY + Offset, ArrayBar[B].Width, ArrayBarHeight[B]), ArrayBar[B], LayerColor);
                    BarY += ArrayBarHeight[B];
                }
            }

            g.Draw(BoardSheet, new Rectangle(BarX + 8, Y + 18 + (int)ScrollBarY, ScrollBarCursor.Width, (int)ScrollCursorLength), ScrollBarCursor, White);
        }

        /// <summary>
        /// SetCursorPosition's place for the panel: the cell (GetPosMenuItemOnItemBrd less 8, 10) or the held weapon's c_w mark of form_view00,
        /// plus the panel's cur_off of item.cfg. The cursor form moves toward it by halves (MenuPosStep).
        /// </summary>
        private Vector2 GetCursorTarget()
        {
            Point Offset;
            Vector2 Target;
            if (RodAbility != NoAbility)
            {
                MenuFormPart AbilityPart = Layout.GetForm(RodFormName).GetPart("index" + RodAbility);
                return WeaponFormPosition + new Vector2(AbilityPart.X + AbilityHandX, AbilityPart.Y + AbilityHandY);
            }

            if (IsOnEquipment)
            {
                Layout.DicEtcByName.TryGetValue(EquipmentCursorOffsetName, out Offset);
                MenuForm CharacterForm = Layout.GetForm(CharacterFormName);
                MenuFormPart Mark = null;
                if (CharacterForm != null)
                {
                    string MarkName = "c_w" + EquipmentCursor;
                    if (EquipmentCursor >= EquipmentFirstActive)
                    {
                        MarkName = "c_i" + (EquipmentCursor - EquipmentFirstActive);
                    }

                    Mark = CharacterForm.GetPart(MarkName);
                }

                Target = CharacterFormPosition;
                if (Mark != null)
                {
                    Target += new Vector2(Mark.X, Mark.Y);
                }
            }
            else
            {
                Layout.DicEtcByName.TryGetValue(BagCursorOffsetName, out Offset);
                float CellY = GetBoardTop(TopLine) + (Cursor / BoardColumns) * KomaHeight;
                CellY = MathHelper.Clamp(CellY, BoardPosition.Y + 20f, BoardPosition.Y + 270f);
                Target = new Vector2(BoardPosition.X + (Cursor % BoardColumns) * KomaWidth + 16f + 4f - 8f, CellY + 4f - 10f);
            }

            return Target + new Vector2(Offset.X, Offset.Y);
        }

        /// <summary>
        /// The cursor0 form's CURSOR part: MenuCursorDraw's hand (menu_long_hand of mnmain), swaying by the part's PARTVIBER over PARTVIBECNT.
        /// </summary>
        private void DrawCursor(CustomSpriteBatch g)
        {
            Texture2D CursorSheet = GetSheet(CursorSheetName);
            if (CursorSheet == null)
            {
                return;
            }

            float X = CursorPosition.X;
            float Y = CursorPosition.Y;
            MenuForm CursorForm = Layout.GetForm(CursorFormName);
            MenuFormPart Hand = null;
            if (CursorForm != null)
            {
                Hand = CursorForm.GetPart(CursorPartName);
            }

            if (Hand != null)
            {
                X += Hand.X;
                Y += Hand.Y;
                if (Hand.SwayFramesX != 0)
                {
                    X = (int)(X + Hand.SwayX * (float)Math.Cos(MathHelper.Pi / Hand.SwayFramesX * Counter));
                }

                if (Hand.SwayFramesY != 0)
                {
                    Y = (int)(Y + Hand.SwayY * (float)Math.Sin(MathHelper.Pi / Hand.SwayFramesY * Counter));
                }
            }

            Interface.DrawItemIcon(g, CarriedInfo, (int)X + CarriedIconOffset, (int)Y + CarriedIconOffset, BrightSkyInterface.GetAlpha(0x80));

            g.Draw(CursorSheet, new Rectangle((int)X + 3, (int)Y + 3, HandSource.Width, HandSource.Height), HandSource, BrightSkyInterface.GetAlpha(0x80));
        }

        /// <summary>
        /// MenuItemCharaViewCheck and MenuItemCharaActWepInfoDraw: life, defence and the character's two weapons with their WHP and ABS.
        /// </summary>
        private void SetCharacterValues(int Life, int MaximumLife, int Defence, OwnedWeapon MainWeapon, OwnedWeapon SubWeapon)
        {
            DicNumberByPart.Clear();
            DicWidthByPart.Clear();
            DicIconByPart.Clear();
            DicIconSheetByPart.Clear();
            ListHiddenPart.Clear();

            DicNumberByPart["hp0"] = Life;
            DicNumberByPart["hp1"] = MaximumLife;
            DicWidthByPart["hp_bar"] = (int)(168f * GetRate(Life, MaximumLife));
            DicNumberByPart["DEF"] = Defence;
            SetHeldWeapon(MainWeapon, "0", "wep0", "batu0");
            SetHeldWeapon(SubWeapon, "1", "wep1", "batu1");
        }

        /// <summary>
        /// The bait or the lure of Max's panel, only while he holds a rod.
        /// </summary>
        private void SetFishingValues(OwnedWeapon MainWeapon, PartyBag Bag, DarkCloud2ItemTable ItemTable, int CharacterNumber)
        {
            if (CharacterNumber != ActionCharacter.CharacterMax || !DarkCloud2FishingRod.IsRod(MainWeapon))
            {
                string[] ArrayFishingPart = { "エサ板", "エサ", "ルアー", "esa0" };
                ListHiddenPart.AddRange(ArrayFishingPart);
                return;
            }

            PartyBagSlot Bait = Bag.Fishing.ArrayBait[DarkCloud2PartyFishing.RodBait];
            if (new DarkCloud2FishingRod(MainWeapon).IsLureRod)
            {
                Bait = Bag.Fishing.ArrayBait[DarkCloud2PartyFishing.RodLure];
                ListHiddenPart.Add("エサ");
            }
            else
            {
                ListHiddenPart.Add("ルアー");
            }

            if (Bait.IsEmpty)
            {
                ListHiddenPart.Add("esa0");
                return;
            }

            DicIconByPart["esa0"] = ItemTable.GetIcon(Bait.ItemNumber);
            DicIconSheetByPart["esa0"] = Interface.ItemIconSheet;
            DicNumberByPart["esanum"] = Bait.Count;
        }

        /// <summary>
        /// MenuPosFormValueSetFishingRod: the rod's abilities and its fishing points.
        /// </summary>
        private void SetRodValues(OwnedWeapon ShownRod)
        {
            DicNumberByPart.Clear();
            DicWidthByPart.Clear();
            ListHiddenPart.Clear();
            for (int A = 0; A < RodAbilityCount; ++A)
            {
                DicNumberByPart["fps" + A] = ShownRod.Attributes.GetValue(A);
            }

            DicNumberByPart["funum"] = ShownRod.SynthPoints;
        }

        private void SetHeldWeapon(OwnedWeapon HeldWeapon, string Slot, string IconPart, string BrokenPart)
        {
            if (HeldWeapon == null)
            {
                ListHiddenPart.Add(BrokenPart);
                return;
            }

            int WHP = (int)Math.Ceiling(HeldWeapon.WHP);
            DicNumberByPart["whp" + Slot + "0"] = WHP;
            DicNumberByPart["whp" + Slot + "1"] = HeldWeapon.MaximumWHP;
            DicWidthByPart["whp" + Slot] = (int)(95f * GetRate(WHP, HeldWeapon.MaximumWHP));
            DicWidthByPart["abs" + Slot] = (int)(95f * GetRate(HeldWeapon.Abs, WeaponGrowth.GetAbsMaximum(HeldWeapon)));
            DicIconByPart[IconPart] = HeldWeapon.Definition.IconIndex;
            if (WHP > 0)
            {
                ListHiddenPart.Add(BrokenPart);
            }
        }

        /// <summary>
        /// MenuPosFormValueSetWeapon: the panel's WHP and ABS gauges (94 wide at their fullest), attack, durable and the eight elements.
        /// </summary>
        private void SetWeaponValues(OwnedWeapon ShownWeapon)
        {
            DicNumberByPart.Clear();
            DicWidthByPart.Clear();
            ListHiddenPart.Clear();

            int WHP = (int)Math.Ceiling(ShownWeapon.WHP);
            DicWidthByPart["hp_bar"] = (int)(94f * GetRate(WHP, ShownWeapon.MaximumWHP));
            DicWidthByPart["abs_bar"] = (int)(94f * GetRate(ShownWeapon.Abs, WeaponGrowth.GetAbsMaximum(ShownWeapon)));
            DicNumberByPart["hp0"] = WHP;
            DicNumberByPart["hp1"] = ShownWeapon.MaximumWHP;
            DicNumberByPart[ArrayStatusPart[0]] = ShownWeapon.Attack;
            DicNumberByPart[ArrayStatusPart[1]] = ShownWeapon.Endurance;
            for (int E = 0; E < ShownWeapon.Definition.ArrayElement.Length && E + 2 < ArrayStatusPart.Length; ++E)
            {
                DicNumberByPart[ArrayStatusPart[E + 2]] = ShownWeapon.Definition.ArrayElement[E];
            }

            DicNumberByPart["funum"] = ShownWeapon.SynthPoints;
        }

        private static float GetRate(float Value, float Maximum)
        {
            if (Maximum <= 0f)
            {
                return 0f;
            }

            return MathHelper.Clamp(Value / Maximum, 0f, 1f);
        }

        /// <summary>
        /// CMenuPosDataForm::MenuFormDraw for the parts this menu uses: pictures with their shadows, numbers with the values set, item icons and
        /// filled boxes, at Position plus the part's place.
        /// </summary>
        private void DrawForm(CustomSpriteBatch g, MenuForm ActiveForm, Vector2 Position)
        {
            if (ActiveForm == null)
            {
                return;
            }

            int FormX = (int)Position.X;
            int FormY = (int)Position.Y;
            foreach (MenuFormPart ActivePart in ActiveForm.ListPart)
            {
                if (ListHiddenPart.Contains(ActivePart.Name))
                {
                    continue;
                }

                int X = FormX + ActivePart.X;
                int Y = FormY + ActivePart.Y;
                switch (ActivePart.Kind)
                {
                    case MenuFormPart.PartKinds.Normal:
                    case MenuFormPart.PartKinds.Normal2:
                        DrawPicturePart(g, ActivePart, X, Y);
                        break;

                    case MenuFormPart.PartKinds.Number1:
                    case MenuFormPart.PartKinds.Number2:
                        DrawNumberPart(g, ActivePart, X, Y);
                        break;

                    case MenuFormPart.PartKinds.Item:
                        int Icon;
                        if (DicIconByPart.TryGetValue(ActivePart.Name, out Icon) && Icon >= 0)
                        {
                            Texture2D IconSheet;
                            if (!DicIconSheetByPart.TryGetValue(ActivePart.Name, out IconSheet))
                            {
                                IconSheet = Interface.WeaponIconSheet;
                            }

                            Rectangle Cell = BrightSky2Interface.GetIconCell(Icon);
                            g.Draw(IconSheet, new Rectangle(X, Y, ActivePart.Width, ActivePart.Height), Cell, BrightSkyInterface.GetAlpha(0x80));
                        }
                        break;

                    case MenuFormPart.PartKinds.FillBox:
                        Color BoxColor = new Color(ActivePart.PartColor.R, ActivePart.PartColor.G, ActivePart.PartColor.B);
                        Interface.FillBox(g, X, Y, X + ActivePart.Width, Y + ActivePart.Height, BoxColor);
                        break;
                }
            }
        }

        private void DrawPicturePart(CustomSpriteBatch g, MenuFormPart ActivePart, int X, int Y)
        {
            Rectangle Source;
            Texture2D Sheet = GetPicture(ActivePart.TextureName, out Source);
            if (Sheet == null)
            {
                return;
            }

            int Width = Source.Width;
            int Height = Source.Height;
            if (ActivePart.Width >= 0)
            {
                Width = ActivePart.Width;
                Height = ActivePart.Height;
            }

            int SetWidth;
            if (DicWidthByPart.TryGetValue(ActivePart.Name, out SetWidth))
            {
                Width = SetWidth;
            }

            if (Width <= 0 || Height <= 0)
            {
                return;
            }

            Color PartColor = BrightSkyInterface.GetColor(ActivePart.PartColor.R, ActivePart.PartColor.G, ActivePart.PartColor.B, ActivePart.PartColor.A);
            if (ActivePart.HasShadow)
            {
                Color Shadow = BrightSkyInterface.GetColor(0, 0, 0, ActivePart.PartColor.A / 3);
                g.Draw(Sheet, new Rectangle(X + ActivePart.ShadowOffset, Y + ActivePart.ShadowOffset, Width, Height), Source, Shadow);
            }

            g.Draw(Sheet, new Rectangle(X, Y, Width, Height), Source, PartColor);
        }

        /// <summary>
        /// PrimDrawNumber: the digits right to left from X, each a step of the digit's width plus the part's own step apart; a number only
        /// shows once the menu sets it.
        /// </summary>
        private void DrawNumberPart(CustomSpriteBatch g, MenuFormPart ActivePart, int X, int Y)
        {
            int Value;
            Rectangle Source;
            Texture2D Sheet = GetPicture(ActivePart.TextureName, out Source);
            if (Sheet == null || !DicNumberByPart.TryGetValue(ActivePart.Name, out Value) || Value < 0)
            {
                return;
            }

            int Step = Source.Width + ActivePart.Width;
            int DigitCount = Math.Max(1, Value.ToString(System.Globalization.CultureInfo.InvariantCulture).Length);
            int Padding = -1;
            int Alignment = ActivePart.Info;
            if (ActivePart.Kind == MenuFormPart.PartKinds.Number2)
            {
                Padding = ActivePart.Info;
                Alignment = 0;
            }

            int PutX = X;
            int PutY = Y;
            if (Alignment == 1)
            {
                PutX = (int)(PutX + 0.5f * Step * (DigitCount - 1));
            }

            if (Alignment == 2)
            {
                if (Padding < 0)
                {
                    PutX += Step * (DigitCount - 1);
                }
                else
                {
                    PutX += Step * (Padding - 1);
                }
            }

            Color DigitColor = BrightSkyInterface.GetColor(ActivePart.PartColor.R, ActivePart.PartColor.G, ActivePart.PartColor.B, ActivePart.PartColor.A);
            DrawDigits(g, Sheet, Source, PutX, PutY, Value, Step, ActivePart.Height, DigitColor);
        }

        /// <summary>
        /// The digits right to left from X, each Step apart and Lift higher than the one before; Source is the 0 of the sheet's row.
        /// </summary>
        private static void DrawDigits(CustomSpriteBatch g, Texture2D Sheet, Rectangle Source, int X, int Y, int Value, int Step, int Lift, Color DigitColor)
        {
            int Remaining = Value;
            do
            {
                X -= Step;
                Rectangle DigitSource = new Rectangle(Source.X + Source.Width * (Remaining % 10), Source.Y, Source.Width, Source.Height);
                g.Draw(Sheet, new Rectangle(X, Y, Source.Width, Source.Height), DigitSource, DigitColor);
                Y -= Lift;
                Remaining /= 10;
            }
            while (Remaining > 0);
        }

        private void DrawWeaponIcon(CustomSpriteBatch g, OwnedWeapon ShownWeapon, int X, int Y, int Width, int Height, Color IconColor)
        {
            if (ShownWeapon.Definition.IconIndex < 0)
            {
                return;
            }

            Rectangle Cell = BrightSky2Interface.GetIconCell(ShownWeapon.Definition.IconIndex);
            g.Draw(Interface.WeaponIconSheet, new Rectangle(X, Y, Width, Height), Cell, IconColor);
        }

        /// <summary>
        /// The weapon's name in the message font, 4 below the panel's name place (CalcTex: GetPutPosXY("name"), then MenuDCMsg[3] puts
        /// each name on its line there). The name window has no frame: the default text colour with the thick outline (MENU_SCRIPT_MES_NAME).
        /// </summary>
        private void DrawWeaponName(CustomSpriteBatch g, string Name)
        {
            MenuForm WeaponForm = Layout.GetForm(WeaponFormName);
            if (WeaponForm == null || IsOnEquipment)
            {
                return;
            }

            MenuFormPart NamePart = WeaponForm.GetPart("name");
            if (NamePart == null)
            {
                return;
            }

            int NameX = (int)WeaponFormPosition.X + NamePart.X;
            int NameY = (int)WeaponFormPosition.Y + NamePart.Y + NameLineDrop;
            Interface.BeginMenu(g, false, Rectangle.Empty);
            string[] ArrayLine = Name.Split('\n');
            for (int L = 0; L < ArrayLine.Length; ++L)
            {
                Interface.Font.DrawText(g, ArrayLine[L], NameX, NameY + L * MessageFont.LineHeight, NameRed, NameGreen, NameBlue, NameAlpha);
            }

            g.End();
        }

        /// <summary>
        /// WeaponBuildCheck: the weapon at MenuWeaponBasePos, scaled by MenuAdjustPolygonScale so its box's half diagonal is that of a 4.2 cube,
        /// turning by AddRotationCharaY's step.
        /// </summary>
        public Matrix GetLensWorld(BoundingBox WeaponBox)
        {
            float BoxDistance = ((WeaponBox.Max - WeaponBox.Min) * 0.5f).Length();
            float Scale = 1f;
            if (BoxDistance > 0f)
            {
                Scale = new Vector3(LensWeaponRange).Length() / BoxDistance;
            }

            return Matrix.CreateScale(Scale) * Matrix.CreateRotationY(LensTurn) * Matrix.CreateTranslation(LensWeaponPosition);
        }

        /// <summary>
        /// MenuCamInit: the camera at menu_basedgCamPos looking at menu_basedgRef.
        /// </summary>
        public Matrix GetLensView()
        {
            return Matrix.CreateLookAt(LensCamera, LensReference, Vector3.Up);
        }

        /// <summary>
        /// The menu's projection of 800, a screen plane 800 away for the 640 x 448 frame.
        /// </summary>
        public Matrix GetLensProjection()
        {
            return Matrix.CreatePerspective(LensFrameWidth / LensProjection, LensFrameHeight / LensProjection, 1f, 1000f);
        }

        private Texture2D GetSheet(string SheetName)
        {
            Texture2D Sheet;
            if (DicSheetByName.TryGetValue(SheetName, out Sheet))
            {
                return Sheet;
            }

            return null;
        }

        /// <summary>
        /// The sheet and rectangle a TD entry names, or null when the menu has neither.
        /// </summary>
        private Texture2D GetPicture(string PictureName, out Rectangle Source)
        {
            string SheetName;
            if (!Layout.DicRectangleByName.TryGetValue(PictureName, out Source) || !Layout.DicSheetByName.TryGetValue(PictureName, out SheetName))
            {
                Source = Rectangle.Empty;
                return null;
            }

            return GetSheet(SheetName);
        }
    }
}
