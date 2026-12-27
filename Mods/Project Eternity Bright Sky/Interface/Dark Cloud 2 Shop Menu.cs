using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The shops' menu (CShopMenu, shop.cfg): the goods at the left with their prices and how many the party has, the party's board at the right, whose items a
    /// shop that takes gilda buys, and the trade board where the number is chosen before the question. The screen moves the piles of the board itself when Update
    /// asks for it.
    /// </summary>
    public class DarkCloud2ShopMenu
    {
        public enum MenuResults { None, Closed, Sold, Pick, Place, Drop }

        private enum Steps { Closed, Opening, Goods, Board, Trade, Ask, Warning, Closing }

        private const int SoundCursor = 0;
        private const int SoundDecide = 1;
        private const int SoundRefused = 5;

        /// <summary>
        /// The messages of each currency start at its own number: how many, too dear, and the question.
        /// </summary>
        private const int MessagePrice = 1000;
        private const int MessageNotForSale = 1002;
        private const int MessageHeldEnough = 1003;
        private const int MessageNoRoom = 1012;
        private const int MessageSell = 1020;
        private const int MessageSellAsk = 1014;
        private const int MessageGiftAsk = 1080;
        private const int MessageTooDearOffset = 1;
        private const int MessageAskOffset = 3;
        private static readonly int[] ArrayBuyMessage = { 1010, 1030, 1060 };
        private const int DescriptionMessageBase = 10000;
        private const int ChoiceNo = 1;

        private const int FadeFrames = 15;
        private const int CloseFrames = 30;
        private const int FlashFrames = 8;
        private const int ShownLineCount = 6;
        private const int PageStep = 5;
        private const int LineHeight = 44;
        private const float SlideRate = 4f;
        private const float HandRate = 2f;
        private const int LastBoardRow = 4;
        private const int CountPageStep = 10;
        private const int CursorCount = 0;
        private const int CursorQuit = 1;

        /// <summary>
        /// The forms and the parts of shop.cfg the menu sets.
        /// </summary>
        private const string TilePicture = "タイル";
        private const string NameFormName = "店名ボード";
        private const string GoodsFormName = "品物ボード";
        private const string TradeFormName = "売買ボード";
        private const string RidepodAbsFormName = "EXPBRD";
        private const string MedalFormName = "MEDALBRD";
        private const string InAction = "中へ";
        private const string PrizeListPart = "SP";
        private const string BarTopPart = "b0";
        private const string BarMiddlePart = "b1";
        private const string BarBottomPart = "b2";
        private const string BarMiddlePicture = "品物バー中";
        private const string AbsNumberPart = "corep";
        private const string MedalNumberPart = "num";
        private const string CountPart = "数";
        private const string UnitPricePart = "単品";
        private const string TotalPart = "合計";
        private const string UpArrowPart = "矢印上";
        private const string DownArrowPart = "矢印下";
        private const string VoiceUnitPart = "VOICEUNIT";
        private const string HimarraPart = "ヒマーラ";
        private const string EachPart = "each";
        private static readonly string[][] ArrayCurrencyPart = { new string[] { "ギルダ１", "ギルダ２" }, new string[] { "EXP1", "EXP2" }, new string[] { "枚1", "枚2" } };
        private static readonly string[] ArraySheetName = { BrightSky2Content.ShopMenuPictureName, BrightSky2Content.TradeBoardPictureName, "item0", "mnmain" };

        /// <summary>
        /// The places on the forms that are not parts (FUNCINFO) and those the menu works out.
        /// </summary>
        private const int TileWidth = 256;
        private const int TileHeight = 128;
        private const int ShopNameCenter = 105;
        private const int ShopNameTop = 14;
        private const int BarLeft = 203;
        private const int BarTop = 40;
        private const int BarPieceHeight = 10;
        private const int BarLength = 270;
        private const int ListLeft = 30;
        private const int ListTop = 118;
        private static readonly Rectangle ListClip = new Rectangle(1, 116, 400, 270);
        private const int SeparatorTop = 40;
        private const int HeldBoardLeft = 128;
        private const int HeldCenter = 157;
        private const int HeldTop = 12;
        private const int PriceRight = 92;
        private const int PriceTop = 16;
        private const int MarkTop = 22;
        private const int AbsMarkShift = 6;
        private const int MedalShift = -12;
        private const int GoodsHandLeft = 2;
        private const int GoodsHandTop = 122;
        private static readonly Point TradeIconPlace = new Point(32, 50);
        private static readonly Point[] ArrayTradeTextPlace = { new Point(20, 20), new Point(114, 44), new Point(32, 105) };
        private static readonly Point[] ArrayTradeHandPlace = { new Point(10, 138), new Point(130, 138) };
        private static readonly Rectangle DescriptionPlace = new Rectangle(230, 310, 272, 102);
        private const int DescriptionMargin = 16;
        private const int PriceWindowMarginX = 14;
        private const int PriceWindowMarginY = 9;
        private const int PriceWindowMinimum = 60;
        private const int PriceWindowRight = BrightSky2Interface.ScreenWidth - 40;
        private const int PriceWindowDrop = 50;
        private const int PriceWindowRise = 80;
        private const int NotForSaleRise = 50;
        private const int PriceWindowTurnRow = 3;
        private const int CellCenter = 20;

        private static readonly Rectangle SeparatorSource = new Rectangle(0, 142, 176, 6);
        private static readonly Rectangle HeldBoardSource = new Rectangle(62, 148, 48, 40);
        private static readonly Rectangle HeldDigitSource = new Rectangle(0, 212, 11, 20);
        private static readonly Rectangle PriceDigitSource = new Rectangle(0, 232, 11, 23);
        private static readonly Rectangle[] ArrayMarkSource = { new Rectangle(0, 196, 36, 16), new Rectangle(40, 196, 36, 16), new Rectangle(170, 158, 50, 16) };
        private static readonly Rectangle VoiceUnitSource = new Rectangle(110, 174, 34, 34);
        private static readonly Rectangle HimarraSource = new Rectangle(144, 174, 34, 34);
        private static readonly Rectangle MoonSource = new Rectangle(178, 174, 34, 34);
        private static readonly Rectangle SunSource = new Rectangle(212, 174, 34, 34);

        private const int FullAlpha = 128;
        private const int TextRed = 0x6B;
        private const int TextGreen = 0x6A;
        private const int TextBlue = 0x68;
        private static readonly Color TooDearColor = new Color(0x80, 0x14, 0x14, 0x80);
        private static readonly Color PriceWindowColor = new Color(0x27 * 2, 0x20 * 2, 0x20 * 2);
        private static readonly Color NotForSaleColor = new Color(0x3B * 2, 0x16 * 2, 0x16 * 2);
        private static readonly Color FlashColor = new Color(0x48, 0x48, 0x48);

        private readonly BrightSky2Interface Interface;
        private readonly MessageWindow Window;
        private readonly ActionCommandWindow Commands;
        private readonly MenuMessageBank Messages;
        private readonly MenuMessageBank ShopNames;
        private readonly ActionItemMenu Board;
        private readonly DarkCloud2PartyGoods Party;
        private readonly PartyBag Bag;
        private readonly DarkCloud2ItemTable ItemTable;
        private readonly MenuLayout Layout;
        private readonly MenuFormPainter Painter;
        private readonly Texture2D Sheet;
        private readonly Dictionary<string, Vector2> DicFormPosition;

        private DarkCloud2Shop Shop;
        private List<int> ListGoods;
        private List<int> ListHeldCount;
        private bool IsShieldKitChosen;
        private Steps Step;
        private int StepFrames;
        private int UpdateCount;
        private int GoodsCursor;
        private int GoodsTop;
        private float GoodsPosition;
        private float BarPosition;
        private Vector2 HandPosition;

        /// <summary>
        /// The trade under way: whether the party sells, the item, the pile or the weapon it sells, and how many at what price.
        /// </summary>
        private bool IsSale;
        private int TradedItem;
        private PartyBagSlot SoldSlot;
        private OwnedWeapon SoldWeapon;
        private int UnitPrice;
        private int TradeCount;
        private int MaximumCount;
        private int TradeCursor;
        private int UpFlash;
        private int DownFlash;

        /// <summary>
        /// The system's sounds the update asks for.
        /// </summary>
        public readonly List<int> ListSound;

        public DarkCloud2ShopMenu(GraphicsDevice Device, BrightSky2Interface Interface, MessageWindow Window, ActionCommandWindow Commands, MenuMessageBank Messages,
            ActionItemMenu Board, DarkCloud2PartyGoods Party, PartyBag Bag, DarkCloud2ItemTable ItemTable, List<string> ListLoadError)
        {
            this.Interface = Interface;
            this.Window = Window;
            this.Commands = Commands;
            this.Messages = Messages;
            this.Board = Board;
            this.Party = Party;
            this.Bag = Bag;
            this.ItemTable = ItemTable;
            string MenuPath = BrightSky2Content.DataPath + BrightSky2Content.MenuDataFolder;
            ShopNames = new MenuMessageBank(MenuPath + BrightSky2Content.ShopNameFile, Interface.Font, false, ListLoadError);
            Layout = new MenuLayout();
            string[] ArrayScriptName = { BrightSky2Content.CommonMenuScriptName, BrightSky2Content.ShopMenuScriptName };
            foreach (string ScriptName in ArrayScriptName)
            {
                if (File.Exists(MenuPath + ScriptName))
                {
                    Layout.AddScript(System.Text.CodePagesEncodingProvider.Instance.GetEncoding(932).GetString(File.ReadAllBytes(MenuPath + ScriptName)));
                }
                else
                {
                    ListLoadError.Add("Missing " + MenuPath + ScriptName);
                }
            }

            Painter = new MenuFormPainter(Interface, Layout);
            foreach (string SheetName in ArraySheetName)
            {
                Painter.AddSheet(SheetName, BrightSky2Interface.LoadSheet(Device, BrightSky2Content.GetTexturePath(BrightSky2Content.MenuTextureFolder, SheetName),
                    ListLoadError));
            }

            Sheet = Painter.GetSheet(BrightSky2Content.ShopMenuPictureName);
            DicFormPosition = new Dictionary<string, Vector2>();
            ListSound = new List<int>();
            Shop = null;
            ListGoods = new List<int>();
            ListHeldCount = new List<int>();
            IsShieldKitChosen = false;
            Step = Steps.Closed;
            StepFrames = 0;
            UpdateCount = 0;
            GoodsCursor = 0;
            GoodsTop = 0;
            GoodsPosition = 0f;
            BarPosition = 0f;
            HandPosition = Vector2.Zero;
            IsSale = false;
            TradedItem = 0;
            SoldSlot = null;
            SoldWeapon = null;
            UnitPrice = 0;
            TradeCount = 1;
            MaximumCount = 1;
            TradeCursor = CursorCount;
            UpFlash = 0;
            DownFlash = 0;
        }

        public bool IsOpen
        {
            get
            {
                return Step != Steps.Closed;
            }
        }

        /// <summary>
        /// The player is taken elsewhere: the menu is gone at once.
        /// </summary>
        public void CloseAtOnce()
        {
            Step = Steps.Closed;
        }

        /// <summary>
        /// The item the last trade bought, 0 when the party sold.
        /// </summary>
        public int BoughtItem
        {
            get
            {
                if (IsSale)
                {
                    return 0;
                }

                return TradedItem;
            }
        }

        public void Open(DarkCloud2Shop NewShop)
        {
            Shop = NewShop;
            IsShieldKitChosen = false;
            Step = Steps.Opening;
            StepFrames = 0;
            UpdateCount = 0;
            GoodsCursor = 0;
            GoodsTop = 0;
            GoodsPosition = 0f;
            BarPosition = 0f;
            UpFlash = 0;
            DownFlash = 0;
            IsSale = false;
            ListSound.Clear();
            string[] ArraySlidingForm = { NameFormName, RidepodAbsFormName, MedalFormName };
            foreach (string FormName in ArraySlidingForm)
            {
                DicFormPosition[FormName] = Layout.GetForm(FormName).StartPosition;
            }

            RefreshGoods();
            Board.OpenShop();
            HandPosition = GetHandGoal();
        }

        private void RefreshGoods()
        {
            ListGoods = Shop.GetGoods(Party, IsShieldKitChosen);
            ListHeldCount.Clear();
            foreach (int SoldItem in ListGoods)
            {
                ListHeldCount.Add(Party.GetCount(SoldItem));
            }

            ScrollGoods();
        }

        private void ScrollGoods()
        {
            GoodsCursor = Math.Max(0, Math.Min(GoodsCursor, ListGoods.Count - 1));
            GoodsTop = Math.Max(0, Math.Min(GoodsTop, Math.Max(0, ListGoods.Count - ShownLineCount)));
            GoodsTop = Math.Max(Math.Min(GoodsTop, GoodsCursor), GoodsCursor - ShownLineCount + 1);
        }

        private int GetEntryCount()
        {
            return Bag.WeaponCount + ActionItemMenu.GetBoardItems(Bag).Count;
        }

        private float GetBarHeight()
        {
            return BarLength * ShownLineCount / (float)Math.Max(ShownLineCount, ListGoods.Count);
        }

        private float GetBarGoal()
        {
            if (ListGoods.Count <= ShownLineCount)
            {
                return 0f;
            }

            return (BarLength - GetBarHeight()) * GoodsTop / (ListGoods.Count - ShownLineCount);
        }

        private Vector2 GetHandGoal()
        {
            if (Step == Steps.Trade || Step == Steps.Ask || Step == Steps.Warning)
            {
                Vector2 TradePosition = Layout.GetForm(TradeFormName).StartPosition;
                return TradePosition + new Vector2(ArrayTradeHandPlace[TradeCursor].X, ArrayTradeHandPlace[TradeCursor].Y);
            }

            return new Vector2(GoodsHandLeft, GoodsHandTop + (GoodsCursor - GoodsTop) * LineHeight);
        }

        public MenuResults Update(VillageMenuPad Pad)
        {
            ListSound.Clear();
            ++UpdateCount;
            ++StepFrames;
            UpFlash = Math.Max(0, UpFlash - 1);
            DownFlash = Math.Max(0, DownFlash - 1);
            GoodsPosition += (GoodsTop * LineHeight - GoodsPosition) / SlideRate;
            BarPosition += (GetBarGoal() - BarPosition) / SlideRate;
            SlideForm(NameFormName);
            SlideForm(RidepodAbsFormName);
            SlideForm(MedalFormName);
            MenuResults Result = MenuResults.None;
            if (Step == Steps.Board)
            {
                Result = UpdateBoard(Pad);
            }
            else
            {
                Board.StepBoard(GetEntryCount());
                switch (Step)
                {
                    case Steps.Opening:
                        if (StepFrames >= FadeFrames)
                        {
                            LeaveTrade();
                        }
                        break;

                    case Steps.Goods:
                        UpdateGoods(Pad);
                        break;

                    case Steps.Trade:
                        UpdateTrade(Pad);
                        break;

                    case Steps.Ask:
                        Result = UpdateAsk(Pad);
                        break;

                    case Steps.Warning:
                        UpdateWarning(Pad);
                        break;

                    case Steps.Closing:
                        if (StepFrames >= CloseFrames)
                        {
                            Step = Steps.Closed;
                            Result = MenuResults.Closed;
                        }
                        break;
                }
            }

            HandPosition += (GetHandGoal() - HandPosition) / HandRate;
            return Result;
        }

        private void SlideForm(string FormName)
        {
            Vector4 Action = Layout.GetForm(FormName).DicActionByName[InAction];
            Vector2 Position = DicFormPosition[FormName];
            Position.X += (Action.X - Position.X) / Action.Z;
            Position.Y += (Action.Y - Position.Y) / Action.W;
            DicFormPosition[FormName] = Position;
        }

        private void StartClosing()
        {
            ListSound.Add(SoundRefused);
            Step = Steps.Closing;
            StepFrames = 0;
        }

        private void UpdateGoods(VillageMenuPad Pad)
        {
            int OldCursor = GoodsCursor;
            GoodsCursor += Pad.GetLineStep(PageStep);
            ScrollGoods();
            if (Pad.IsRightPressed)
            {
                Step = Steps.Board;
                Board.EnterBoard(Math.Min(GoodsCursor - GoodsTop + 1, LastBoardRow));
                ListSound.Add(SoundCursor);
                return;
            }

            if (GoodsCursor != OldCursor)
            {
                ListSound.Add(SoundCursor);
            }

            if (Pad.IsCancelPressed)
            {
                StartClosing();
            }
            else if (Pad.IsConfirmPressed)
            {
                StartBuying(ListGoods[GoodsCursor]);
            }
        }

        private void ShowWarning(string Text)
        {
            Step = Steps.Warning;
            Commands.OpenNotice(Text);
            ListSound.Add(SoundRefused);
        }

        /// <summary>
        /// The trade board opens for as many as the bag has room for and the party may hold.
        /// </summary>
        private void StartBuying(int ItemNumber)
        {
            IsSale = false;
            TradedItem = ItemNumber;
            SoldSlot = null;
            SoldWeapon = null;
            TradeCount = 0;
            int Room = Party.GetRoom(ItemNumber);
            int HeldRoom = ItemTable.GetMaximum(ItemNumber) - Party.GetCount(ItemNumber);
            if (Room <= 0)
            {
                ShowWarning(Messages.GetText(MessageNoRoom));
                return;
            }

            if (HeldRoom <= 0)
            {
                ShowWarning(ActionCommandWindow.Fill(Messages.GetText(MessageHeldEnough), ItemTable.GetName(ItemNumber), 0));
                return;
            }

            MaximumCount = Math.Min(Room, HeldRoom);
            if (ItemNumber == DarkCloud2ItemTable.ItemShieldKit)
            {
                MaximumCount = 1;
            }

            UnitPrice = Shop.GetBuyPrice(ItemNumber, Bag);
            if (Shop.IsGift)
            {
                TradeCount = 1;
                Step = Steps.Ask;
                ListSound.Add(SoundDecide);
                Commands.OpenAsk(ActionCommandWindow.Fill(Messages.GetText(MessageGiftAsk), ItemTable.GetName(ItemNumber), TradeCount), ChoiceNo);
                return;
            }

            OpenTrade();
        }

        private void OpenTrade()
        {
            TradeCount = 1;
            TradeCursor = CursorCount;
            Step = Steps.Trade;
            ListSound.Add(SoundDecide);
        }

        private MenuResults UpdateBoard(VillageMenuPad Pad)
        {
            List<OwnedWeapon> ListWeapon = Party.GetBagWeapons();
            List<int> ListItemSlot = ActionItemMenu.GetBoardItems(Bag);
            ActionItemMenu.MenuResults Result = Board.Update(ListWeapon.Count, ListItemSlot.Count, Pad.IsLeftPressed, Pad.IsRightPressed, Pad.IsUpPressed,
                Pad.IsDownPressed, Pad.IsConfirmPressed, Pad.IsCancelPressed, 0, Pad.IsSquarePressed);
            switch (Result)
            {
                case ActionItemMenu.MenuResults.Cursor:
                    ListSound.Add(SoundCursor);
                    break;

                case ActionItemMenu.MenuResults.Refused:
                    ListSound.Add(SoundRefused);
                    break;

                case ActionItemMenu.MenuResults.Leave:
                    if (ListGoods.Count > 0)
                    {
                        GoodsCursor = GoodsTop + Math.Max(0, Board.ShownRow - 1);
                        ScrollGoods();
                        Step = Steps.Goods;
                        HandPosition = GetHandGoal();
                        ListSound.Add(SoundCursor);
                    }
                    break;

                case ActionItemMenu.MenuResults.Close:
                    StartClosing();
                    break;

                case ActionItemMenu.MenuResults.Select:
                    StartSelling(ListWeapon, ListItemSlot);
                    break;

                case ActionItemMenu.MenuResults.Pick:
                    return MenuResults.Pick;

                case ActionItemMenu.MenuResults.Place:
                    return MenuResults.Place;

                case ActionItemMenu.MenuResults.Drop:
                    return MenuResults.Drop;
            }

            return MenuResults.None;
        }

        /// <summary>
        /// What the board's cursor is on: a weapon or a pile, its item and what the shop gives for one.
        /// </summary>
        private void ReadBoardEntry(List<OwnedWeapon> ListWeapon, List<int> ListItemSlot, out OwnedWeapon EntryWeapon, out PartyBagSlot EntrySlot, out int EntryItem,
            out int EntryPrice)
        {
            EntryWeapon = null;
            EntrySlot = null;
            EntryItem = 0;
            EntryPrice = 0;
            if (Board.Cursor < ListWeapon.Count)
            {
                EntryWeapon = ListWeapon[Board.Cursor];
                DarkCloud2ItemInfo Info = Party.GetWeaponInfo(EntryWeapon);
                if (Info != null)
                {
                    EntryItem = Info.ItemNumber;
                    EntryPrice = Shop.GetSellPrice(EntryWeapon, EntryItem);
                }
            }
            else if (Board.Cursor < ListWeapon.Count + ListItemSlot.Count)
            {
                EntrySlot = Bag.ArraySlot[ListItemSlot[Board.Cursor - ListWeapon.Count]];
                EntryItem = EntrySlot.ItemNumber;
                EntryPrice = Shop.GetSellPrice(EntrySlot);
            }
        }

        private void StartSelling(List<OwnedWeapon> ListWeapon, List<int> ListItemSlot)
        {
            ReadBoardEntry(ListWeapon, ListItemSlot, out SoldWeapon, out SoldSlot, out TradedItem, out UnitPrice);
            if (Shop.Currency != DarkCloud2Shop.Currencies.Gilda || UnitPrice <= 0)
            {
                ListSound.Add(SoundRefused);
                return;
            }

            IsSale = true;
            MaximumCount = 1;
            if (SoldSlot != null)
            {
                MaximumCount = SoldSlot.Count;
            }

            OpenTrade();
        }

        /// <summary>
        /// Back to the side the trade came from, or to the board when the shop has nothing left.
        /// </summary>
        private void LeaveTrade()
        {
            Step = Steps.Goods;
            if (IsSale)
            {
                Step = Steps.Board;
            }
            else if (ListGoods.Count == 0)
            {
                Step = Steps.Board;
                Board.EnterBoard(0);
            }
        }

        private void UpdateTrade(VillageMenuPad Pad)
        {
            int OldCount = TradeCount;
            int OldCursor = TradeCursor;
            if (Pad.IsLeftPressed)
            {
                TradeCursor = CursorCount;
            }

            if (Pad.IsRightPressed)
            {
                TradeCursor = CursorQuit;
            }

            if (TradeCursor == CursorCount)
            {
                int CountStep = -Pad.GetLineStep(0);
                if (Pad.IsPageUpPressed)
                {
                    CountStep -= CountPageStep;
                }

                if (Pad.IsPageDownPressed)
                {
                    CountStep += CountPageStep;
                    if (TradeCount == 1)
                    {
                        --CountStep;
                    }
                }

                TradeCount = Math.Min(Math.Max(1, TradeCount + CountStep), MaximumCount);
            }

            if (TradeCount != OldCount || TradeCursor != OldCursor)
            {
                ListSound.Add(SoundCursor);
            }

            if (TradeCount > OldCount)
            {
                UpFlash = FlashFrames;
                DownFlash = 0;
            }
            else if (TradeCount < OldCount)
            {
                UpFlash = 0;
                DownFlash = FlashFrames;
            }

            if (Pad.IsCancelPressed || (Pad.IsConfirmPressed && TradeCursor == CursorQuit))
            {
                ListSound.Add(SoundRefused);
                LeaveTrade();
                HandPosition = GetHandGoal();
            }
            else if (Pad.IsConfirmPressed)
            {
                AskTrade();
            }
        }

        private void AskTrade()
        {
            int Message = MessageSellAsk;
            if (!IsSale)
            {
                int FirstMessage = ArrayBuyMessage[(int)Shop.Currency];
                Message = FirstMessage + MessageAskOffset;
                if (UnitPrice * TradeCount > Party.GetFunds(Shop.Currency))
                {
                    ShowWarning(Messages.GetText(FirstMessage + MessageTooDearOffset));
                    return;
                }

                if (TradedItem == DarkCloud2ItemTable.ItemShieldKit)
                {
                    IsShieldKitChosen = true;
                }
            }

            ListSound.Add(SoundDecide);
            Step = Steps.Ask;
            Commands.OpenAsk(ActionCommandWindow.Fill(Messages.GetText(Message), ItemTable.GetName(TradedItem), string.Empty, TradeCount, UnitPrice * TradeCount), ChoiceNo);
        }

        private ActionCommandWindow.WindowResults UpdateWindow(VillageMenuPad Pad)
        {
            return Commands.Update(false, false, Pad.IsLeftPressed, Pad.IsRightPressed, Pad.IsConfirmPressed, Pad.IsCancelPressed);
        }

        private MenuResults UpdateAsk(VillageMenuPad Pad)
        {
            switch (UpdateWindow(Pad))
            {
                case ActionCommandWindow.WindowResults.Cursor:
                    ListSound.Add(SoundCursor);
                    break;

                case ActionCommandWindow.WindowResults.No:
                    ListSound.Add(SoundRefused);
                    Step = Steps.Trade;
                    if (Shop.IsGift)
                    {
                        LeaveTrade();
                    }
                    break;

                case ActionCommandWindow.WindowResults.Yes:
                    EndTrade();
                    return MenuResults.Sold;
            }

            return MenuResults.None;
        }

        private void EndTrade()
        {
            if (!IsSale)
            {
                Party.AddFunds(Shop.Currency, -UnitPrice * TradeCount);
                Party.BuyItem(TradedItem, TradeCount);
                Shop.EndPurchase(TradedItem);
            }
            else
            {
                Party.AddFunds(Shop.Currency, UnitPrice * TradeCount);
                if (SoldWeapon != null)
                {
                    Party.RemoveWeapon(SoldWeapon);
                }
                else
                {
                    SoldSlot.Remove(TradeCount);
                }
            }

            RefreshGoods();
            LeaveTrade();
            HandPosition = GetHandGoal();
        }

        /// <summary>
        /// Too dear goes back to the number, the bag's refusals to the goods.
        /// </summary>
        private void UpdateWarning(VillageMenuPad Pad)
        {
            if (UpdateWindow(Pad) != ActionCommandWindow.WindowResults.Closed)
            {
                return;
            }

            ListSound.Add(SoundDecide);
            if (TradeCount > 0)
            {
                Step = Steps.Trade;
                return;
            }

            LeaveTrade();
        }

        public void Draw(CustomSpriteBatch g)
        {
            Interface.BeginMenu(g, false, Rectangle.Empty);
            DrawTiles(g);
            DrawShopName(g);
            DrawGoodsBoard(g);
            g.End();
            DrawGoods(g);
            Board.DrawShopBoard(g, Party.GetBagWeapons(), Bag, ItemTable, Shop.Currency == DarkCloud2Shop.Currencies.Gilda);
            Interface.BeginMenu(g, false, Rectangle.Empty);
            DrawFunds(g);
            bool IsTrading = Step == Steps.Trade || Step == Steps.Ask || (Step == Steps.Warning && TradeCount > 0);
            bool IsOnBoard = Step == Steps.Board || (IsSale && (Step == Steps.Trade || Step == Steps.Ask || Step == Steps.Warning));
            DrawEntryTexts(g, IsOnBoard);
            if (IsTrading && !Shop.IsGift)
            {
                DrawTradeBoard(g);
            }

            if (Step == Steps.Goods || Step == Steps.Trade)
            {
                Window.DrawSelectCursor(g, (int)HandPosition.X, (int)HandPosition.Y, UpdateCount, FullAlpha);
            }

            g.End();
            if (Step == Steps.Board)
            {
                Board.DrawShopCursor(g);
            }

            if (Step == Steps.Ask || Step == Steps.Warning)
            {
                Commands.Draw(g);
            }

            DrawShade(g);
        }

        private void DrawShade(CustomSpriteBatch g)
        {
            float Shade = 0f;
            if (Step == Steps.Opening)
            {
                Shade = 1f - Math.Min(1f, StepFrames / (float)FadeFrames);
            }
            else if (Step == Steps.Closing)
            {
                Shade = Math.Min(1f, StepFrames / (float)CloseFrames);
            }

            if (Shade <= 0f)
            {
                return;
            }

            Interface.BeginMenu(g, false, Rectangle.Empty);
            Interface.FillBox(g, 0, 0, BrightSky2Interface.ScreenWidth, BrightSky2Interface.MenuHeight, Color.Black * Shade);
            g.End();
        }

        /// <summary>
        /// The background's tiles, moving by one each frame.
        /// </summary>
        private void DrawTiles(CustomSpriteBatch g)
        {
            Rectangle Source;
            Texture2D TileSheet = Painter.GetPicture(TilePicture, out Source);
            if (TileSheet == null)
            {
                return;
            }

            for (int Y = UpdateCount % TileHeight - TileHeight; Y < BrightSky2Interface.MenuHeight; Y += TileHeight)
            {
                for (int X = UpdateCount % TileWidth - TileWidth; X < BrightSky2Interface.ScreenWidth; X += TileWidth)
                {
                    g.Draw(TileSheet, new Rectangle(X, Y, TileWidth, TileHeight), Source, Color.White);
                }
            }
        }

        private void DrawShopName(CustomSpriteBatch g)
        {
            Vector2 Position = DicFormPosition[NameFormName];
            Painter.DrawForm(g, Layout.GetForm(NameFormName), Position);
            string ShopName = ShopNames.GetText(Shop.Number);
            DrawText(g, ShopName, (int)Position.X + ShopNameCenter - Interface.Font.GetTextWidth(ShopName) / 2, (int)Position.Y + ShopNameTop);
        }

        private void DrawGoodsBoard(CustomSpriteBatch g)
        {
            MenuForm GoodsForm = Layout.GetForm(GoodsFormName);
            int BarHeight = (int)GetBarHeight() - BarPieceHeight * 2;
            Painter.ListHiddenPart.Clear();
            Painter.ListHiddenPart.Add(PrizeListPart);
            Painter.ListHiddenPart.Add(BarMiddlePart);
            Painter.DicPlaceByPart[BarTopPart] = new Vector2(BarLeft, BarTop + BarPosition);
            Painter.DicPlaceByPart[BarBottomPart] = new Vector2(BarLeft, BarTop + BarPosition + BarPieceHeight + BarHeight);
            Painter.DrawForm(g, GoodsForm, GoodsForm.StartPosition);
            Painter.ListHiddenPart.Clear();
            Rectangle Source;
            Texture2D BarSheet = Painter.GetPicture(BarMiddlePicture, out Source);
            if (BarSheet != null)
            {
                g.Draw(BarSheet, new Rectangle((int)GoodsForm.StartPosition.X + BarLeft, (int)(GoodsForm.StartPosition.Y + BarTop + BarPosition) + BarPieceHeight, Source.Width,
                    BarHeight), Source, Color.White);
            }
        }

        /// <summary>
        /// ShopSellListDraw: each of the goods with its price, its currency and how many the party has.
        /// </summary>
        private void DrawGoods(CustomSpriteBatch g)
        {
            if (Sheet == null)
            {
                return;
            }

            Interface.BeginMenu(g, false, ListClip);
            int NumberRight = ListLeft + PriceRight;
            int MarkLeft = NumberRight;
            if (Shop.Currency == DarkCloud2Shop.Currencies.Medals)
            {
                NumberRight += MedalShift;
                MarkLeft = NumberRight;
            }
            else if (Shop.Currency == DarkCloud2Shop.Currencies.RidepodAbs)
            {
                MarkLeft += AbsMarkShift;
            }

            for (int I = 0; I < ListGoods.Count; ++I)
            {
                int Top = ListTop + I * LineHeight - (int)Math.Round(GoodsPosition);
                if (Top + LineHeight < ListClip.Top || Top > ListClip.Bottom)
                {
                    continue;
                }

                g.Draw(Sheet, new Rectangle(ListLeft - 4, Top + SeparatorTop, SeparatorSource.Width, SeparatorSource.Height), SeparatorSource, Color.White);
                g.Draw(Sheet, new Rectangle(ListLeft + HeldBoardLeft, Top + 1, HeldBoardSource.Width, HeldBoardSource.Height), HeldBoardSource, Color.White);
                int HeldWidth = ListHeldCount[I].ToString().Length * HeldDigitSource.Width;
                DrawDigits(g, ListHeldCount[I], HeldDigitSource, ListLeft + HeldCenter + HeldWidth / 2, Top + HeldTop);
                DrawDigits(g, Shop.GetBuyPrice(ListGoods[I], Bag), PriceDigitSource, NumberRight, Top + PriceTop);
                Rectangle MarkSource = ArrayMarkSource[(int)Shop.Currency];
                g.Draw(Sheet, new Rectangle(MarkLeft, Top + MarkTop, MarkSource.Width, MarkSource.Height), MarkSource, Color.White);
                DrawGoodsIcon(g, ListGoods[I], ListLeft, Top);
            }

            g.End();
        }

        private void DrawDigits(CustomSpriteBatch g, int Value, Rectangle Source, int Right, int Top)
        {
            string Digits = Value.ToString();
            int X = Right - Digits.Length * Source.Width;
            foreach (char ActiveDigit in Digits)
            {
                g.Draw(Sheet, new Rectangle(X, Top, Source.Width, Source.Height), new Rectangle(Source.X + (ActiveDigit - '0') * Source.Width, Source.Y, Source.Width, Source.Height),
                    Color.White);
                X += Source.Width;
            }
        }

        /// <summary>
        /// The items the shops fit at once have their pictures in the shops' own sheet.
        /// </summary>
        private void DrawGoodsIcon(CustomSpriteBatch g, int ItemNumber, int X, int Y)
        {
            Rectangle Source = Rectangle.Empty;
            switch (ItemNumber)
            {
                case DarkCloud2ItemTable.ItemVoiceUnit:
                    Source = VoiceUnitSource;
                    break;

                case DarkCloud2ItemTable.ItemHimarraBadge:
                    Source = HimarraSource;
                    break;

                case DarkCloud2ItemTable.ItemSlowerDrainBadge:
                    Source = MoonSource;
                    break;

                case DarkCloud2ItemTable.ItemStrongerFormBadge:
                    Source = SunSource;
                    break;
            }

            if (Source == Rectangle.Empty)
            {
                Interface.DrawItemIcon(g, ItemTable.GetInfo(ItemNumber), X, Y, Color.White);
                return;
            }

            g.Draw(Sheet, new Rectangle(X, Y, BrightSky2Interface.ItemIconWidth, BrightSky2Interface.ItemIconHeight), Source, Color.White);
        }

        /// <summary>
        /// The board of the ridepod's ABS or of the medals; the gilda's comes with the party's board.
        /// </summary>
        private void DrawFunds(CustomSpriteBatch g)
        {
            Painter.DicNumberByPart.Clear();
            if (Shop.Currency == DarkCloud2Shop.Currencies.RidepodAbs)
            {
                Painter.DicNumberByPart[AbsNumberPart] = Party.GetFunds(Shop.Currency);
                Painter.DrawForm(g, Layout.GetForm(RidepodAbsFormName), DicFormPosition[RidepodAbsFormName]);
            }
            else if (Shop.Currency == DarkCloud2Shop.Currencies.Medals)
            {
                Painter.DicNumberByPart[MedalNumberPart] = Party.GetFunds(Shop.Currency);
                Painter.DrawForm(g, Layout.GetForm(MedalFormName), DicFormPosition[MedalFormName]);
            }
        }

        /// <summary>
        /// The description of what the hand is on and, on the party's board, what the shop gives for it.
        /// </summary>
        private void DrawEntryTexts(CustomSpriteBatch g, bool IsOnBoard)
        {
            int ShownItem = 0;
            string Name = string.Empty;
            string Description = string.Empty;
            if (IsOnBoard)
            {
                OwnedWeapon EntryWeapon;
                PartyBagSlot EntrySlot;
                int EntryPrice;
                ReadBoardEntry(Party.GetBagWeapons(), ActionItemMenu.GetBoardItems(Bag), out EntryWeapon, out EntrySlot, out ShownItem, out EntryPrice);
                if (EntrySlot != null)
                {
                    Description = Board.GetItemText(EntrySlot, ItemTable);
                }
                else if (EntryWeapon != null)
                {
                    Name = EntryWeapon.GetNameWithLevel();
                }

                if (Shop.Currency == DarkCloud2Shop.Currencies.Gilda && !Shop.IsGift && (EntryWeapon != null || EntrySlot != null))
                {
                    DrawPriceWindow(g, EntryPrice);
                }
            }
            else if (GoodsCursor < ListGoods.Count)
            {
                ShownItem = ListGoods[GoodsCursor];
            }

            DarkCloud2ItemInfo Info = ItemTable.GetInfo(ShownItem);
            if (Info == null)
            {
                return;
            }

            if (Name.Length == 0)
            {
                Name = Info.Name;
            }

            if (Description.Length == 0)
            {
                Description = ActionCommandWindow.Fill(Messages.GetText(Info.MessageNumber + DescriptionMessageBase), ActionItemMenu.Quote(Name), 1);
            }

            if (Description.Length == 0)
            {
                Description = Info.Name;
            }

            Window.DrawVersatile4(g, DescriptionPlace, 1f, FullAlpha);
            DrawLines(g, Description, DescriptionPlace.X + DescriptionMargin, DescriptionPlace.Y + DescriptionMargin);
        }

        private void DrawPriceWindow(CustomSpriteBatch g, int Price)
        {
            string Text = ActionCommandWindow.Fill(Messages.GetText(MessagePrice), string.Empty, Price);
            Color FillColor = PriceWindowColor;
            int Rise = PriceWindowRise;
            if (Price <= 0)
            {
                Text = Messages.GetText(MessageNotForSale);
                FillColor = NotForSaleColor;
                Rise = NotForSaleRise;
            }

            string[] ArrayLine = Text.Split('\n');
            int Width = Math.Max(PriceWindowMinimum, Interface.Font.GetTextWidth(ArrayLine[0]));
            Point Cell = Board.GetCursorCell();
            int Center = Cell.X + CellCenter;
            int Left = Math.Min(Center - Width / 2, PriceWindowRight - Width);
            int Top = Cell.Y + PriceWindowDrop;
            Point Target = new Point(Center, Cell.Y);
            if (Board.ShownRow >= PriceWindowTurnRow)
            {
                Top = Cell.Y - Rise;
                Target.Y = Cell.Y + PriceWindowDrop;
            }

            Rectangle Place = new Rectangle(Left - PriceWindowMarginX, Top - PriceWindowMarginY, Width + PriceWindowMarginX * 2,
                ArrayLine.Length * MessageFont.LineHeight + PriceWindowMarginY * 2);
            Window.DrawFloating(g, Place, Target, FillColor);
            for (int L = 0; L < ArrayLine.Length; ++L)
            {
                DrawText(g, ArrayLine[L], Left + (Width - Interface.Font.GetTextWidth(ArrayLine[L])) / 2, Top + L * MessageFont.LineHeight);
            }
        }

        private void DrawTradeBoard(CustomSpriteBatch g)
        {
            MenuForm TradeForm = Layout.GetForm(TradeFormName);
            int Total = UnitPrice * TradeCount;
            Painter.ListHiddenPart.Clear();
            Painter.ListHiddenPart.Add(VoiceUnitPart);
            Painter.ListHiddenPart.Add(HimarraPart);
            for (int C = 0; C < ArrayCurrencyPart.Length; ++C)
            {
                if (C != (int)Shop.Currency)
                {
                    Painter.ListHiddenPart.AddRange(ArrayCurrencyPart[C]);
                }
            }

            if (Shop.Currency != DarkCloud2Shop.Currencies.Medals)
            {
                Painter.ListHiddenPart.Add(EachPart);
            }

            Painter.DicNumberByPart.Clear();
            Painter.DicNumberByPart[CountPart] = TradeCount;
            Painter.DicNumberByPart[UnitPricePart] = UnitPrice;
            Painter.DicNumberByPart[TotalPart] = Total;
            Painter.DicColorByPart.Clear();
            if (!IsSale && Total > Party.GetFunds(Shop.Currency))
            {
                Painter.DicColorByPart[TotalPart] = TooDearColor;
            }

            Painter.DrawForm(g, TradeForm, TradeForm.StartPosition);
            Painter.ListHiddenPart.Clear();
            Painter.DicColorByPart.Clear();
            int Left = (int)TradeForm.StartPosition.X;
            int Top = (int)TradeForm.StartPosition.Y;
            DrawGoodsIcon(g, TradedItem, Left + TradeIconPlace.X, Top + TradeIconPlace.Y);
            int Message = MessageSell;
            if (!IsSale)
            {
                Message = ArrayBuyMessage[(int)Shop.Currency];
            }

            string[] ArrayLine = ActionCommandWindow.Fill(Messages.GetText(Message), ItemTable.GetName(TradedItem), TradeCount).Split('\n');
            for (int L = 0; L < Math.Min(ArrayLine.Length, ArrayTradeTextPlace.Length); ++L)
            {
                DrawText(g, ArrayLine[L], Left + ArrayTradeTextPlace[L].X, Top + ArrayTradeTextPlace[L].Y);
            }

            if (UpFlash > 0 || DownFlash > 0)
            {
                g.End();
                Interface.BeginMenu(g, true, Rectangle.Empty);
                string ArrowPart = DownArrowPart;
                if (UpFlash > 0)
                {
                    ArrowPart = UpArrowPart;
                }

                MenuFormPart Arrow = TradeForm.GetPart(ArrowPart);
                Rectangle Source;
                Texture2D ArrowSheet = Painter.GetPicture(Arrow.TextureName, out Source);
                g.Draw(ArrowSheet, new Rectangle(Left + Arrow.X, Top + Arrow.Y, Source.Width, Source.Height), Source, FlashColor);
                g.End();
                Interface.BeginMenu(g, false, Rectangle.Empty);
            }
        }

        private void DrawText(CustomSpriteBatch g, string Text, int X, int Y)
        {
            Interface.Font.DrawText(g, Text, X, Y, TextRed, TextGreen, TextBlue, FullAlpha);
        }

        private void DrawLines(CustomSpriteBatch g, string Text, int X, int Y)
        {
            string[] ArrayLine = Text.Split('\n');
            for (int L = 0; L < ArrayLine.Length; ++L)
            {
                Interface.Font.DrawPlainText(g, ArrayLine[L], X, Y + L * MessageFont.LineHeight, TextRed, TextGreen, TextBlue, FullAlpha);
            }
        }
    }
}
