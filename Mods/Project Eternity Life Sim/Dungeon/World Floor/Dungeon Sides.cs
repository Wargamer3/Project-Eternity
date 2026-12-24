using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The cell sides that need a wall of one kind, each seen from its cell, with the levels the wall starts and ends at.
    // Seen from inside the cell, sides follow each other clockwise and each one runs from its left corner to its right corner.
    public sealed class DungeonSides
    {
        public enum Sides { North, East, South, West }

        public const int SideCount = 4;

        static readonly Point[] ArrayOutward = new Point[] { new Point(0, -1), new Point(1, 0), new Point(0, 1), new Point(-1, 0) };
        static readonly Point[] ArrayAlong = new Point[] { new Point(1, 0), new Point(0, 1), new Point(-1, 0), new Point(0, -1) };
        static readonly Point[] ArrayStart = new Point[] { new Point(0, 0), new Point(1, 0), new Point(1, 1), new Point(0, 1) };

        public readonly int Width;
        public readonly int Height;
        readonly bool[] ArrayMarked;
        readonly float[] ArrayBase;
        readonly float[] ArrayTop;

        public DungeonSides(int Width, int Height)
        {
            this.Width = Width;
            this.Height = Height;
            ArrayMarked = new bool[Width * Height * SideCount];
            ArrayBase = new float[ArrayMarked.Length];
            ArrayTop = new float[ArrayMarked.Length];
        }

        public static Point GetOutward(Sides Side)
        {
            return ArrayOutward[Convert.ToInt32(Side)];
        }

        public static Point GetAlong(Sides Side)
        {
            return ArrayAlong[Convert.ToInt32(Side)];
        }

        // The corner of the cell the side starts at, in cells.
        public static Point GetStart(Point Cell, Sides Side)
        {
            return Cell + ArrayStart[Convert.ToInt32(Side)];
        }

        // The side after this one, turning with the wall into the corner it closes.
        public static Sides GetNext(Sides Side)
        {
            switch (Side)
            {
                case Sides.North:
                    return Sides.East;

                case Sides.East:
                    return Sides.South;

                case Sides.South:
                    return Sides.West;

                default:
                    return Sides.North;
            }
        }

        public static Sides GetOpposite(Sides Side)
        {
            return GetNext(GetNext(Side));
        }

        public static Sides GetPrevious(Sides Side)
        {
            return GetNext(GetOpposite(Side));
        }

        public void Mark(Point Cell, Sides Side, float Base, float Top)
        {
            int Index = GetIndex(Cell, Side);
            ArrayMarked[Index] = true;
            ArrayBase[Index] = Base;
            ArrayTop[Index] = Top;
        }

        public bool IsMarked(Point Cell, Sides Side)
        {
            return Cell.X >= 0 && Cell.Y >= 0 && Cell.X < Width && Cell.Y < Height && ArrayMarked[GetIndex(Cell, Side)];
        }

        public float GetBase(Point Cell, Sides Side)
        {
            return ArrayBase[GetIndex(Cell, Side)];
        }

        public float GetTop(Point Cell, Sides Side)
        {
            return ArrayTop[GetIndex(Cell, Side)];
        }

        int GetIndex(Point Cell, Sides Side)
        {
            return (Cell.Y * Width + Cell.X) * SideCount + Convert.ToInt32(Side);
        }
    }
}
