using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The Item page of the main menu (MenuItemInit), drawn from its own scripts (menu0.cfg and item.cfg) and pictures: the lens frame of the main
    /// menu slid to the left (MenuMainFrameDraw, bg16), the bag on the item board at the right (MenuItemBrdDraw and MenuItemBrdFrameDraw, six cells
    /// to a row, five rows in sight) with the money board (moneybrd) over it and the description of what the hand is on under it, and at the left
    /// the page of a member of the party (Max's form_view00, Monica's form_view01, the ridepod's form_view2, the monster form's form_view3), or
    /// the status of a weapon (form_view1, form_view4 for a rod). The weapons of the member come first on the board, then the party's items. The
    /// hand goes between the panels (Panels); Confirm opens the commands of what it is on, Square picks a pile up or takes one back, and what is
    /// carried is used on the place it is put.
    /// </summary>
    public class ActionItemMenu
    {
        public enum MenuResults { None, Close, Back, Refused, Cursor, Commands, Pick, Place, Drop, TakeBack, Select, Leave, PageBefore, PageAfter }

        /// <summary>
        /// Where the hand is (key_arg_no): the bag, the member's active items (c_i0 to c_i2), its two weapons (c_w0, c_w1), the member itself
        /// (chr_cur), the bait of its rod (esac), the weapon whose status is read (chrpos) and its values (index0 to index9).
        /// </summary>
        public enum Panels { Bag, Active, Equipment, Character, Bait, Weapon, WeaponStatus }

        private const int ActiveSlotCount = 3;
        private const int EquipmentCount = 2;
        private const int StatusColumns = 2;
        private const int StatusCount = 10;

        /// <summary>
        /// The row of the bag each panel comes back to, by Panels.
        /// </summary>
        private static readonly int[] ArrayBagRow = { 0, 0, 4, 2, 0, 2, 3 };

        /// <summary>
        /// The rows of the bag from which Left goes to the weapon whose status is read; the others go to its values.
        /// </summary>
        private const int WeaponRowCount = 3;
        private static readonly int[] ArrayStatusOfRow = { 1, 1, 3 };
        private const int RidepodPartRow = 4;

        /// <summary>
        /// cur_off of item.cfg: how far the hand is from each of the Panels.
        /// </summary>
        private static readonly string[] ArrayHandShiftName = { "cur_off2", "cur_off0", "cur_off1", "cur_off3", "cur_off11", "cur_off4", "cur_off5" };
        private const string MachineHandShiftName = "cur_off6";
        private const string MonsterHandShiftName = "cur_off8";

        /// <summary>
        /// waku_infotbl: the frame round what the hand is on.
        /// </summary>
        private const int ActiveFrameSize = 72;
        private const int EquipmentFrameSize = 82;
        private const int RidepodPartFrameSize = 72;
        private const int BaitFrameSize = 66;
        private const int CellFrameWidth = 36;
        private const int CellFrameHeight = 42;
        private const int ActiveFrameLift = 8;

        /// <summary>
        /// ITEMCHRFADEIN and ITEMCHRFADEOUT: the member's panel fades in and out where it stands.
        /// </summary>
        private const int FullAlpha = 0x80;
        private const int PanelFadeIn = 6;
        private const int PanelFadeOut = 4;
        private const int PanelLeaveFade = 24;

        /// <summary>
        /// The board of the description, which comes up from under the screen.
        /// </summary>
        private static readonly Rectangle DescriptionPlace = new Rectangle(230, 310, 272, 102);
        private const int DescriptionMargin = 16;
        private const int DescriptionWait = 14;
        private const float DescriptionRate = 4f;
        private const int ActiveMessage = 100;
        private const int EquipmentMessage = 101;
        private const int CharacterMessage = 0x6A;
        private const int StatusMessage = 122;
        private const int RodStatusMessage = 133;
        private const int NameMessage = 140;

        /// <summary>
        /// DrawItemDefCounter: the items needed now go darker for the first half of the count, brighter for the other.
        /// </summary>
        private const int PulsePeriod = 80;
        private const int PulseDarker = -36;
        private const int PulseBrighter = 0x30;

        /// <summary>
        /// The two arrows over a weapon that can be built up.
        /// </summary>
        private static readonly Rectangle BuildUpMark = new Rectangle(0xD0, 0x1B0, 16, 16);
        private const int BuildUpMarkX = 23;
        private const int BuildUpMarkY = 16;
        private const int BuildUpMarkGap = 13;
        private const float BuildUpMarkStep = 0.25f;
        private const float BuildUpMarkRise = 10f;

        /// <summary>
        /// The value under the hand is lit.
        /// </summary>
        private const int LitValue = 0xA4;

        /// <summary>
        /// MenuStatusTex's signs of the twelve special powers, over the weapon's panel.
        /// </summary>
        private const string PowerSheetName = "mtetc";
        private const int SpecialsPerRow = 6;
        private const int SpecialFirstRow = 48;
        private const int SpecialStep = 20;
        private const int SpecialSize = 21;
        private const int SpecialGap = 24;
        private const int SpecialX = 26;
        private const int SpecialY = -42;

        /// <summary>
        /// The sign of the ridepod's voice while it is on: it goes 8 right and up and comes back over 45 frames.
        /// </summary>
        private const string VoicePartName = "VOICE";
        private const int VoiceFrames = 45;
        private const float VoiceSway = 8f;
        private const float VoiceTurn = MathHelper.Pi / VoiceFrames;

        private const int IconShadow = 3;
        private const int IconShadowAlpha = 40;
        private const int OverRed = 160;
        private const int OverPulse = 32;
        private const int OverOther = 0x40;
        private const float OverStep = 0.1f;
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
        public const float LensRestX = 158f;
        private const string BoardFormName = "itembrd";

        /// <summary>
        /// The carried pile's place shows at half strength; its icon hangs by the hand (have_icon).
        /// </summary>
        private const int CarriedSourceAlpha = 0x40;
        private const int CarriedIconOffset = -12;
        /// <summary>
        /// ItemMenuFormNameTbl: each member's panel, by its number.
        /// </summary>
        private static readonly string[] ArrayCharacterFormName = { "form_view00", "form_view01", "form_view2", "form_view3" };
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
        private const float WeaponEffectShift = 7f;
        private const string BoardSheetName = "mt0";
        private const string CursorSheetName = "mnmain";
        private const string CursorFormName = "cursor0";
        private const string CursorPartName = "cursor0";
        private const float CursorMoveRate = 2f;

        /// <summary>
        /// The weapon's name: 4 below its form's name place, in ClsMes's default colour (0x80686A6B) on the PS2 scale.
        /// </summary>
        private const int NameLineDrop = 4;

        /// <summary>
        /// GetItemMessageNo(item, 1): an item's text in allmenu.mes is its message number plus 10000, its name on the first line.
        /// </summary>
        public const int DescriptionMessageBase = 10000;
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
        private readonly WeaponEffects Effects;
        public readonly MenuLayout Layout;
        private readonly Dictionary<string, Texture2D> DicSheetByName;
        private readonly MenuMessageBank Messages;
        private readonly Dictionary<string, int> DicNumberByPart;
        private readonly Dictionary<string, int> DicWidthByPart;
        private readonly Dictionary<string, int> DicIconByPart;
        private readonly Dictionary<string, Texture2D> DicIconSheetByPart;
        private readonly List<string> ListHiddenPart;
        private readonly Dictionary<string, Color> DicColorByPart;
        private readonly Dictionary<string, Point> DicPlaceByPart;
        private readonly ItemMenuCursorFrame CursorFrame;
        private readonly SynthSphereIcon SphereIcon;
        private readonly MessageWindow Window;

        /// <summary>
        /// The weapons strong enough to be built up, and the slots of the items needed now (SetReadyWeapons, SetNeededItems).
        /// </summary>
        private readonly List<OwnedWeapon> ListReadyWeapon;
        private readonly List<int> ListNeededItem;

        private Vector2 BoardPosition;
        private Vector2 CharacterFormPosition;
        private string CharacterFormName;
        private int CharacterNumber;
        private int PanelAlpha;
        private float FormOpacity;
        private float DescriptionDrop;

        /// <summary>
        /// The weapon last read, drawn until its panel is out.
        /// </summary>
        private OwnedWeapon DrawnWeapon;
        private Vector2 WeaponFormPosition;
        private Vector2 MoneyFormPosition;
        private float BoardScrollY;
        private float ScrollBarY;
        private float ScrollCursorLength;
        private int TopLine;
        private int Counter;
        private Vector2 CursorPosition;

        public bool IsOpen;

        /// <summary>
        /// The forms slide out while the main frame goes back to the main menu.
        /// </summary>
        public bool IsLeaving;

        /// <summary>
        /// Where the main frame's lens is, across.
        /// </summary>
        public float LensX;
        public int Cursor;
        public Panels Panel;

        /// <summary>
        /// The place of the hand on its panel, out of the bag.
        /// </summary>
        public int SideCursor;

        /// <summary>
        /// The weapon whose status is read (MENU_ITEM_VIEW_WEAPON), or null.
        /// </summary>
        public OwnedWeapon StatusWeapon
        {
            get;
            private set;
        }

        /// <summary>
        /// Max holds a rod with something on it, which the hand can reach.
        /// </summary>
        public bool HasBait;

        /// <summary>
        /// The rod's ability the hand is on while its points are given (NoAbility outside), and the text told then.
        /// </summary>
        public int RodAbility;

        /// <summary>
        /// have_item: the bag slot of the pile carried on the cursor (-1 for none) and its item, whose icon the hand holds; the pile stays in its slot,
        /// faded, until it is put down.
        /// </summary>
        public int CarriedSlot;
        public DarkCloud2ItemInfo CarriedInfo;

        /// <summary>
        /// What the Synth Sphere carried was made of.
        /// </summary>
        public DarkCloud2ItemInfo CarriedSource;

        /// <summary>
        /// CItemSelect (_GOTO_USE_ITEM): the board only chooses an item, Confirm on it gives Select; the character's panel is not reached.
        /// </summary>
        public bool IsSelecting;

        /// <summary>
        /// The board of a shop's bag side: Confirm on a weapon or an item gives Select, Left off the first column gives Leave.
        /// </summary>
        public bool IsShopping;

        /// <summary>
        /// The hand points at HandGoal, out of the menu's own places.
        /// </summary>
        public bool IsHandElsewhere;
        public Vector2 HandGoal;

        /// <summary>
        /// The weapon of the bag or the slot of the item drawn in TintColor (NoTint for none), gone when transparent.
        /// </summary>
        private OwnedWeapon TintedWeapon;
        private int TintedSlot;
        private Color TintColor;
        private const int NoTint = -1;

        /// <summary>
        /// allmenu.mes: a Synth Sphere carried over something.
        /// </summary>
        private const int PointsLackingMessage = 186;
        private const int FusionPointsMessage = 188;
        private const int FusionHelpMessage = 189;

        /// <summary>
        /// The colours of the names of a weapon's ten values, and of the numbers with them, on the game's scale, by their part.
        /// </summary>
        private readonly Dictionary<string, Color> DicStatusColor;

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

        public ActionItemMenu(GraphicsDevice Device, BrightSky2Interface Interface, MessageWindow Window, WeaponEffects Effects, List<string> ListLoadError)
        {
            this.Interface = Interface;
            this.Effects = Effects;
            this.Window = Window;
            Layout = new MenuLayout();
            DicSheetByName = new Dictionary<string, Texture2D>();
            DicNumberByPart = new Dictionary<string, int>();
            DicWidthByPart = new Dictionary<string, int>();
            DicIconByPart = new Dictionary<string, int>();
            DicIconSheetByPart = new Dictionary<string, Texture2D>();
            ListHiddenPart = new List<string>();
            DicColorByPart = new Dictionary<string, Color>();
            DicPlaceByPart = new Dictionary<string, Point>();
            DicStatusColor = new Dictionary<string, Color>();
            ListReadyWeapon = new List<OwnedWeapon>();
            ListNeededItem = new List<int>();
            FormOpacity = 1f;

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

            string[] ArraySheet = { "item0", "mt0", "mnmain", "menueff0", BackgroundSheetName, PowerSheetName };
            foreach (string SheetName in ArraySheet)
            {
                DicSheetByName[SheetName] = BrightSky2Interface.LoadSheet(Device, BrightSky2Content.GetTexturePath(BrightSky2Content.MenuTextureFolder, SheetName),
                    ListLoadError);
            }

            DicSheetByName["itemicon"] = Interface.ItemIconSheet;
            Messages = new MenuMessageBank(BrightSky2Content.DataPath + BrightSky2Content.MenuDataFolder + BrightSky2Content.MenuMessageName, Interface.Font,
                false, ListLoadError);
            CursorFrame = new ItemMenuCursorFrame(Interface, GetSheet("menueff0"));
            SphereIcon = new SynthSphereIcon();
            CharacterFormName = ArrayCharacterFormName[0];
            RodAbility = NoAbility;
            Close();
        }

        /// <summary>
        /// MenuItemInit for a character (its number picks its status panel): the forms where their scripts put them, the cursor on the bag's
        /// first cell.
        /// </summary>
        public void Open(int CharacterNumber)
        {
            SetMember(CharacterNumber);
            IsOpen = true;
            IsLeaving = false;
            LensX = LensRestX;
            Cursor = 0;
            TopLine = 0;
            Panel = Panels.Bag;
            SideCursor = 0;
            CarriedSlot = -1;
            CarriedInfo = null;
            IsSelecting = false;
            IsShopping = false;
            IsHandElsewhere = false;
            DrawnWeapon = null;
            Counter = 0;
            ClearTint();
            ClearStatusColors();
            DescriptionDrop = BrightSky2Interface.MenuHeight - DescriptionPlace.Y;
            BoardPosition = GetStart(BoardFormName);
            WeaponFormPosition = GetStart(WeaponFormName);
            MoneyFormPosition = GetStart(MoneyFormName);
            BoardScrollY = GetBoardTop(0);
            CursorPosition = GetCursorTarget();
            CursorFrame.SetPosition(GetFrameTarget());
            ScrollBarY = 0f;
            ScrollCursorLength = 256f;
        }

        /// <summary>
        /// The page of a member of the party, by its number: its panel fades in.
        /// </summary>
        public void SetMember(int NewCharacterNumber)
        {
            CharacterNumber = NewCharacterNumber;
            CharacterFormName = ArrayCharacterFormName[CharacterNumber];
            Vector4 Rest;
            Layout.GetForm(CharacterFormName).DicActionByName.TryGetValue(InAction, out Rest);
            CharacterFormPosition = new Vector2(Rest.X, Rest.Y);
            PanelAlpha = 0;
            StatusWeapon = null;
            if (Panel != Panels.Bag)
            {
                ReturnToBag();
            }
        }

        /// <summary>
        /// Status: the panel of a weapon in place of the member's, or back to the member with null.
        /// </summary>
        public void ShowWeapon(OwnedWeapon NewWeapon)
        {
            StatusWeapon = NewWeapon;
            if (NewWeapon != null)
            {
                DrawnWeapon = NewWeapon;
                if (Panel != Panels.Bag)
                {
                    Panel = Panels.Weapon;
                    SideCursor = 0;
                }
            }
            else if (Panel == Panels.Weapon || Panel == Panels.WeaponStatus)
            {
                Panel = Panels.Character;
                SideCursor = 0;
            }
        }

        /// <summary>
        /// The status of a weapon whose place the hand goes to.
        /// </summary>
        public void ReadWeapon(OwnedWeapon NewWeapon)
        {
            Panel = Panels.Weapon;
            SideCursor = 0;
            ShowWeapon(NewWeapon);
        }

        /// <summary>
        /// The pile carried goes back to its cell.
        /// </summary>
        public void DropCarried()
        {
            CarriedSlot = -1;
            CarriedInfo = null;
            CarriedSource = null;
        }

        public void SetTint(OwnedWeapon NewWeapon, int NewSlot, Color NewColor)
        {
            TintedWeapon = NewWeapon;
            TintedSlot = NewSlot;
            TintColor = NewColor;
        }

        public void ClearTint()
        {
            SetTint(null, NoTint, Color.Transparent);
        }

        /// <summary>
        /// The colour of one of a weapon's ten values, in the order of an attachment's; IsNumberToo for its number with its name.
        /// </summary>
        public void SetStatusColor(int Status, Color StatusColor, bool IsNumberToo)
        {
            DicStatusColor["index" + Status] = StatusColor;
            if (IsNumberToo)
            {
                DicStatusColor[ArrayStatusPart[Status]] = StatusColor;
            }
        }

        public void ClearStatusColors()
        {
            DicStatusColor.Clear();
        }

        /// <summary>
        /// The corner of a cell of the board, by its place from 0.
        /// </summary>
        public Vector2 GetCell(int Entry)
        {
            return new Vector2(BoardPosition.X + BoardLeft + (Entry % BoardColumns) * KomaWidth, BoardScrollY + (Entry / BoardColumns) * KomaHeight);
        }

        /// <summary>
        /// SearchEffectDisplayPosition: where the icon of a weapon of the bag (BagEntry its cell) or held (BagEntry below 0) is; false when the board does
        /// not show its line.
        /// </summary>
        public bool FindWeaponPlace(OwnedWeapon ShownOne, int BagEntry, ActionPartyMember Member, out Vector2 Place)
        {
            if (BagEntry >= 0)
            {
                Place = GetCell(BagEntry);
                int Line = BagEntry / BoardColumns;
                return Line >= TopLine && Line < TopLine + BoardViewLines;
            }

            string PlaceName = "wep0";
            if (ShownOne == Member.HeldSubWeapon)
            {
                PlaceName = "wep1";
                if (CharacterNumber == ActionCharacter.CharacterRidepod)
                {
                    PlaceName = "wep2";
                }
            }

            Place = Vector2.Zero;
            MenuFormPart WeaponPart = Layout.GetForm(CharacterFormName).GetPart(PlaceName);
            if (WeaponPart == null)
            {
                return false;
            }

            Place = CharacterFormPosition + new Vector2(WeaponPart.X - WeaponEffectShift, WeaponPart.Y);
            return true;
        }

        /// <summary>
        /// The hand goes to a cell of the board, which scrolls to it.
        /// </summary>
        public void ShowEntry(int Entry)
        {
            Panel = Panels.Bag;
            Cursor = Entry;
            int Line = Entry / BoardColumns;
            TopLine = Math.Max(Math.Min(TopLine, Line), Line - BoardViewLines + 1);
        }

        /// <summary>
        /// The weapons that can be built up and the slots of the items the party needs now.
        /// </summary>
        public void SetMarks(List<OwnedWeapon> ListNewReadyWeapon, List<int> ListNewNeededItem)
        {
            ListReadyWeapon.Clear();
            ListReadyWeapon.AddRange(ListNewReadyWeapon);
            ListNeededItem.Clear();
            ListNeededItem.AddRange(ListNewNeededItem);
        }

        public void Close()
        {
            IsOpen = false;
            IsLeaving = false;
        }

        /// <summary>
        /// One frame of the forms while no button counts.
        /// </summary>
        public void StepForms(int EntryCount)
        {
            ++Counter;
            int LineCount = Math.Max(BoardViewLines, (EntryCount + BoardColumns - 1) / BoardColumns);
            if (!IsLeaving)
            {
                SlideForms(LineCount);
                return;
            }

            BoardPosition = Slide(BoardFormName, BoardPosition, OutAction);
            MoneyFormPosition = Slide(MoneyFormName, MoneyFormPosition, OutAction);
            WeaponFormPosition = Slide(WeaponFormName, WeaponFormPosition, OutAction);
            PanelAlpha = Math.Max(0, PanelAlpha - PanelLeaveFade);
            DescriptionDrop += (BrightSky2Interface.MenuHeight - DescriptionPlace.Y - DescriptionDrop) / DescriptionRate;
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

            ClearValues();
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
            CursorFrame.Draw(g);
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
        /// One frame of the menu (CMenuItemInfo::PushKey): the cursor, Confirm for the command window or to put the carried pile down, Square to
        /// pick a pile up (TAKE_ALL) or to take back an active item, Cancel to put the carried pile back, to leave a weapon's status or the menu,
        /// PageStep (L1 -1, R1 1) for the page of another member, and the forms sliding toward their places. The board holds WeaponCount weapons,
        /// then ItemCount items.
        /// </summary>
        public MenuResults Update(int WeaponCount, int ItemCount, bool IsLeftPressed, bool IsRightPressed, bool IsUpPressed, bool IsDownPressed,
            bool IsConfirmPressed, bool IsCancelPressed, int PageStep, bool IsSquarePressed)
        {
            ++Counter;
            MenuResults Result = MenuResults.None;
            int BagCount = WeaponCount + ItemCount;
            int LineCount = Math.Max(1, (BagCount + BoardColumns - 1) / BoardColumns);

            if (IsCancelPressed)
            {
                if (CarriedSlot >= 0)
                {
                    return MenuResults.Drop;
                }

                if (StatusWeapon != null)
                {
                    return MenuResults.Back;
                }

                return MenuResults.Close;
            }

            if (PageStep != 0 && (CarriedSlot >= 0 || IsSelecting || IsShopping))
            {
                Result = MenuResults.Refused;
            }
            else if (PageStep < 0)
            {
                Result = MenuResults.PageBefore;
            }
            else if (PageStep > 0)
            {
                Result = MenuResults.PageAfter;
            }
            else if (Panel != Panels.Bag)
            {
                Result = UpdateSide(IsLeftPressed, IsRightPressed, IsUpPressed, IsDownPressed, IsConfirmPressed, IsSquarePressed);
            }
            else
            {
                Result = UpdateBag(WeaponCount, BagCount, LineCount, IsLeftPressed, IsRightPressed, IsUpPressed, IsDownPressed, IsConfirmPressed, IsSquarePressed);
            }

            SlideForms(LineCount);
            return Result;
        }

        private MenuResults UpdateBag(int WeaponCount, int BagCount, int LineCount, bool IsLeftPressed, bool IsRightPressed, bool IsUpPressed,
            bool IsDownPressed, bool IsConfirmPressed, bool IsSquarePressed)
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
            else if (IsLeftPressed && Cursor % BoardColumns != 0)
            {
                --Cursor;
            }
            else if (IsLeftPressed && IsShopping && CarriedSlot < 0)
            {
                return MenuResults.Leave;
            }
            else if (IsLeftPressed && (IsSelecting || IsShopping))
            {
                return MenuResults.Refused;
            }
            else if (IsLeftPressed)
            {
                LeaveBag();
                return MenuResults.Cursor;
            }

            while (Cursor < 0)
            {
                Cursor += BoardColumns;
            }

            while (Cursor >= LineCount * BoardColumns)
            {
                Cursor -= BoardColumns;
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

            if (OldCursor != Cursor)
            {
                return MenuResults.Cursor;
            }

            if (!IsConfirmPressed && !IsSquarePressed)
            {
                return MenuResults.None;
            }

            bool IsOnItem = Cursor >= WeaponCount && Cursor < BagCount;
            if (IsSelecting)
            {
                if (IsConfirmPressed && IsOnItem)
                {
                    return MenuResults.Select;
                }

                return MenuResults.Refused;
            }

            if (CarriedSlot >= 0)
            {
                return MenuResults.Place;
            }

            if (IsSquarePressed && IsOnItem)
            {
                return MenuResults.Pick;
            }

            if (IsSquarePressed || Cursor >= BagCount)
            {
                return MenuResults.Refused;
            }

            if (IsShopping)
            {
                return MenuResults.Select;
            }

            return MenuResults.Commands;
        }

        /// <summary>
        /// Left off the bag's first column: the panel beside the row.
        /// </summary>
        private void LeaveBag()
        {
            int Row = ShownRow;
            SideCursor = 0;
            Panel = Panels.Character;
            if (StatusWeapon != null)
            {
                Panel = Panels.Weapon;
                if (Row >= WeaponRowCount)
                {
                    Panel = Panels.WeaponStatus;
                    SideCursor = ArrayStatusOfRow[Row - WeaponRowCount];
                    if (DarkCloud2FishingRod.IsRod(StatusWeapon))
                    {
                        SideCursor = Row - WeaponRowCount + 1;
                    }
                }
            }
            else if (Row == 0 && CharacterNumber < PartyBag.ActiveCharacterCount)
            {
                Panel = Panels.Active;
                SideCursor = ActiveSlotCount - 1;
            }
            else if (Row >= RidepodPartRow && CharacterNumber == ActionCharacter.CharacterRidepod)
            {
                Panel = Panels.Equipment;
            }
        }

        private void ReturnToBag()
        {
            Cursor = (TopLine + ArrayBagRow[(int)Panel]) * BoardColumns;
            Panel = Panels.Bag;
            SideCursor = 0;
        }

        /// <summary>
        /// The hand out of the bag: it moves between the panels, and Confirm or Square act on what it is on.
        /// </summary>
        private MenuResults UpdateSide(bool IsLeftPressed, bool IsRightPressed, bool IsUpPressed, bool IsDownPressed, bool IsConfirmPressed, bool IsSquarePressed)
        {
            if (IsLeftPressed || IsRightPressed || IsUpPressed || IsDownPressed)
            {
                Panels OldPanel = Panel;
                int OldCursor = SideCursor;
                MoveSide(IsLeftPressed, IsRightPressed, IsUpPressed, IsDownPressed);
                if (Panel != OldPanel || SideCursor != OldCursor)
                {
                    return MenuResults.Cursor;
                }

                return MenuResults.None;
            }

            if (!IsConfirmPressed && !IsSquarePressed)
            {
                return MenuResults.None;
            }

            if (CarriedSlot >= 0 && Panel != Panels.WeaponStatus && Panel != Panels.Bait)
            {
                return MenuResults.Place;
            }

            if (IsSquarePressed && (Panel == Panels.Active || Panel == Panels.Bait))
            {
                return MenuResults.TakeBack;
            }

            if (IsConfirmPressed && Panel != Panels.Character && Panel != Panels.WeaponStatus && CarriedSlot < 0)
            {
                return MenuResults.Commands;
            }

            return MenuResults.Refused;
        }

        /// <summary>
        /// The panels' neighbours (ItemMenuKeyTbl).
        /// </summary>
        private void MoveSide(bool IsLeftPressed, bool IsRightPressed, bool IsUpPressed, bool IsDownPressed)
        {
            switch (Panel)
            {
                case Panels.Active:
                    if (IsDownPressed)
                    {
                        SetPanel(Panels.Character, 0);
                    }
                    else
                    {
                        MoveAlong(IsLeftPressed, IsRightPressed, ActiveSlotCount);
                    }
                    break;

                case Panels.Character:
                    if (IsRightPressed)
                    {
                        ReturnToBag();
                    }
                    else if (IsUpPressed && CharacterNumber < PartyBag.ActiveCharacterCount)
                    {
                        SetPanel(Panels.Active, 0);
                    }
                    else if (IsDownPressed && CharacterNumber != ActionCharacter.CharacterMonster)
                    {
                        SetPanel(Panels.Equipment, 0);
                    }
                    break;

                case Panels.Equipment:
                    if (IsUpPressed)
                    {
                        SetPanel(Panels.Character, 0);
                    }
                    else if (IsDownPressed && HasBait)
                    {
                        SetPanel(Panels.Bait, 0);
                    }
                    else
                    {
                        MoveAlong(IsLeftPressed, IsRightPressed, EquipmentCount);
                    }
                    break;

                case Panels.Bait:
                    if (!IsDownPressed)
                    {
                        SetPanel(Panels.Equipment, 0);
                    }
                    break;

                case Panels.Weapon:
                    if (IsDownPressed)
                    {
                        SetPanel(Panels.WeaponStatus, 0);
                    }
                    else if (IsRightPressed)
                    {
                        ReturnToBag();
                    }
                    break;

                case Panels.WeaponStatus:
                    MoveStatus(IsLeftPressed, IsRightPressed, IsUpPressed);
                    break;
            }
        }

        private void SetPanel(Panels NewPanel, int NewCursor)
        {
            Panel = NewPanel;
            SideCursor = NewCursor;
        }

        /// <summary>
        /// A row of Count places, with the bag at its right.
        /// </summary>
        private void MoveAlong(bool IsLeftPressed, bool IsRightPressed, int Count)
        {
            if (IsLeftPressed && SideCursor > 0)
            {
                --SideCursor;
            }
            else if (IsRightPressed && SideCursor < Count - 1)
            {
                ++SideCursor;
            }
            else if (IsRightPressed)
            {
                ReturnToBag();
            }
        }

        /// <summary>
        /// The values of a weapon stand in two columns, a rod's in one.
        /// </summary>
        private void MoveStatus(bool IsLeftPressed, bool IsRightPressed, bool IsUpPressed)
        {
            int Columns = StatusColumns;
            int Count = StatusCount;
            if (DarkCloud2FishingRod.IsRod(StatusWeapon))
            {
                Columns = 1;
                Count = RodAbilityCount;
            }

            if (IsLeftPressed)
            {
                if (SideCursor % Columns > 0)
                {
                    --SideCursor;
                }
            }
            else if (IsRightPressed)
            {
                if (SideCursor % Columns < Columns - 1)
                {
                    ++SideCursor;
                }
                else
                {
                    ReturnToBag();
                }
            }
            else if (IsUpPressed)
            {
                SideCursor -= Columns;
                if (SideCursor < 0)
                {
                    SetPanel(Panels.Weapon, 0);
                }
            }
            else if (SideCursor + Columns < Count)
            {
                SideCursor += Columns;
            }
        }

        /// <summary>
        /// The forms sliding or fading toward their places and the board scrolling to the cursor's line.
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

            if (StatusWeapon == null && RodAbility == NoAbility)
            {
                WeaponFormPosition = Slide(WeaponFormName, WeaponFormPosition, OutAction);
                PanelAlpha = Math.Min(FullAlpha, PanelAlpha + PanelFadeIn);
            }
            else
            {
                WeaponFormPosition = Slide(WeaponFormName, WeaponFormPosition, InAction);
                PanelAlpha = Math.Max(0, PanelAlpha - PanelFadeOut);
            }

            if (Counter > DescriptionWait)
            {
                DescriptionDrop -= DescriptionDrop / DescriptionRate;
            }

            CursorPosition += (GetCursorTarget() - CursorPosition) / CursorMoveRate;
            StepFrame();
        }

        private void StepFrame()
        {
            switch (Panel)
            {
                case Panels.Bag:
                    CursorFrame.SetShape(ItemMenuCursorFrame.Shapes.Rectangle, CellFrameWidth, CellFrameHeight);
                    break;

                case Panels.Active:
                    CursorFrame.SetShape(ItemMenuCursorFrame.Shapes.Circle, ActiveFrameSize, ActiveFrameSize);
                    break;

                case Panels.Equipment:
                    int Size = EquipmentFrameSize;
                    if (CharacterNumber == ActionCharacter.CharacterRidepod)
                    {
                        Size = RidepodPartFrameSize;
                    }

                    CursorFrame.SetShape(ItemMenuCursorFrame.Shapes.Circle, Size, Size);
                    break;

                case Panels.Bait:
                    CursorFrame.SetShape(ItemMenuCursorFrame.Shapes.Circle, BaitFrameSize, BaitFrameSize);
                    break;

                default:
                    CursorFrame.SetShape(ItemMenuCursorFrame.Shapes.None, 0, 0);
                    break;
            }

            CursorFrame.Step(GetFrameTarget());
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
        /// The menu's back, over the dungeon: the dark lens, then the main frame with its lens. The lens model goes over it, under DrawPanels.
        /// </summary>
        public void DrawBack(CustomSpriteBatch g)
        {
            Interface.BeginMenu(g, false, Rectangle.Empty);
            Interface.FillBox(g, 0, 0, BrightSky2Interface.ScreenWidth, BrightSky2Interface.MenuHeight, DarkCloud2MainMenu.DarkLens);
            DrawBackground(g);
            g.End();
        }

        /// <summary>
        /// The menu's panels: the party's weapons then its items on the board, the money board, the page of the member or the status of a
        /// weapon, the description of what the hand is on, and the hand. Badge is the monster form's.
        /// </summary>
        public void DrawPanels(CustomSpriteBatch g, ActionPartyMember Member, int Life, MonsterBadge Badge, PartyBag Bag, DarkCloud2ItemTable ItemTable,
            DarkCloud2PartyGoods Goods)
        {
            List<int> ListItemSlot = GetBoardItems(Bag);
            DrawBoard(g, Goods.GetBagWeapons(), Bag, ListItemSlot, ItemTable);

            Interface.BeginMenu(g, false, Rectangle.Empty);
            ClearValues();
            DicNumberByPart["num"] = Bag.Money;
            DrawForm(g, Layout.GetForm(MoneyFormName), MoneyFormPosition);
            FormOpacity = PanelAlpha / (float)FullAlpha;
            if (PanelAlpha > 0)
            {
                ClearValues();
                SetMemberValues(Member, Life, Badge, Bag, ItemTable, Goods);
                DrawForm(g, Layout.GetForm(CharacterFormName), CharacterFormPosition);
            }

            FormOpacity = 1f;
            if (DrawnWeapon != null)
            {
                ClearValues();
                if (Panel == Panels.WeaponStatus)
                {
                    DicColorByPart["index" + SideCursor] = BrightSkyInterface.GetColor(LitValue, LitValue, LitValue, FullAlpha);
                }

                foreach (KeyValuePair<string, Color> ActiveStatus in DicStatusColor)
                {
                    Color StatusColor = ActiveStatus.Value;
                    DicColorByPart[ActiveStatus.Key] = BrightSkyInterface.GetColor(StatusColor.R, StatusColor.G, StatusColor.B, StatusColor.A);
                }

                if (DarkCloud2FishingRod.IsRod(DrawnWeapon))
                {
                    SetRodValues(DrawnWeapon);
                    DrawForm(g, Layout.GetForm(RodFormName), WeaponFormPosition);
                }
                else
                {
                    SetWeaponValues(DrawnWeapon);
                    DrawForm(g, Layout.GetForm(WeaponFormName), WeaponFormPosition);
                    DrawEffects(g, DrawnWeapon.ListEffectName);
                }
            }

            g.End();
            DrawNames(g, Member);
            if (RodAbility == NoAbility)
            {
                DrawDescription(g, GetDescription(Member, Bag, ListItemSlot, ItemTable, Goods));
                CursorFrame.Draw(g);
            }
        }

        /// <summary>
        /// The hand with what it carries, over the panels and what else is over them.
        /// </summary>
        public void DrawHand(CustomSpriteBatch g)
        {
            Interface.BeginMenu(g, false, Rectangle.Empty);
            DrawCursor(g);
            g.End();
        }

        /// <summary>
        /// DrawWeaponSpecial: the signs of the special powers over the weapon's panel.
        /// </summary>
        private void DrawEffects(CustomSpriteBatch g, List<string> ListEffectName)
        {
            int X = (int)WeaponFormPosition.X + SpecialX;
            int Y = (int)WeaponFormPosition.Y + SpecialY;
            foreach (WeaponEffect DrawnEffect in Effects.GetEffects(ListEffectName))
            {
                if (DrawnEffect.IconIndex == WeaponEffect.NoIcon)
                {
                    continue;
                }

                int Column = DrawnEffect.IconIndex % SpecialsPerRow;
                int Row = DrawnEffect.IconIndex / SpecialsPerRow;
                Rectangle Source = new Rectangle(SpecialStep * Column, SpecialFirstRow + SpecialStep * Row, SpecialSize, SpecialSize);
                g.Draw(DicSheetByName[PowerSheetName], new Rectangle(X, Y, SpecialSize, SpecialSize), Source, Color.White);
                X += SpecialGap;
            }
        }

        /// <summary>
        /// The name of the member or of the weapon read, over its panel.
        /// </summary>
        private void DrawNames(CustomSpriteBatch g, ActionPartyMember Member)
        {
            Interface.BeginMenu(g, false, Rectangle.Empty);
            if (PanelAlpha >= FullAlpha)
            {
                string Name = GetMemberName(Member);
                DrawName(g, Layout.GetForm(CharacterFormName), CharacterFormPosition, Name);
            }

            if (DrawnWeapon != null)
            {
                string FormName = WeaponFormName;
                if (DarkCloud2FishingRod.IsRod(DrawnWeapon))
                {
                    FormName = RodFormName;
                }

                DrawName(g, Layout.GetForm(FormName), WeaponFormPosition, DrawnWeapon.GetNameWithLevel());
            }

            g.End();
        }

        private void DrawName(CustomSpriteBatch g, MenuForm NamedForm, Vector2 Position, string Name)
        {
            MenuFormPart NamePart = NamedForm.GetPart("name");
            Interface.Font.DrawText(g, Name, (int)Position.X + NamePart.X, (int)Position.Y + NamePart.Y + NameLineDrop, NameRed, NameGreen, NameBlue, FullAlpha);
        }

        /// <summary>
        /// A Synth Sphere carried over something: whether it can go in that weapon and what is left to it (MakeMsg with both).
        /// </summary>
        private string GetFusionText(OwnedWeapon Target, PartyBag Bag)
        {
            if (Target == null || DarkCloud2FishingRod.IsRod(Target) || Target.Definition.RidepodPart != Weapon.RidepodParts.None)
            {
                return Messages.GetText(FusionHelpMessage);
            }

            int SphereValue = Bag.ArraySlot[CarriedSlot].Attach.SpectrumValue;
            if (Target.SynthPoints < SphereValue)
            {
                return Messages.GetText(PointsLackingMessage);
            }

            return ActionCommandWindow.FillNumbers(Messages.GetText(FusionPointsMessage), SphereValue, Target.SynthPoints, Target.SynthPoints - SphereValue);
        }

        /// <summary>
        /// The weapon under the hand, null for anything else.
        /// </summary>
        private OwnedWeapon GetPointedWeapon(ActionPartyMember Member, List<OwnedWeapon> ListBagWeapon)
        {
            if (Panel == Panels.Bag && Cursor < ListBagWeapon.Count)
            {
                return ListBagWeapon[Cursor];
            }

            if (Panel == Panels.Equipment)
            {
                return GetHeldWeapon(Member);
            }

            if (Panel == Panels.Weapon)
            {
                return StatusWeapon;
            }

            return null;
        }

        /// <summary>
        /// What the hand is on, told under the board.
        /// </summary>
        private string GetDescription(ActionPartyMember Member, PartyBag Bag, List<int> ListItemSlot, DarkCloud2ItemTable ItemTable, DarkCloud2PartyGoods Goods)
        {
            List<OwnedWeapon> ListBagWeapon = Goods.GetBagWeapons();
            if (CarriedSlot >= 0 && CarriedInfo.ItemNumber == DarkCloud2ItemTable.ItemSpectol)
            {
                OwnedWeapon Target = GetPointedWeapon(Member, ListBagWeapon);
                bool IsOnItem = Panel == Panels.Bag && Cursor < ListBagWeapon.Count + ListItemSlot.Count;
                if (Target != null || IsOnItem)
                {
                    return GetFusionText(Target, Bag);
                }
            }

            switch (Panel)
            {
                case Panels.Bag:
                    if (Cursor < ListBagWeapon.Count)
                    {
                        return GetWeaponText(ListBagWeapon[Cursor], Goods);
                    }

                    if (Cursor - ListBagWeapon.Count < ListItemSlot.Count)
                    {
                        return GetItemText(Bag.ArraySlot[ListItemSlot[Cursor - ListBagWeapon.Count]], ItemTable);
                    }

                    return string.Empty;

                case Panels.Active:
                    PartyBagSlot ActiveSlot = Bag.GetActiveItems(CharacterNumber)[SideCursor];
                    if (ActiveSlot.IsEmpty)
                    {
                        return Messages.GetText(ActiveMessage);
                    }

                    return GetItemText(ActiveSlot, ItemTable);

                case Panels.Equipment:
                    OwnedWeapon HeldWeapon = GetHeldWeapon(Member);
                    if (HeldWeapon == null)
                    {
                        return Messages.GetText(EquipmentMessage);
                    }

                    return GetWeaponText(HeldWeapon, Goods);

                case Panels.Bait:
                    return GetItemText(DarkCloud2FishingRod.GetBait(Member.HeldMainWeapon, Bag), ItemTable);

                case Panels.Weapon:
                    return GetWeaponText(StatusWeapon, Goods);

                case Panels.WeaponStatus:
                    if (DarkCloud2FishingRod.IsRod(StatusWeapon))
                    {
                        return Messages.GetText(RodStatusMessage + SideCursor);
                    }

                    return Messages.GetText(StatusMessage + SideCursor);
            }

            return ActionCommandWindow.Fill(Messages.GetText(CharacterMessage), GetMemberName(Member), 0);
        }

        /// <summary>
        /// The menu's name of a member; the ridepod has the one the player gave it.
        /// </summary>
        private string GetMemberName(ActionPartyMember Member)
        {
            string[] ArrayName = Messages.GetText(NameMessage).Split('\n');
            if (CharacterNumber >= ArrayName.Length)
            {
                return Member.Character.Name;
            }

            return ArrayName[CharacterNumber];
        }

        private string GetWeaponText(OwnedWeapon TextWeapon, DarkCloud2PartyGoods Goods)
        {
            DarkCloud2ItemInfo Info = Goods.GetWeaponInfo(TextWeapon);
            string Text = string.Empty;
            if (Info != null)
            {
                Text = ActionCommandWindow.Fill(Messages.GetText(Info.MessageNumber + DescriptionMessageBase), QuoteWeapon(TextWeapon), 1);
            }

            if (Text.Length == 0)
            {
                return TextWeapon.GetNameWithLevel();
            }

            return Text;
        }

        public string GetItemText(PartyBagSlot Slot, DarkCloud2ItemTable ItemTable)
        {
            string Name = GetSlotName(Slot, ItemTable);
            DarkCloud2ItemInfo Info = ItemTable.GetInfo(Slot.ItemNumber);
            if (Info == null)
            {
                return Name;
            }

            if (Slot.ItemNumber == DarkCloud2ItemTable.ItemSpectol)
            {
                return ActionCommandWindow.Fill(Messages.GetText(Info.MessageNumber + DescriptionMessageBase), Quote(Slot.Attach.Name), Name, 0,
                    Slot.Attach.SpectrumValue);
            }

            string Text = ActionCommandWindow.Fill(Messages.GetText(Info.MessageNumber + DescriptionMessageBase), Quote(Name), Slot.Count);
            if (Text.Length == 0)
            {
                return Name;
            }

            return Text;
        }

        /// <summary>
        /// A name as the description board gives it.
        /// </summary>
        public static string Quote(string Name)
        {
            return "\"" + Name + "\"";
        }

        /// <summary>
        /// The name of a weapon between the brackets of a name the player gave, or as the others.
        /// </summary>
        public static string QuoteWeapon(OwnedWeapon NamedWeapon)
        {
            if (NamedWeapon.GivenName != string.Empty)
            {
                return "\u3010" + NamedWeapon.GetNameWithLevel() + "\u3011";
            }

            return Quote(NamedWeapon.GetNameWithLevel());
        }

        /// <summary>
        /// GetName: a fish by the name it was given, a Synth Sphere by what it was made of.
        /// </summary>
        public static string GetSlotName(PartyBagSlot Slot, DarkCloud2ItemTable ItemTable)
        {
            if (Slot.Fish.IsNamed)
            {
                return Slot.Fish.Name;
            }

            if (Slot.ItemNumber == DarkCloud2ItemTable.ItemSpectol)
            {
                return Slot.Attach.GetNameWithLevel();
            }

            return ItemTable.GetName(Slot.ItemNumber);
        }

        private void DrawDescription(CustomSpriteBatch g, string Text)
        {
            if (Text.Length == 0)
            {
                return;
            }

            Rectangle Place = DescriptionPlace;
            Place.Offset(0, (int)DescriptionDrop);
            Interface.BeginMenu(g, false, Rectangle.Empty);
            Window.DrawVersatile4(g, Place, 1f, FullAlpha);
            string[] ArrayLine = Text.Split('\n');
            for (int L = 0; L < ArrayLine.Length; ++L)
            {
                Interface.Font.DrawPlainText(g, ArrayLine[L], Place.X + DescriptionMargin, Place.Y + DescriptionMargin + L * MessageFont.LineHeight, NameRed, NameGreen,
                    NameBlue, FullAlpha);
            }

            g.End();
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
        /// The weapon of the member's hand the cursor is on; the ridepod's energy pack comes before its arm.
        /// </summary>
        public OwnedWeapon GetHeldWeapon(ActionPartyMember Member)
        {
            if ((SideCursor == 0) == (CharacterNumber != ActionCharacter.CharacterRidepod))
            {
                return Member.HeldMainWeapon;
            }

            return Member.HeldSubWeapon;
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
                        Color WeaponColor = White;
                        if (CarriedInfo != null && CarriedInfo.ItemNumber == DarkCloud2ItemTable.ItemSpectol)
                        {
                            WeaponColor = GetPulseColor();
                        }

                        if (ListBag[Index] == TintedWeapon)
                        {
                            WeaponColor = TintColor;
                        }

                        DrawWeaponIcon(g, ListBag[Index], BoardX + 4 + C * KomaWidth, RowY + 4, WeaponColor);
                    }
                    else if (Index < EntryCount)
                    {
                        int SlotIndex = ListItemSlot[Index - ListBag.Count];
                        Color IconColor = White;
                        if (SlotIndex == CarriedSlot)
                        {
                            IconColor = BrightSkyInterface.GetAlpha(CarriedSourceAlpha);
                        }
                        else if (SlotIndex >= PartyBag.BoardSize)
                        {
                            IconColor = BrightSkyInterface.GetColor(OverRed + (int)(OverPulse * Math.Sin(OverStep * Counter)), OverOther, OverOther, FullAlpha);
                        }
                        else if (ListNeededItem.Contains(SlotIndex))
                        {
                            IconColor = GetPulseColor();
                        }

                        if (SlotIndex == TintedSlot)
                        {
                            IconColor = TintColor;
                        }

                        if (IconColor.A > 0)
                        {
                            DrawSlotIcon(g, Bag.ArraySlot[SlotIndex], ItemTable, BoardX + 4 + C * KomaWidth, RowY + 4, IconColor);
                        }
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
                            DrawDigits(g, DigitSheet, DigitSource, BoardX + C * KomaWidth + BoardCountX, RowY + BoardCountY, ShownCount, 1, DigitSource.Width, 0, CountColor);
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
        /// MENU_ITEM_ICON_HIGHLIGHT: darker, then brighter.
        /// </summary>
        private Color GetPulseColor()
        {
            int Shade = FullAlpha + PulseDarker;
            if (Counter % PulsePeriod >= PulsePeriod / 2)
            {
                Shade = FullAlpha + PulseBrighter;
            }

            return BrightSkyInterface.GetColor(Shade, Shade, Shade, FullAlpha);
        }

        /// <summary>
        /// DrawOneItem: a pile's icon over its shadow, or the shining one of a Synth Sphere, which has the shape of what it was made of.
        /// </summary>
        private void DrawSlotIcon(CustomSpriteBatch g, PartyBagSlot Slot, DarkCloud2ItemTable ItemTable, int X, int Y, Color IconColor)
        {
            if (Slot.ItemNumber == DarkCloud2ItemTable.ItemSpectol)
            {
                SphereIcon.Draw(g, Interface, ItemTable.GetInfo(Slot.Attach.SourceItem), X, Y, Counter, IconColor.A / 255f);
                return;
            }

            DarkCloud2ItemInfo Info = ItemTable.GetInfo(Slot.ItemNumber);
            Interface.DrawItemIcon(g, Info, X + IconShadow, Y + IconShadow, BrightSkyInterface.GetColor(0, 0, 0, IconShadowAlpha));
            Interface.DrawItemIcon(g, Info, X, Y, IconColor);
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
        /// CalcCursorPosition: the place of the panel the hand is on, where the frame goes.
        /// </summary>
        private Vector2 GetFrameTarget()
        {
            if (Panel == Panels.Bag)
            {
                float CellY = GetBoardTop(TopLine) + (Cursor / BoardColumns) * KomaHeight;
                CellY = MathHelper.Clamp(CellY, BoardPosition.Y + 20f, BoardPosition.Y + 270f);
                return new Vector2(BoardPosition.X + (Cursor % BoardColumns) * KomaWidth + 16f + 4f - 8f, CellY + 4f - 10f);
            }

            string FormName = CharacterFormName;
            Vector2 FormPosition = CharacterFormPosition;
            string PlaceName = "chr_cur";
            float Lift = 0f;
            switch (Panel)
            {
                case Panels.Active:
                    PlaceName = "c_i" + SideCursor;
                    Lift = ActiveFrameLift;
                    break;

                case Panels.Equipment:
                    PlaceName = "c_w" + SideCursor;
                    break;

                case Panels.Bait:
                    PlaceName = "esac";
                    break;

                case Panels.Weapon:
                case Panels.WeaponStatus:
                    PlaceName = "chrpos";
                    if (Panel == Panels.WeaponStatus)
                    {
                        PlaceName = "index" + SideCursor;
                    }

                    FormPosition = WeaponFormPosition;
                    FormName = WeaponFormName;
                    if (DarkCloud2FishingRod.IsRod(StatusWeapon))
                    {
                        FormName = RodFormName;
                    }
                    break;
            }

            MenuFormPart Place = Layout.GetForm(FormName).GetPart(PlaceName);
            return FormPosition + new Vector2(Place.X, Place.Y - Lift);
        }

        /// <summary>
        /// The place plus the panel's cur_off of item.cfg. The cursor form moves toward it by halves (MenuPosStep).
        /// </summary>
        private Vector2 GetCursorTarget()
        {
            if (IsHandElsewhere)
            {
                return HandGoal;
            }

            if (RodAbility != NoAbility)
            {
                MenuFormPart AbilityPart = Layout.GetForm(RodFormName).GetPart("index" + RodAbility);
                return WeaponFormPosition + new Vector2(AbilityPart.X + AbilityHandX, AbilityPart.Y + AbilityHandY);
            }

            string ShiftName = ArrayHandShiftName[(int)Panel];
            if (Panel == Panels.Character && CharacterNumber == ActionCharacter.CharacterRidepod)
            {
                ShiftName = MachineHandShiftName;
            }
            else if (Panel == Panels.Character && CharacterNumber == ActionCharacter.CharacterMonster)
            {
                ShiftName = MonsterHandShiftName;
            }

            Point Shift;
            Layout.DicEtcByName.TryGetValue(ShiftName, out Shift);
            return GetFrameTarget() + new Vector2(Shift.X, Shift.Y);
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

            if (CarriedInfo != null && CarriedInfo.ItemNumber == DarkCloud2ItemTable.ItemSpectol)
            {
                SphereIcon.Draw(g, Interface, CarriedSource, (int)X + CarriedIconOffset, (int)Y + CarriedIconOffset, Counter, 1f);
            }
            else
            {
                Interface.DrawItemIcon(g, CarriedInfo, (int)X + CarriedIconOffset, (int)Y + CarriedIconOffset, BrightSkyInterface.GetAlpha(FullAlpha));
            }

            g.Draw(CursorSheet, new Rectangle((int)X + 3, (int)Y + 3, HandSource.Width, HandSource.Height), HandSource, BrightSkyInterface.GetAlpha(0x80));
        }

        private void ClearValues()
        {
            DicNumberByPart.Clear();
            DicWidthByPart.Clear();
            DicIconByPart.Clear();
            DicIconSheetByPart.Clear();
            DicColorByPart.Clear();
            DicPlaceByPart.Clear();
            ListHiddenPart.Clear();
        }

        /// <summary>
        /// MenuPosFormValueSet for the page of a member.
        /// </summary>
        private void SetMemberValues(ActionPartyMember Member, int Life, MonsterBadge Badge, PartyBag Bag, DarkCloud2ItemTable ItemTable,
            DarkCloud2PartyGoods Goods)
        {
            DicNumberByPart["hp0"] = Life;
            DicNumberByPart["hp1"] = Member.MaximumHP;
            DicNumberByPart["DEF"] = Member.Defense;
            if (CharacterNumber == ActionCharacter.CharacterRidepod)
            {
                SetRidepodValues(Member, Life, Bag, Goods);
                return;
            }

            DicWidthByPart["hp_bar"] = (int)(168f * GetRate(Life, Member.MaximumHP));
            if (CharacterNumber == ActionCharacter.CharacterMonster)
            {
                SetMonsterValues(Member, Badge);
                return;
            }

            SetHeldWeapon(Member.HeldMainWeapon, "0", "wep0", "batu0");
            SetHeldWeapon(Member.HeldSubWeapon, "1", "wep1", "batu1");
            SetFishingValues(Member.HeldMainWeapon, Bag, ItemTable, CharacterNumber);
            SetActiveItems(Bag.GetActiveItems(CharacterNumber), ItemTable);
        }

        /// <summary>
        /// form_view2: the fuel with its needle, the capacity the parts take of the core's, the body's defence and that of the Shield Kits out of
        /// what the core takes, the WHP of the arm and the ABS.
        /// </summary>
        private void SetRidepodValues(ActionPartyMember Member, int Life, PartyBag Bag, DarkCloud2PartyGoods Goods)
        {
            DicNumberByPart["DEF"] = Member.Character.Defense;
            DicNumberByPart["capuse"] = DarkCloud2PartyGoods.GetUsedCapacity(Member);
            DicNumberByPart["capmax"] = Goods.GetCapacity();
            DicNumberByPart["shkitn"] = Member.DefenseBonus;
            DicNumberByPart["shkitm"] = DarkCloud2PartyGoods.GetShieldDefense(Goods.GetShieldLimit());
            int FuelWidth = (int)(140f * GetRate(Life, Member.MaximumHP));
            DicWidthByPart["hp_bar"] = FuelWidth;
            MenuFormPart FuelBar = Layout.GetForm(CharacterFormName).GetPart("hp_bar");
            DicPlaceByPart["needle"] = new Point(FuelBar.X + FuelWidth - 4, FuelBar.Y - 10);
            if (!Bag.HasVoiceUnit)
            {
                ListHiddenPart.Add(VoicePartName);
            }
            else if (Bag.IsVoiceOn)
            {
                MenuFormPart VoicePart = Layout.GetForm(CharacterFormName).GetPart(VoicePartName);
                float Sway = VoiceSway * (float)Math.Sin(VoiceTurn * (Counter % VoiceFrames));
                DicPlaceByPart[VoicePartName] = new Point((int)(VoicePart.X + Sway), (int)(VoicePart.Y - Sway));
            }

            ListHiddenPart.Add("batu0");
            if (Member.HeldSubWeapon != null)
            {
                DicIconByPart["wep2"] = Member.HeldSubWeapon.Definition.IconIndex;
            }

            if (Member.HeldMainWeapon != null)
            {
                int WHP = (int)Math.Ceiling(Member.HeldMainWeapon.WHP);
                DicIconByPart["wep0"] = Member.HeldMainWeapon.Definition.IconIndex;
                DicNumberByPart["whp00"] = WHP;
                DicNumberByPart["whp01"] = Member.HeldMainWeapon.MaximumWHP;
                DicWidthByPart["whp_bar"] = (int)(108f * GetRate(WHP, Member.HeldMainWeapon.MaximumWHP));
                DicNumberByPart["corep"] = (int)Member.HeldMainWeapon.Abs;
                if (WHP <= 0)
                {
                    ListHiddenPart.Remove("batu0");
                }
            }
        }

        /// <summary>
        /// form_view3: the attack and the defence of the badge at its level, its WHP and its ABS.
        /// </summary>
        private void SetMonsterValues(ActionPartyMember Member, MonsterBadge Badge)
        {
            int WHP = (int)Math.Ceiling(Badge.HP);
            int Attack = 0;
            if (Member.MainWeapon != null)
            {
                Attack = Member.MainWeapon.Attack;
            }

            DicNumberByPart["at"] = Badge.GetAttack(Attack);
            DicNumberByPart["def"] = Badge.GetDefense(Member.Character.Defense);
            DicNumberByPart["whp0"] = WHP;
            DicNumberByPart["whp1"] = (int)Badge.MaximumHP;
            DicWidthByPart["whp_bar"] = (int)(140f * GetRate(WHP, Badge.MaximumHP));
            DicWidthByPart["abs"] = (int)(140f * GetRate(Badge.ABS, Badge.MaximumABS));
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

            PartyBagSlot Bait = DarkCloud2FishingRod.GetBait(MainWeapon, Bag);
            if (new DarkCloud2FishingRod(MainWeapon).IsLureRod)
            {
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
            int WHP = (int)Math.Ceiling(ShownWeapon.WHP);
            DicWidthByPart["hp_bar"] = (int)(94f * GetRate(WHP, ShownWeapon.MaximumWHP));
            DicWidthByPart["abs_bar"] = (int)(94f * GetRate(ShownWeapon.Abs, WeaponGrowth.GetAbsMaximum(ShownWeapon)));
            DicNumberByPart["hp0"] = WHP;
            DicNumberByPart["hp1"] = ShownWeapon.MaximumWHP;
            DicNumberByPart[ArrayStatusPart[0]] = ShownWeapon.Attack;
            DicNumberByPart[ArrayStatusPart[1]] = ShownWeapon.Endurance;
            for (int E = 0; E < ShownWeapon.ArrayElement.Length && E + 2 < ArrayStatusPart.Length; ++E)
            {
                DicNumberByPart[ArrayStatusPart[E + 2]] = ShownWeapon.ArrayElement[E];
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

                Point Place;
                if (!DicPlaceByPart.TryGetValue(ActivePart.Name, out Place))
                {
                    Place = new Point(ActivePart.X, ActivePart.Y);
                }

                int X = FormX + Place.X;
                int Y = FormY + Place.Y;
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
                            g.Draw(IconSheet, new Rectangle(X, Y, ActivePart.Width, ActivePart.Height), Cell, BrightSkyInterface.GetAlpha(0x80) * FormOpacity);
                        }
                        break;

                    case MenuFormPart.PartKinds.FillBox:
                        Color BoxColor = new Color(ActivePart.PartColor.R, ActivePart.PartColor.G, ActivePart.PartColor.B);
                        Interface.FillBox(g, X, Y, X + ActivePart.Width, Y + ActivePart.Height, BoxColor * FormOpacity);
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

            Color PartColor;
            if (!DicColorByPart.TryGetValue(ActivePart.Name, out PartColor))
            {
                PartColor = BrightSkyInterface.GetColor(ActivePart.PartColor.R, ActivePart.PartColor.G, ActivePart.PartColor.B, ActivePart.PartColor.A) * FormOpacity;
            }

            if (ActivePart.HasShadow)
            {
                Color Shadow = BrightSkyInterface.GetColor(0, 0, 0, ActivePart.PartColor.A / 3) * FormOpacity;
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
                DigitCount = Math.Max(DigitCount, Padding);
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

            Color DigitColor;
            if (!DicColorByPart.TryGetValue(ActivePart.Name, out DigitColor))
            {
                DigitColor = BrightSkyInterface.GetColor(ActivePart.PartColor.R, ActivePart.PartColor.G, ActivePart.PartColor.B, ActivePart.PartColor.A);
            }

            DrawDigits(g, Sheet, Source, PutX, PutY, Value, Math.Max(1, Padding), Step, ActivePart.Height, DigitColor * FormOpacity);
        }

        /// <summary>
        /// The digits right to left from X, at least LeastCount of them, each Step apart and Lift higher than the one before; Source is the 0 of the
        /// sheet's row.
        /// </summary>
        private static void DrawDigits(CustomSpriteBatch g, Texture2D Sheet, Rectangle Source, int X, int Y, int Value, int LeastCount, int Step, int Lift,
            Color DigitColor)
        {
            int DrawnCount = 0;
            int Remaining = Value;
            do
            {
                X -= Step;
                Rectangle DigitSource = new Rectangle(Source.X + Source.Width * (Remaining % 10), Source.Y, Source.Width, Source.Height);
                g.Draw(Sheet, new Rectangle(X, Y, Source.Width, Source.Height), DigitSource, DigitColor);
                Y -= Lift;
                Remaining /= 10;
                ++DrawnCount;
            }
            while (Remaining > 0 || DrawnCount < LeastCount);
        }

        private void DrawWeaponIcon(CustomSpriteBatch g, OwnedWeapon ShownWeapon, int X, int Y, Color IconColor)
        {
            if (ShownWeapon.Definition.IconIndex < 0)
            {
                return;
            }

            Rectangle Cell = BrightSky2Interface.GetIconCell(ShownWeapon.Definition.IconIndex);
            g.Draw(Interface.WeaponIconSheet, new Rectangle(X + IconShadow, Y + IconShadow, BrightSky2Interface.ItemIconWidth, BrightSky2Interface.ItemIconHeight), Cell,
                BrightSkyInterface.GetColor(0, 0, 0, IconShadowAlpha));
            g.Draw(Interface.WeaponIconSheet, new Rectangle(X, Y, BrightSky2Interface.ItemIconWidth, BrightSky2Interface.ItemIconHeight), Cell, IconColor);
            if (ListReadyWeapon.Contains(ShownWeapon))
            {
                DrawBuildUpMark(g, Interface, X + BuildUpMarkX, Y + BuildUpMarkY, Counter);
            }
        }

        /// <summary>
        /// MENU_ITEM_ICON_BUILD_UP: two arrows going up.
        /// </summary>
        public static void DrawBuildUpMark(CustomSpriteBatch g, BrightSky2Interface Interface, int X, int Y, int Time)
        {
            float Rise = Time * BuildUpMarkStep % BuildUpMarkRise;
            g.Draw(Interface.ItemIconSheet, new Vector2(X, Y - Rise), BuildUpMark, Color.White);
            g.Draw(Interface.ItemIconSheet, new Vector2(X, Y - Rise + BuildUpMarkGap), BuildUpMark, Color.White);
        }

        public Texture2D GetSheet(string SheetName)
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
