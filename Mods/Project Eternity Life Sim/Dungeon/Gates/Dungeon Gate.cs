using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // An iron gate across a hall, between its cells and the ones it closes off.
    public sealed class DungeonGate
    {
        public const int WidestCells = 3;

        // By how many cells they close.
        public static readonly string[] ArrayFurnitureName = new string[] { "Iron Gate", "Wide Iron Gate", "Great Iron Gate" };

        // The cells lie side by side across the hall, on the side people come from.
        public readonly Point FirstCell;
        public readonly int CellCount;
        // From its cells to the ones it closes off.
        public readonly DungeonSides.Sides ClosedSide;

        public DungeonGate(Point FirstCell, int CellCount, DungeonSides.Sides ClosedSide)
        {
            this.FirstCell = FirstCell;
            this.CellCount = CellCount;
            this.ClosedSide = ClosedSide;
        }

        // The same cells, closed on their other side.
        public DungeonGate GetTurned()
        {
            return new DungeonGate(FirstCell, CellCount, DungeonSides.GetOpposite(ClosedSide));
        }

        // Its name in the build catalog.
        public string GetFurnitureName()
        {
            return ArrayFurnitureName[CellCount - 1];
        }

        // The way its cells follow one another.
        public static Point GetAlong(DungeonSides.Sides ClosedSide)
        {
            Point Outward = DungeonSides.GetOutward(ClosedSide);
            return new Point(Math.Abs(Outward.Y), Math.Abs(Outward.X));
        }

        public List<Point> GetCells()
        {
            Point Along = GetAlong(ClosedSide);
            List<Point> ListCell = new List<Point>();
            for (int C = 0; C < CellCount; C++)
            {
                ListCell.Add(FirstCell + new Point(Along.X * C, Along.Y * C));
            }

            return ListCell;
        }

        public bool Holds(Point Cell)
        {
            return GetCells().Contains(Cell);
        }

        // The middle of its cells, in the floor's units.
        public Vector2 GetMiddle()
        {
            Point Along = GetAlong(ClosedSide);
            return DungeonKit.GetCenter(FirstCell) + Along.ToVector2() * (CellCount - 1) * DungeonKit.CellSize * 0.5f;
        }

        // Whether the point is on the side people come from.
        public bool IsInFront(Vector2 Point)
        {
            return GetDepth(Point) < 0f;
        }

        // Whether the point is as far aside as the gate goes, however far from it.
        public bool IsInLine(Vector2 Point)
        {
            return MathF.Abs(Vector2.Dot(Point - GetMiddle(), GetAlong(ClosedSide).ToVector2())) <= CellCount * DungeonKit.CellSize * 0.5f;
        }

        // How far past the gate the point is.
        float GetDepth(Vector2 Point)
        {
            return Vector2.Dot(Point - GetMiddle(), DungeonSides.GetOutward(ClosedSide).ToVector2()) - DungeonKit.CellSize * 0.5f;
        }

        // Whether someone who goes straight from one point to the other runs into it.
        public bool IsBetween(Vector2 From, Vector2 To)
        {
            float FromDepth = GetDepth(From);
            float ToDepth = GetDepth(To);
            if ((FromDepth < 0f) == (ToDepth < 0f))
            {
                return false;
            }

            return IsInLine(Vector2.Lerp(From, To, FromDepth / (FromDepth - ToDepth)));
        }
    }
}
