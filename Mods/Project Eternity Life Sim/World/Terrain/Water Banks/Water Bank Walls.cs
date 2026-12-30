using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Where the rock walls of some chunks and of those around them stand, from the grass that runs to their edges.
    internal sealed class WaterBankWalls
    {
        // How large the squares the walls are noted in are, in units.
        private const float SquareSize = 96f;

        private readonly HashSet<Point> SetSquare;

        internal WaterBankWalls(WorldSlot Slot, List<Point> ListCell)
        {
            SetSquare = new HashSet<Point>();
            HashSet<Point> SetReadCell = new HashSet<Point>();
            foreach (Point Cell in ListCell)
            {
                for (int N = 0; N < 9; N++)
                {
                    Point ReadCell = new Point(Cell.X + N % 3 - 1, Cell.Y + N / 3 - 1);
                    if (Slot.Holds(ReadCell.X, ReadCell.Y) && SetReadCell.Add(ReadCell))
                    {
                        AddWalls(Slot, ReadCell);
                    }
                }
            }
        }

        private void AddWalls(WorldSlot Slot, Point Cell)
        {
            HeightField Field = WorldStream.ChunkAt(Cell.X, Cell.Y, true).Heights;
            if (Field == null)
            {
                return;
            }

            foreach (GroundStrip Strip in Field.ListStrip)
            {
                if (!Strip.IsFromWall())
                {
                    continue;
                }

                foreach (Vector3 Place in Strip.GetPlaces())
                {
                    SetSquare.Add(GetSquare(new Vector2(Place.X + Cell.X * Slot.ChunkSize, Place.Z + Cell.Y * Slot.ChunkSize)));
                }
            }
        }

        private static Point GetSquare(Vector2 Place)
        {
            return new Point(Convert.ToInt32(MathF.Floor(Place.X / SquareSize)), Convert.ToInt32(MathF.Floor(Place.Y / SquareSize)));
        }

        internal bool StandAt(Vector2 Place)
        {
            return SetSquare.Contains(GetSquare(Place));
        }
    }
}
