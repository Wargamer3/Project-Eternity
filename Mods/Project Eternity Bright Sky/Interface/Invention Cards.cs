using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The cards of the inventions at the left of the menu (MenuInventCreateCardDraw): the first for a new one, then the inventions made up so far.
    /// </summary>
    public class InventionCards
    {
        public const int ShownCount = 5;
        private const int RowHeight = 46;
        private const int PageStep = 8;
        private const float ScrollRate = 4f;
        private const int CardLeft = 10;
        private const int CardTop = 20;
        private const int IconLeft = 35;
        private const int IconTop = 1;
        private const int NameLeft = 74;
        private const int NameTop = 13;
        private const int NumberRight = 34;
        private const int NumberTop = 15;
        private const int KnobLeft = 247;
        private const int KnobTop = 12;
        private const int KnobReach = 188;
        private const int KnobEndHeight = 6;
        private const string ListFormName = "カードリスト";
        private const string KnobTopPart = "bar0";
        private const string KnobMiddlePart = "bar1";
        private const string KnobBottomPart = "bar2";
        private const string NewCardText = "New Invention";
        private const string UnknownText = "???";
        private static readonly Rectangle CardSource = new Rectangle(280, 466, 231, 45);
        private static readonly Rectangle CardClip = new Rectangle(0, 70, BrightSky2Interface.ScreenWidth, 226);

        private readonly BrightSky2Interface Interface;
        private readonly MenuFormPainter Painter;
        private readonly PhotoRecord Record;
        private readonly DarkCloud2ItemTable ItemTable;
        private float ScrolledRow;
        public int Cursor;
        private int TopRow;

        public InventionCards(BrightSky2Interface Interface, MenuFormPainter Painter, PhotoRecord Record, DarkCloud2ItemTable ItemTable)
        {
            this.Interface = Interface;
            this.Painter = Painter;
            this.Record = Record;
            this.ItemTable = ItemTable;
            ScrolledRow = 0f;
            Cursor = 0;
            TopRow = 0;
        }

        /// <summary>
        /// EnableSelectMaxCardList.
        /// </summary>
        private int GetCount()
        {
            return Math.Max(ShownCount, Record.ListInvention.Count + 1);
        }

        /// <summary>
        /// The invention of a card, 0 for one without.
        /// </summary>
        private int GetInvention(int Card)
        {
            if (Card > 0 && Card <= Record.ListInvention.Count)
            {
                return Record.ListInvention[Card - 1];
            }

            return 0;
        }

        public int SelectedInvention
        {
            get
            {
                return GetInvention(Cursor);
            }
        }

        public void Move(VillageMenuPad Pad)
        {
            Cursor = Math.Max(0, Math.Min(GetCount() - 1, Cursor + Pad.GetLineStep(PageStep)));
            TopRow = Math.Max(Math.Min(TopRow, Cursor), Cursor - ShownCount + 1);
        }

        public void Step()
        {
            ScrolledRow += (TopRow - ScrolledRow) / ScrollRate;
        }

        public Vector2 GetCursorPlace(Vector2 Position)
        {
            return Position + new Vector2(0f, CardTop + (Cursor - TopRow) * RowHeight);
        }

        public void Draw(CustomSpriteBatch g, Vector2 Position)
        {
            float KnobLength = KnobReach * ShownCount / (float)GetCount();
            float KnobY = KnobTop;
            if (GetCount() > ShownCount)
            {
                KnobY += (KnobReach - KnobLength) * ScrolledRow / (GetCount() - ShownCount);
            }

            MenuForm ListForm = Painter.Layout.GetForm(ListFormName);
            MenuFormPart Middle = ListForm.GetPart(KnobMiddlePart);
            Middle.Width = CardLeft - 2;
            Middle.Height = (int)(KnobLength - KnobEndHeight * 2);
            Painter.DicPlaceByPart[KnobTopPart] = new Vector2(KnobLeft, KnobY);
            Painter.DicPlaceByPart[KnobMiddlePart] = new Vector2(KnobLeft, KnobY + KnobEndHeight);
            Painter.DicPlaceByPart[KnobBottomPart] = new Vector2(KnobLeft, KnobY + KnobEndHeight + Middle.Height);
            Interface.BeginMenu(g, false, Rectangle.Empty);
            Painter.DrawForm(g, ListForm, Position);
            Painter.DicPlaceByPart.Clear();
            g.End();

            Interface.BeginMenu(g, false, CardClip);
            int FirstCard = Math.Max(0, (int)ScrolledRow - 1);
            for (int C = FirstCard; C < FirstCard + ShownCount + 3; ++C)
            {
                DrawCard(g, C, (int)Position.X + CardLeft, (int)(Position.Y + CardTop + (C - ScrolledRow) * RowHeight));
            }

            g.End();
        }

        private void DrawCard(CustomSpriteBatch g, int Card, int X, int Y)
        {
            Texture2D Sheet = Painter.GetSheet(BrightSky2Content.InventionPictureName);
            g.Draw(Sheet, new Rectangle(X, Y, CardSource.Width, CardSource.Height), CardSource, Color.White);
            string CardText = UnknownText;
            int Invention = GetInvention(Card);
            if (Card == 0)
            {
                CardText = NewCardText;
            }
            else if (Invention > 0)
            {
                Interface.DrawItemIcon(g, ItemTable.GetInfo(Invention), X + IconLeft, Y + IconTop, Color.White);
                CardText = ItemTable.GetName(Invention);
            }

            string NumberText = (Card + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);
            Interface.Font.DrawText(g, NumberText, X + NumberRight - Interface.Font.GetTextWidth(NumberText), Y + NumberTop, 0x6B, 0x6A, 0x68, 0x80);
            Interface.Font.DrawText(g, CardText, X + NameLeft, Y + NameTop, 0x6B, 0x6A, 0x68, 0x80);
        }
    }
}
