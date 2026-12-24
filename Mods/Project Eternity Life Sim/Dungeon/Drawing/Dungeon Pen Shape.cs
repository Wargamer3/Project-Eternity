using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The cells a stroke of the pen covers, from where it is put down to where it is lifted.
    public static class DungeonPenShape
    {
        public enum Shapes { Rectangle, Round, Slanted, Line, Brush }

        // A line only goes straight or at half angles: the walls along it are then as straight as it is.
        const float LineTurn = MathHelper.PiOver4;

        public static bool HasWidth(Shapes Shape)
        {
            return Shape == Shapes.Line || Shape == Shapes.Brush;
        }

        // Width is how many cells wide a line is.
        public static List<Point> GetCells(Shapes Shape, Point Start, Point End, int Width)
        {
            switch (Shape)
            {
                case Shapes.Round:
                    return GetRoundCells(Start, End);

                case Shapes.Slanted:
                    return GetSlantedCells(Start, End);

                case Shapes.Line:
                    return GetLineCells(Start, End, Width);

                case Shapes.Brush:
                    return GetBrushCells(Start, End, Width);

                default:
                    return GetRectangleCells(Start, End);
            }
        }

        static Rectangle GetBounds(Point Start, Point End)
        {
            Point Corner = new Point(Math.Min(Start.X, End.X), Math.Min(Start.Y, End.Y));
            return new Rectangle(Corner.X, Corner.Y, Math.Abs(End.X - Start.X) + 1, Math.Abs(End.Y - Start.Y) + 1);
        }

        static List<Point> GetRectangleCells(Point Start, Point End)
        {
            List<Point> ListCell = new List<Point>();
            Rectangle Bounds = GetBounds(Start, End);
            for (int Y = Bounds.Top; Y < Bounds.Bottom; Y++)
            {
                for (int X = Bounds.Left; X < Bounds.Right; X++)
                {
                    ListCell.Add(new Point(X, Y));
                }
            }

            return ListCell;
        }

        // The circle, or the oval, that fits between the two corners.
        static List<Point> GetRoundCells(Point Start, Point End)
        {
            List<Point> ListCell = new List<Point>();
            Rectangle Bounds = GetBounds(Start, End);
            Vector2 HalfSize = Bounds.Size.ToVector2() * 0.5f;
            Vector2 Center = Bounds.Location.ToVector2() + HalfSize;
            foreach (Point BoundsCell in GetRectangleCells(Start, End))
            {
                Vector2 FromCenter = (BoundsCell.ToVector2() + new Vector2(0.5f) - Center) / HalfSize;
                if (FromCenter.LengthSquared() <= 1f)
                {
                    ListCell.Add(BoundsCell);
                }
            }

            return ListCell;
        }

        // A rectangle turned by a half angle. Start and End are two opposite corners of it.
        static List<Point> GetSlantedCells(Point Start, Point End)
        {
            List<Point> ListCell = new List<Point>();
            // How far along the two slants, from one corner to the other.
            Rectangle Slants = GetBounds(new Point(Start.X + Start.Y, Start.X - Start.Y), new Point(End.X + End.Y, End.X - End.Y));
            for (int Y = 0; Y < DungeonDrawnFloor.Size; Y++)
            {
                for (int X = 0; X < DungeonDrawnFloor.Size; X++)
                {
                    if (Slants.Contains(X + Y, X - Y))
                    {
                        ListCell.Add(new Point(X, Y));
                    }
                }
            }

            return ListCell;
        }

        static List<Point> GetLineCells(Point Start, Point End, int Width)
        {
            List<Point> ListCell = new List<Point>();
            Point Span = End - Start;
            int Length = Math.Max(Math.Abs(Span.X), Math.Abs(Span.Y));
            float Angle = MathF.Round(MathF.Atan2(Span.Y, Span.X) / LineTurn) * LineTurn;
            Point Step = new Point(Convert.ToInt32(MathF.Round(MathF.Cos(Angle))), Convert.ToInt32(MathF.Round(MathF.Sin(Angle))));
            Point Across = new Point(0, 1);
            int AcrossCount = Width;
            if (Step.X == 0)
            {
                Across = new Point(1, 0);
            }
            else if (Step.Y != 0)
            {
                // A slanted line is as wide as a straight one with more cells in each row, and people need two to walk along it.
                Across = new Point(1, 0);
                AcrossCount = Math.Max(2, Convert.ToInt32(MathF.Round(Width * MathF.Sqrt(2f))));
            }

            for (int L = 0; L <= Length; L++)
            {
                for (int A = 0; A < AcrossCount; A++)
                {
                    int Side = A - (AcrossCount - 1) / 2;
                    ListCell.Add(new Point(Start.X + Step.X * L + Across.X * Side, Start.Y + Step.Y * L + Across.Y * Side));
                }
            }

            return ListCell;
        }

        // The way the pen went from one cell to the next, each step across the side of a cell.
        static List<Point> GetBrushCells(Point Start, Point End, int Width)
        {
            List<Point> ListCell = new List<Point>();
            Point Way = new Point(Math.Abs(End.X - Start.X), Math.Abs(End.Y - Start.Y));
            Point Direction = new Point(Math.Sign(End.X - Start.X), Math.Sign(End.Y - Start.Y));
            Point Done = Point.Zero;
            AddTip(Start, Width, ListCell);
            while (Done != Way)
            {
                // Whichever is the furthest behind its share of the way.
                if ((Done.X * 2 + 1) * Way.Y < (Done.Y * 2 + 1) * Way.X)
                {
                    Done.X++;
                }
                else
                {
                    Done.Y++;
                }

                AddTip(Start + Done * Direction, Width, ListCell);
            }

            return ListCell;
        }

        static void AddTip(Point Middle, int Width, List<Point> ListCell)
        {
            for (int Y = 0; Y < Width; Y++)
            {
                for (int X = 0; X < Width; X++)
                {
                    Vector2 FromMiddle = new Vector2(X, Y) - new Vector2((Width - 1) * 0.5f);
                    if (FromMiddle.Length() <= Width * 0.5f + 0.25f)
                    {
                        ListCell.Add(Middle + new Point(X, Y) - new Point((Width - 1) / 2));
                    }
                }
            }
        }
    }
}
