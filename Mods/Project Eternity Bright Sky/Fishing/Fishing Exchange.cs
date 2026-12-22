using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The exchange of fishing points (_GOTO_FP_CHANGE, FishingExchangeKey and FishExchangeItemDraw): the prizes and their prices, five at a time.
    /// Each character that joined adds its weapon to the list, and a Garayan caught adds Mardan Eins once.
    /// </summary>
    public class FishingExchange : FishingBoard
    {
        private const int UsualPrizeCount = 0x19;
        private const int LastTopShift = 0x16;
        private const int MardanEinsPrize = 0x20;
        private const int Yes = 0;
        private const int No = 1;
        private const int BoardTopIcons = 0x14;
        private const int PriceU = 0x140;
        private const int PriceV = 0xEA;
        private const int PriceWidth = 0x10;
        private const int PriceHeight = 0x16;
        private const int PointWordU = 0x1E0;
        private const int PointWordV = 0xEC;
        private const int PointWordWidth = 0x20;
        private const int PointWordHeight = 0x14;
        private const int TitleX = 0x50;
        private const int TitleY = 0x32;
        private const int TitleV = 0xD0;
        private const int TitleWidth = 0xF0;
        private const int TitleHeight = 0x28;
        private const int BarU = 0xF0;
        private const int BarV = 0xD0;
        private const int BarTop = 0x28;
        private const float BarTravel = 126f;
        private const float BarFullLength = 630f;
        private const float BarCaps = 8f;
        private const int PointsX = 0x46;
        private const int PointsY = 0x140;
        private const int AnswerX = 0x110;
        private const int AnswerY = 0x102;
        private const int AnswerU = 0x1A0;
        private const int AnswerWidth = 0x60;
        private const int AnswerHeight = 0x20;
        private const int AnswerHandX = 0xF2;
        private const int AnswerHandStep = 0x24;
        private const int HelpWindowX = 318;
        private const int HelpWindowY = 320;
        private const float HelpWindowColumns = 15.6f;
        private const float HelpWindowRows = 2.7f;
        private const int HelpTextX = HelpWindowX + 20;
        private const int HelpTextY = HelpWindowY + 12;
        private const int HelpTextWidth = 250;
        private const int HelpLines = 2;
        private const int RefusalDim = 0x40;

        /// <summary>
        /// exitemlst: item numbers and prices. The last two are never on show.
        /// </summary>
        public static readonly int[] ArrayPrizeItem = { 151, 152, 153, 154, 111, 112, 113, 114, 115, 116, 117, 118, 119, 120, 95, 96, 97, 98, 99, 100, 101, 102, 103, 104,
            105, 106, 266, 311, 317, 337, 352, 368, 278, 168, 169 };
        public static readonly int[] ArrayPrizePrice = { 5, 5, 5, 15, 50, 50, 50, 50, 50, 50, 50, 50, 50, 50, 100, 100, 100, 100, 100, 100, 100, 100, 100, 100, 100, 100,
            1100, 1400, 1800, 1300, 1400, 1500, 2500, 2, 2 };

        private readonly Texture2D Sheet;
        private readonly byte[] ArrayMessage;

        /// <summary>
        /// The prizes as goods to show, by their place in the list; null for one the game data lacks.
        /// </summary>
        private readonly ShopGoods[] ArrayGoods;
        private FishingRecords Records;
        private ItemPack Pack;
        private WeaponStock[] ArrayStock;
        private int PartySize;
        private int Answer;
        private int RefusalMessage;

        /// <summary>
        /// Whether Mardan Eins is still to be had, and the prize taken this tick, NoPrize for none: the screen gives it.
        /// </summary>
        public bool IsMardanEinsOffered;
        public bool IsMardanEinsTaken;
        public int TakenItem;
        public const int NoPrize = -1;

        public FishingExchange(BrightSkyInterface Interface, Texture2D Sheet, byte[] ArrayMessage, ShopGoods[] ArrayGoods)
            : base(Interface)
        {
            this.Sheet = Sheet;
            this.ArrayMessage = ArrayMessage;
            this.ArrayGoods = ArrayGoods;
            Records = null;
            Pack = null;
            ArrayStock = null;
            PartySize = 1;
            Answer = No;
            RefusalMessage = 0;
            IsMardanEinsOffered = false;
            IsMardanEinsTaken = false;
            TakenItem = NoPrize;
        }

        /// <summary>
        /// InitFishingExchange, with the bag and the weapons of each character, which hold the prizes, and how many joined.
        /// </summary>
        public void Open(FishingRecords NewRecords, ItemPack NewPack, WeaponStock[] NewArrayStock, int NewPartySize, bool NewIsMardanEinsOffered)
        {
            Records = NewRecords;
            Pack = NewPack;
            ArrayStock = NewArrayStock;
            PartySize = Math.Max(1, NewPartySize);
            IsMardanEinsOffered = NewIsMardanEinsOffered;
            Answer = No;
            RefusalMessage = 0;
            TakenItem = NoPrize;
            OpenBoard();
        }

        public int LastPrize
        {
            get
            {
                if (IsMardanEinsOffered)
                {
                    return PartySize + UsualPrizeCount + 1;
                }

                return PartySize + UsualPrizeCount;
            }
        }

        /// <summary>
        /// The place in the prize list of a row: the last row is Mardan Eins while it is offered.
        /// </summary>
        public int GetPrize(int Row)
        {
            if (IsMardanEinsOffered && Row == LastPrize)
            {
                return MardanEinsPrize;
            }

            return Math.Min(Row, ArrayPrizeItem.Length - 1);
        }

        protected override void UpdateBoard(int PadBits)
        {
            if (State == BoardStates.Confirm)
            {
                UpdateAnswer(PadBits);
                return;
            }

            if (State == BoardStates.Refused)
            {
                if ((PadBits & (ShopBoardMenu.PadCross | ShopBoardMenu.PadCircle)) != 0)
                {
                    State = BoardStates.Choosing;
                    PlaySound(DungeonSoundNumbers.MenuRefuse);
                }

                return;
            }

            int LastTop = LastPrize - UsualPrizeCount + LastTopShift;
            MoveCursor(PadBits, LastPrize, LastTop, LastTop - 1);
            if ((PadBits & ShopBoardMenu.PadCross) != 0)
            {
                ChoosePrize();
            }
            else if ((PadBits & ShopBoardMenu.PadCircle) != 0)
            {
                PlaySound(DungeonSoundNumbers.MenuRefuse);
                FadeOut();
            }
        }

        protected override void DrawBoard(CustomSpriteBatch g, int Alpha)
        {
            if (Sheet == null)
            {
                return;
            }

            Color SheetColor = BrightSkyInterface.GetAlpha(Alpha);
            Interface.DrawSprite(g, Sheet, TitleX, TitleY, 0, TitleV, TitleWidth, TitleHeight, SheetColor);
            Interface.DrawSprite(g, Sheet, BoardX, BoardY, 0, 0, BoardWidth, BoardHeight, SheetColor);
            DrawScrollBar(g, Sheet, (int)(BoardY + BarTop + Top * (BarTravel / LastPrize)), BarFullLength / LastPrize - BarCaps, BarU, BarV, Alpha);
            for (int R = 0; R < VisibleRows; ++R)
            {
                DrawPrize(g, GetPrize(Top + R), BoardX + RowLeft, BoardY + BoardTopIcons + R * RowHeight, SheetColor, Alpha);
            }

            DrawHelp(g, Alpha);
            FishingMessages.DrawFramed(g, Interface, GetPointsMessage(), PointsX, PointsY, Alpha);
            if (State == BoardStates.Confirm || State == BoardStates.Refused)
            {
                Interface.FillBox(g, 0, 0, BrightSkyInterface.ScreenWidth, BrightSkyInterface.ScreenHeight, BrightSkyInterface.GetColor(0, 0, 0, RefusalDim));
            }

            if (State == BoardStates.Refused)
            {
                FishingMessages.DrawPlaced(g, Interface, FishingMessages.Create(ArrayMessage, RefusalMessage, string.Empty, new int[0]), 1, 1, Alpha);
                return;
            }

            if (State == BoardStates.Confirm)
            {
                Interface.DrawSprite(g, Sheet, AnswerX, AnswerY, AnswerU, 0, AnswerWidth, AnswerHeight - 1, SheetColor);
                Interface.DrawSprite(g, Sheet, AnswerX, AnswerY + AnswerHeight, AnswerU, AnswerHeight, AnswerWidth, AnswerHeight - 1, SheetColor);
                int Prize = GetPrize(Cursor);
                FishingMessages.DrawPlaced(g, Interface, FishingMessages.Create(ArrayMessage, FishingMessages.ExchangeQuestion, GetPrizeName(Prize),
                    new int[] { ArrayPrizePrice[Prize] }), 1, 1, Alpha);
            }

            DrawHand(g);
        }

        protected override void GetHandTarget(out int X, out int Y)
        {
            if (State == BoardStates.Confirm)
            {
                X = AnswerHandX;
                Y = AnswerY + Answer * AnswerHeight;
                return;
            }

            base.GetHandTarget(out X, out Y);
        }

        /// <summary>
        /// Cross on a prize: refused without the points, then without the room, else it asks.
        /// </summary>
        private void ChoosePrize()
        {
            int Prize = GetPrize(Cursor);
            ShopGoods Goods = ArrayGoods[Prize];
            RefusalMessage = 0;
            if (Goods == null || ArrayPrizePrice[Prize] > Records.Points)
            {
                RefusalMessage = FishingMessages.NotEnoughPoints;
            }
            else if (!HasRoom(Goods))
            {
                RefusalMessage = FishingMessages.TooManyItems + Goods.Page;
            }

            if (RefusalMessage != 0)
            {
                State = BoardStates.Refused;
                PlaySound(DungeonSoundNumbers.MenuRefuse);
                return;
            }

            Answer = No;
            State = BoardStates.Confirm;
            HandY = AnswerY + Answer * AnswerHandStep;
            PlaySound(DungeonSoundNumbers.MenuConfirm);
        }

        private bool HasRoom(ShopGoods Goods)
        {
            if (Goods.Kind == ShopGoods.GoodsKinds.Item)
            {
                return Pack.CanTakeItem();
            }

            if (Goods.Kind == ShopGoods.GoodsKinds.Attachment)
            {
                return Pack.CanTakeAttachment();
            }

            return !ArrayStock[Goods.Weapon.Definition.Owner].IsFull;
        }

        private void UpdateAnswer(int PadBits)
        {
            if ((PadBits & (ShopBoardMenu.PadUp | ShopBoardMenu.PadDown)) != 0)
            {
                if (Answer == Yes)
                {
                    Answer = No;
                }
                else
                {
                    Answer = Yes;
                }

                PlaySound(DungeonSoundNumbers.MenuCursor);
            }

            if ((PadBits & ShopBoardMenu.PadCross) != 0)
            {
                if (Answer == Yes)
                {
                    TakePrize();
                }
                else
                {
                    PlaySound(DungeonSoundNumbers.MenuRefuse);
                }

                State = BoardStates.Choosing;
                HandY = BoardY + BoardTopIcons + (Cursor - Top) * RowHeight;
            }
            else if ((PadBits & ShopBoardMenu.PadCircle) != 0)
            {
                PlaySound(DungeonSoundNumbers.MenuRefuse);
                State = BoardStates.Choosing;
            }
        }

        private void TakePrize()
        {
            int Prize = GetPrize(Cursor);
            Records.Points -= ArrayPrizePrice[Prize];
            TakenItem = ArrayPrizeItem[Prize];
            PlaySound(DungeonSoundNumbers.Purchase);
            if (Prize == MardanEinsPrize && IsMardanEinsOffered)
            {
                IsMardanEinsOffered = false;
                IsMardanEinsTaken = true;
                --Top;
                --Cursor;
            }
        }

        private string GetPrizeName(int Prize)
        {
            if (ArrayGoods[Prize] == null)
            {
                return string.Empty;
            }

            return ArrayGoods[Prize].Name;
        }

        /// <summary>
        /// The points left, in the message with room for their digits.
        /// </summary>
        private DungeonEventMessage GetPointsMessage()
        {
            int DigitCount = Records.Points.ToString(CultureInfo.InvariantCulture).Length;
            return FishingMessages.Create(ArrayMessage, FishingMessages.NoPointWindow + DigitCount, string.Empty, new int[] { Records.Points });
        }

        private void DrawPrize(CustomSpriteBatch g, int Prize, int X, int Y, Color SheetColor, int Alpha)
        {
            ShopGoods Goods = ArrayGoods[Prize];
            if (Goods != null)
            {
                Goods.DrawIcon(g, Interface, X, Y, Alpha);
                Interface.DrawText(g, Goods.Name, X + 0x24, Y + 4, GaijiFont.ItemStyle, Alpha);
            }

            Interface.DrawSprite(g, Sheet, X + 0x104, Y + 8, PointWordU, PointWordV, PointWordWidth, PointWordHeight, SheetColor);
            Interface.DrawNumber(g, Sheet, ArrayPrizePrice[Prize], X + 0x106, Y + 6, PriceU, PriceV, PriceWidth, PriceHeight, 1, SheetColor);
        }

        private void DrawHelp(CustomSpriteBatch g, int Alpha)
        {
            Interface.DrawHelpWindow(g, HelpWindowX, HelpWindowY, HelpWindowColumns, HelpWindowRows, Alpha);
            ShopGoods Goods = ArrayGoods[GetPrize(Cursor)];
            if (Goods == null)
            {
                return;
            }

            GaijiTextStyle Style = GaijiFont.ItemStyle;
            Interface.DrawText(g, Goods.Name, HelpTextX, HelpTextY, Style, GaijiFont.Gold, Alpha);
            List<string> ListLine = Interface.Font.FitToWidth(Goods.Description, HelpTextWidth, Style);
            for (int L = 0; L < ListLine.Count && L < HelpLines; ++L)
            {
                Interface.DrawText(g, ListLine[L], HelpTextX, HelpTextY + (L + 1) * Style.CharHeight, Style, Alpha);
            }
        }
    }
}
