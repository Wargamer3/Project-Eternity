using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The photos of the cork board or of the album (MenuGlidKeyCheck, MenuInventPictureBoardDraw), two side by side, and the cursor that goes over them.
    /// </summary>
    public class PhotoBoard
    {
        public enum MoveResults { None, Moved, OutUp, OutLeft, OutRight }

        public const int ColumnCount = 2;
        public const int RowHeight = 54;
        private const float ScrollRate = 4f;

        public readonly Photo[] ArraySlot;
        public readonly int ShownRowCount;
        private readonly int ColumnWidth;
        private readonly int RowCount;
        private float ScrolledRow;
        public int Cursor;
        public int TopRow;

        public PhotoBoard(Photo[] ArraySlot, int ShownRowCount, int ColumnWidth)
        {
            this.ArraySlot = ArraySlot;
            this.ShownRowCount = ShownRowCount;
            this.ColumnWidth = ColumnWidth;
            RowCount = ArraySlot.Length / ColumnCount;
            ScrolledRow = 0f;
            Cursor = 0;
            TopRow = 0;
        }

        /// <summary>
        /// The photo under the cursor, or null.
        /// </summary>
        public Photo Selected
        {
            get
            {
                return ArraySlot[Cursor];
            }
        }

        /// <summary>
        /// How far down the board the shown rows are, from 0 to 1.
        /// </summary>
        public float ScrollRatio
        {
            get
            {
                return ScrolledRow / (RowCount - ShownRowCount);
            }
        }

        public void Reset()
        {
            Cursor = 0;
            TopRow = 0;
            ScrolledRow = 0f;
        }

        /// <summary>
        /// One step of the cursor, or the side it leaves the board by.
        /// </summary>
        public MoveResults Move(VillageMenuPad Pad)
        {
            int Column = Cursor % ColumnCount;
            int Row = Cursor / ColumnCount;
            int OldCursor = Cursor;
            if (Pad.IsUpPressed)
            {
                if (Row == 0)
                {
                    return MoveResults.OutUp;
                }

                --Row;
            }
            else if (Pad.IsDownPressed)
            {
                Row = Math.Min(Row + 1, RowCount - 1);
            }
            else if (Pad.IsLeftPressed)
            {
                if (Column == 0)
                {
                    return MoveResults.OutLeft;
                }

                --Column;
            }
            else if (Pad.IsRightPressed)
            {
                if (Column == ColumnCount - 1)
                {
                    return MoveResults.OutRight;
                }

                ++Column;
            }

            Cursor = Row * ColumnCount + Column;
            TopRow = Math.Max(Math.Min(TopRow, Row), Row - ShownRowCount + 1);
            if (Cursor != OldCursor)
            {
                return MoveResults.Moved;
            }

            return MoveResults.None;
        }

        public void Step()
        {
            ScrolledRow += (TopRow - ScrolledRow) / ScrollRate;
        }

        /// <summary>
        /// The place of a photo, Origin the one of the first photo of an unscrolled board.
        /// </summary>
        public Vector2 GetPhotoPlace(int Slot, Vector2 Origin)
        {
            return Origin + new Vector2(Slot % ColumnCount * ColumnWidth, (Slot / ColumnCount - ScrolledRow) * RowHeight);
        }

        public Vector2 GetCursorPlace(Vector2 Origin)
        {
            return Origin + new Vector2(Cursor % ColumnCount * ColumnWidth, (Cursor / ColumnCount - TopRow) * RowHeight);
        }

        /// <summary>
        /// The photos but those in the thought balloon.
        /// </summary>
        public void Draw(CustomSpriteBatch g, PhotoPainter Photos, Vector2 Origin, InventionCircle Circle, float Opacity)
        {
            int FirstRow = Math.Max(0, (int)ScrolledRow - 1);
            int LastRow = Math.Min(RowCount - 1, (int)ScrolledRow + ShownRowCount + 1);
            for (int P = FirstRow * ColumnCount; P < (LastRow + 1) * ColumnCount; ++P)
            {
                Photo DrawnPhoto = ArraySlot[P];
                if (DrawnPhoto == null || Circle.HasPhoto(DrawnPhoto))
                {
                    continue;
                }

                Vector2 Place = GetPhotoPlace(P, Origin);
                Photos.DrawPhoto(g, DrawnPhoto, Place, PhotoPainter.BoardScale, Opacity);
                if (DrawnPhoto.IsNew)
                {
                    Photos.DrawNewMark(g, Place, Opacity);
                }
            }
        }
    }
}
