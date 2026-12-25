using System;
using System.Drawing;
using System.Windows.Forms;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.Editors.LifeSimMapEditor
{
    // Shows the shape of a room from above, with its ways in and what is marked in it.
    public sealed class DungeonRoomPreview : Control
    {
        private const int Border = 12;
        private const int LargestCell = 40;
        private const string NoShapeText = "The rooms of this kind take any shape.\n\nTo give them one, draw it in the game: choose a dungeon entrance in the world editor, draw the room in its dungeon, then"
            + " click it with \"Keep room\" and give it this name.";

        private static readonly Color RockColor = Color.FromArgb(21, 26, 30);
        private static readonly Color LevelColor = Color.FromArgb(124, 134, 146);
        private static readonly Color RaisedColor = Color.FromArgb(186, 194, 202);
        private static readonly Color StepColor = Color.FromArgb(152, 162, 174);
        private static readonly Color WayColor = Color.FromArgb(76, 150, 122);

        // Null for a room without a shape of its own.
        private DungeonRoomDrawing ShownRoom;

        public DungeonRoomPreview()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
        }

        public void ShowRoom(DungeonRoomDrawing RoomDrawing)
        {
            ShownRoom = RoomDrawing;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(RockColor);
            if (ShownRoom == null)
            {
                Rectangle TextBounds = Rectangle.Inflate(ClientRectangle, -Border, -Border);
                TextRenderer.DrawText(e.Graphics, NoShapeText, Font, TextBounds, Color.White, TextFormatFlags.WordBreak);
                return;
            }

            int CellSize = Math.Min((ClientSize.Width - Border * 2) / ShownRoom.Width, (ClientSize.Height - Border * 2) / ShownRoom.Length);
            CellSize = Math.Clamp(CellSize, 1, LargestCell);
            Point Corner = new Point((ClientSize.Width - CellSize * ShownRoom.Width) / 2, (ClientSize.Height - CellSize * ShownRoom.Length) / 2);
            for (int Y = 0; Y < ShownRoom.Length; Y++)
            {
                for (int X = 0; X < ShownRoom.Width; X++)
                {
                    FillCell(e.Graphics, Corner, CellSize, X, Y, GetCellColor(new Microsoft.Xna.Framework.Point(X, Y)));
                }
            }

            foreach (DungeonDrawnMark RoomMark in ShownRoom.ListMark)
            {
                Rectangle CellBounds = new Rectangle(Corner.X + RoomMark.Cell.X * CellSize, Corner.Y + RoomMark.Cell.Y * CellSize, CellSize, CellSize);
                TextRenderer.DrawText(e.Graphics, GetLetter(RoomMark.Kind), Font, CellBounds, Color.Black, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }

            TextRenderer.DrawText(e.Graphics, "C creatures   T chest   P captive   E explorer   green: ways in", Font, new Point(Border, Border), Color.White);
        }

        private Color GetCellColor(Microsoft.Xna.Framework.Point Cell)
        {
            switch (ShownRoom.GetGround(Cell))
            {
                case DungeonDrawnFloor.Grounds.Level:
                    return LevelColor;

                case DungeonDrawnFloor.Grounds.Raised:
                    return RaisedColor;

                case DungeonDrawnFloor.Grounds.Step:
                    return StepColor;

                default:
                    if (ShownRoom.ListWayCell.Contains(Cell))
                    {
                        return WayColor;
                    }

                    return RockColor;
            }
        }

        private static void FillCell(Graphics g, Point Corner, int CellSize, int X, int Y, Color CellColor)
        {
            using SolidBrush CellBrush = new SolidBrush(CellColor);
            g.FillRectangle(CellBrush, Corner.X + X * CellSize, Corner.Y + Y * CellSize, Math.Max(1, CellSize - 1), Math.Max(1, CellSize - 1));
        }

        private static string GetLetter(DungeonDrawnMark.Kinds MarkKind)
        {
            switch (MarkKind)
            {
                case DungeonDrawnMark.Kinds.Creatures:
                    return "C";

                case DungeonDrawnMark.Kinds.Chest:
                    return "T";

                case DungeonDrawnMark.Kinds.Captive:
                    return "P";

                default:
                    return "E";
            }
        }
    }
}
