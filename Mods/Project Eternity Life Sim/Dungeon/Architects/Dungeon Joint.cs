using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Where a hall leads from one part of a floor to the one beside it. Each architect digs its own half, up to a cell near the line between them.
    public sealed class DungeonJoint
    {
        // How many cells of rock each half leaves before the line.
        const int EdgeCells = 2;
        const int HallCells = 2;
        // The hall keeps this far from the two ends of the line.
        const int EndCells = 4;

        readonly DungeonPart FirstPart;
        readonly DungeonPart SecondPart;
        // From the first part to the second.
        readonly Point Outward;
        // The two ends of the stretch of the line it goes through, on the whole floor.
        readonly int LineStart;
        readonly int LineEnd;
        // The last cell of the first half on the whole floor. Dig changes it.
        Point CrossingCell;

        public DungeonJoint(DungeonPart FirstPart, DungeonPart SecondPart, Point Outward, int LineStart, int LineEnd)
        {
            this.FirstPart = FirstPart;
            this.SecondPart = SecondPart;
            this.Outward = Outward;
            this.LineStart = LineStart;
            this.LineEnd = LineEnd;
        }

        // Digs the two halves, before the parts are moved to the whole floor.
        public void DigHalves(Random Dice)
        {
            Point Middle = GetCrossingCell((LineStart + LineEnd) / 2);
            int FirstRoomId = GetNearestRoomId(FirstPart, Middle);
            int SecondRoomId = GetNearestRoomId(SecondPart, Middle);
            Point FirstCenter = FirstPart.Floor.Rooms[FirstRoomId].Center + FirstPart.Place.Location;
            Point SecondCenter = SecondPart.Floor.Rooms[SecondRoomId].Center + SecondPart.Place.Location;
            int Along = (GetAlong(FirstCenter) + GetAlong(SecondCenter)) / 2;
            CrossingCell = GetCrossingCell(Math.Clamp(Along, LineStart + EndCells, LineEnd - EndCells));
            Point FarCell = GetFarCell();
            Point Inward = new Point(-Outward.X, -Outward.Y);
            FirstPart.Theme.Architect.DigWayOut(FirstPart.Floor, FirstRoomId, CrossingCell - FirstPart.Place.Location, Outward, Dice);
            SecondPart.Theme.Architect.DigWayOut(SecondPart.Floor, SecondRoomId, FarCell - SecondPart.Place.Location, Inward, Dice);
        }

        // Digs the rock left between the halves, once the parts are on the whole floor.
        public void DigMiddle(DungeonFloor WholeFloor)
        {
            Point Across = new Point(Math.Abs(Outward.Y), Math.Abs(Outward.X));
            int CellCount = DungeonGenerator.GetWalkLength(CrossingCell, GetFarCell());
            for (int C = 0; C <= CellCount; C++)
            {
                for (int L = 0; L < HallCells; L++)
                {
                    DungeonCell HallCell = WholeFloor.At(CrossingCell.X + Outward.X * C + Across.X * L, CrossingCell.Y + Outward.Y * C + Across.Y * L);
                    if (!HallCell.Walkable())
                    {
                        HallCell.Role = DungeonRole.Floor;
                        HallCell.Reserved = true;
                    }
                }
            }
        }

        Point GetFarCell()
        {
            int CellCount = EdgeCells * 2 + 1;
            return CrossingCell + new Point(Outward.X * CellCount, Outward.Y * CellCount);
        }

        int GetAlong(Point Cell)
        {
            return Cell.X * Math.Abs(Outward.Y) + Cell.Y * Math.Abs(Outward.X);
        }

        // The last cell of the first half, this far along the line.
        Point GetCrossingCell(int Along)
        {
            Rectangle Place = FirstPart.Place;
            if (Outward.X > 0)
            {
                return new Point(Place.Right - 1 - EdgeCells, Along);
            }

            if (Outward.X < 0)
            {
                return new Point(Place.Left + EdgeCells, Along);
            }

            if (Outward.Y > 0)
            {
                return new Point(Along, Place.Bottom - 1 - EdgeCells);
            }

            return new Point(Along, Place.Top + EdgeCells);
        }

        static int GetNearestRoomId(DungeonPart Part, Point Cell)
        {
            int NearestId = 0;
            int ShortestWalk = int.MaxValue;
            for (int R = 0; R < Part.Floor.Rooms.Count; R++)
            {
                int Walk = DungeonGenerator.GetWalkLength(Part.Floor.Rooms[R].Center + Part.Place.Location, Cell);
                if (Walk < ShortestWalk)
                {
                    ShortestWalk = Walk;
                    NearestId = R;
                }
            }

            return NearestId;
        }
    }
}
