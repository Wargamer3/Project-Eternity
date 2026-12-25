using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The squares a fortress is laid out on, with a line of rock between them. A room fills several, and a hall runs from one to the next.
    public sealed class FortressGrid
    {
        // How far apart two squares are, the line of rock included.
        public const int SquareCells = 4;
        public const int HallCells = SquareCells - 1;
        const int EdgeCells = 2;

        readonly DungeonFloor Floor;
        // The first cell of the first square.
        readonly Point Origin;
        public readonly int ColumnCount;
        public readonly int RowCount;

        // The squares are laid out so that this cell is in the middle of one.
        public FortressGrid(DungeonFloor Floor, Point MiddleCell)
        {
            this.Floor = Floor;
            Origin = new Point(GetFirstCell(MiddleCell.X), GetFirstCell(MiddleCell.Y));
            ColumnCount = (Floor.Width - EdgeCells - Origin.X + 1) / SquareCells;
            RowCount = (Floor.Height - EdgeCells - Origin.Y + 1) / SquareCells;
        }

        static int GetFirstCell(int MiddleCell)
        {
            int Past = MiddleCell - HallCells / 2 - EdgeCells;
            return EdgeCells + (Past % SquareCells + SquareCells) % SquareCells;
        }

        // The one that holds the cell, or the line of rock after it.
        public Point GetSquare(Point Cell)
        {
            return new Point((Cell.X - Origin.X) / SquareCells, (Cell.Y - Origin.Y) / SquareCells);
        }

        public Point GetMiddle(Point Square)
        {
            return new Point(Origin.X + Square.X * SquareCells + HallCells / 2, Origin.Y + Square.Y * SquareCells + HallCells / 2);
        }

        // The cells of a room that fills these squares.
        public Rectangle GetCells(Rectangle Squares)
        {
            return new Rectangle(Origin.X + Squares.X * SquareCells, Origin.Y + Squares.Y * SquareCells, Squares.Width * SquareCells - 1, Squares.Height * SquareCells - 1);
        }

        public bool Contains(Point Square)
        {
            return Square.X >= 0 && Square.Y >= 0 && Square.X < ColumnCount && Square.Y < RowCount;
        }

        // The cells of both squares and of the line of rock between them, or of the only one.
        public Rectangle GetCellsBetween(Point FirstSquare, Point SecondSquare)
        {
            Point Corner = new Point(Math.Min(FirstSquare.X, SecondSquare.X), Math.Min(FirstSquare.Y, SecondSquare.Y));
            return GetCells(new Rectangle(Corner.X, Corner.Y, Math.Abs(FirstSquare.X - SecondSquare.X) + 1, Math.Abs(FirstSquare.Y - SecondSquare.Y) + 1));
        }

        // Whether no room drawn by hand, nor the rock around one, is in the way of a hall there.
        public bool IsClear(Point FirstSquare, Point SecondSquare)
        {
            return Contains(FirstSquare) && Contains(SecondSquare) && !HoldsDrawnCell(GetCellsBetween(FirstSquare, SecondSquare));
        }

        bool HoldsDrawnCell(Rectangle Cells)
        {
            foreach (DungeonCell FloorCell in GetFloorCells(Cells))
            {
                if (Floor.SetKeptCell.Contains(FloorCell) || (FloorCell.RoomId >= 0 && Floor.RoomDetails[FloorCell.RoomId].IsDrawn))
                {
                    return true;
                }
            }

            return false;
        }

        // Whether nothing is dug there yet.
        public bool IsRock(Point FirstSquare, Point SecondSquare)
        {
            if (!IsClear(FirstSquare, SecondSquare))
            {
                return false;
            }

            foreach (DungeonCell FloorCell in GetFloorCells(GetCellsBetween(FirstSquare, SecondSquare)))
            {
                if (FloorCell.Walkable())
                {
                    return false;
                }
            }

            return true;
        }

        // The square nearest to the cell where a hall can go.
        public Point GetNearestClearSquare(Point Cell)
        {
            Point NearestSquare = GetSquare(Cell);
            int ShortestWalk = int.MaxValue;
            for (int Y = 0; Y < RowCount; Y++)
            {
                for (int X = 0; X < ColumnCount; X++)
                {
                    Point Square = new Point(X, Y);
                    int Walk = DungeonGenerator.GetWalkLength(GetMiddle(Square), Cell);
                    if (Walk < ShortestWalk && IsClear(Square, Square))
                    {
                        ShortestWalk = Walk;
                        NearestSquare = Square;
                    }
                }
            }

            return NearestSquare;
        }

        List<DungeonCell> GetFloorCells(Rectangle Cells)
        {
            List<DungeonCell> ListCell = new List<DungeonCell>();
            for (int Y = Cells.Top; Y < Cells.Bottom; Y++)
            {
                for (int X = Cells.Left; X < Cells.Right; X++)
                {
                    ListCell.Add(Floor.At(X, Y));
                }
            }

            return ListCell;
        }
    }
}
