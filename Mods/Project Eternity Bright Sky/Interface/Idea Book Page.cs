using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The idea book (UpdataNetaMemoStr, MenuInventNetaMemoDraw): the ideas the party wrote in it, the scoops after the others, and a line for each one it
    /// still lacks.
    /// </summary>
    public class IdeaBookPage
    {
        public const int RowHeight = 26;
        public const int ShownRowCount = 9;
        private const int PageStep = 8;
        private const float ScrollRate = 4f;
        private const int ListTop = 76;
        private const int ListHeight = 240;
        private const int LineLeft = 16;
        private const int LineTop = 28;
        private const int TextLeft = 22;
        private const int TextTop = 6;
        private const int KnobLeft = 209;
        private const int KnobTop = 77;
        private const float KnobReach = 216f;
        private const string LinePicture = "ネタ帳ライン";
        private const string KnobPicture = "ネタ帳つまみ";
        private const string UnknownText = "???";

        private readonly BrightSky2Interface Interface;
        private readonly MenuFormPainter Painter;
        private readonly PhotoPainter Photos;
        private readonly InventionTables Tables;
        private readonly List<PhotoIdea> ListIdea;
        private float ScrolledRow;
        public int Cursor;
        private int TopRow;

        public IdeaBookPage(BrightSky2Interface Interface, MenuFormPainter Painter, PhotoPainter Photos, InventionTables Tables)
        {
            this.Interface = Interface;
            this.Painter = Painter;
            this.Photos = Photos;
            this.Tables = Tables;
            ListIdea = new List<PhotoIdea>();
            ScrolledRow = 0f;
            Cursor = 0;
            TopRow = 0;
        }

        /// <summary>
        /// The idea under the cursor, or null.
        /// </summary>
        public PhotoIdea Selected
        {
            get
            {
                if (Cursor < ListIdea.Count)
                {
                    return ListIdea[Cursor];
                }

                return null;
            }
        }

        public void Refresh(PhotoRecord Record)
        {
            ListIdea.Clear();
            foreach (PhotoIdea ActiveIdea in Tables.ListIdea)
            {
                if (!Record.ListBookIdea.Contains(ActiveIdea.Number))
                {
                    continue;
                }

                int Place = ListIdea.Count;
                while (Place > 0 && IsBefore(ActiveIdea, ListIdea[Place - 1]))
                {
                    --Place;
                }

                ListIdea.Insert(Place, ActiveIdea);
            }
        }

        private static bool IsBefore(PhotoIdea NewIdea, PhotoIdea OtherIdea)
        {
            bool IsNewScoop = NewIdea.Number >= PhotoIdea.FirstScoop;
            bool IsOtherScoop = OtherIdea.Number >= PhotoIdea.FirstScoop;
            if (IsNewScoop != IsOtherScoop)
            {
                return IsOtherScoop;
            }

            return NewIdea.Order < OtherIdea.Order;
        }

        /// <summary>
        /// One step of the cursor. False when it leaves the list by the top.
        /// </summary>
        public bool Move(VillageMenuPad Pad)
        {
            int NewCursor = Cursor + Pad.GetLineStep(PageStep);
            Cursor = Math.Max(0, Math.Min(Tables.ListIdea.Count - 1, NewCursor));
            TopRow = Math.Max(Math.Min(TopRow, Cursor), Cursor - ShownRowCount + 1);
            return NewCursor >= 0;
        }

        public void Step()
        {
            ScrolledRow += (TopRow - ScrolledRow) / ScrollRate;
        }

        /// <summary>
        /// The cursor's place from the book's own.
        /// </summary>
        public Vector2 GetCursorPlace(Vector2 Position)
        {
            return Position + new Vector2(0f, ListTop + 2 + (Cursor - TopRow) * RowHeight);
        }

        public void Draw(CustomSpriteBatch g, Vector2 Position)
        {
            Rectangle Clip = new Rectangle(0, (int)Position.Y + ListTop, BrightSky2Interface.ScreenWidth, ListHeight);
            Interface.BeginMenu(g, false, Clip);
            Rectangle Source;
            int FirstRow = Math.Max(0, (int)ScrolledRow - 1);
            int LastRow = Math.Min(Tables.ListIdea.Count - 1, (int)ScrolledRow + ShownRowCount + 1);
            for (int R = FirstRow; R <= LastRow; ++R)
            {
                int Top = (int)(Position.Y + ListTop + (R - ScrolledRow) * RowHeight);
                Texture2D Sheet = Painter.GetPicture(LinePicture, out Source);
                g.Draw(Sheet, new Rectangle((int)Position.X + LineLeft, Top + LineTop, Source.Width, Source.Height), Source, Color.White);
                DrawIdea(g, R, (int)Position.X + TextLeft, Top + TextTop);
            }

            g.End();
            Interface.BeginMenu(g, false, Rectangle.Empty);
            Texture2D KnobSheet = Painter.GetPicture(KnobPicture, out Source);
            int KnobY = (int)(Position.Y + KnobTop + KnobReach * ScrolledRow / (Tables.ListIdea.Count - ShownRowCount));
            g.Draw(KnobSheet, new Rectangle((int)Position.X + KnobLeft, KnobY, Source.Width, Source.Height), Source, Color.White);
            g.End();
        }

        private void DrawIdea(CustomSpriteBatch g, int Row, int X, int Y)
        {
            if (Row >= ListIdea.Count)
            {
                Interface.Font.DrawText(g, UnknownText, X, Y, 0x80, 0x80, 0x80, 0x80);
                return;
            }

            PhotoIdea DrawnIdea = ListIdea[Row];
            int TextX = Photos.DrawBulb(g, DrawnIdea.Number >= PhotoIdea.FirstScoop, X, Y);
            Interface.Font.DrawText(g, DrawnIdea.Name, TextX, Y, 0x80, 0x80, 0x80, 0x80);
        }
    }
}
