using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Raises the walls of a ruin around a place of an open floor, on the cells past its ground. They belong to the place, and no trail goes through them.
    public sealed class RuinDigger
    {
        // A gate closes this many cells.
        const int WayCells = 2;
        // Too many cells for any gate: nobody closes a ruin in pieces.
        const int WideBreach = DungeonGate.WidestCells + 2;
        const int NarrowBreach = 2;
        // The corners keep at least this many cells of wall on each side.
        const int CornerCells = 2;

        readonly DungeonFloor Floor;
        readonly int RoomId;
        // The cells of the walls are those along its sides.
        readonly Rectangle Ring;

        public RuinDigger(DungeonFloor Floor, int RoomId)
        {
            this.Floor = Floor;
            this.RoomId = RoomId;
            Ring = Floor.Rooms[RoomId];
            Ring.Inflate(1, 1);
        }

        // With one way in, for a gate.
        public void RaiseWhole(Random Dice)
        {
            RaiseWalls();
            OpenSide(GetSide(Dice.Next(DungeonSides.SideCount)), WayCells, true, Dice);
            Floor.RoomDetails[RoomId].IsWalled = true;
        }

        // One side is wide open, and others have holes.
        public void RaiseBroken(Random Dice)
        {
            RaiseWalls();
            int WideSide = Dice.Next(DungeonSides.SideCount);
            for (int S = 0; S < DungeonSides.SideCount; S++)
            {
                if (S == WideSide)
                {
                    OpenSide(GetSide(S), WideBreach, false, Dice);
                }
                else if (Dice.Next(2) == 0)
                {
                    OpenSide(GetSide(S), NarrowBreach + Dice.Next(2), false, Dice);
                }
            }
        }

        static DungeonSides.Sides GetSide(int SideIndex)
        {
            return Enum.GetValues<DungeonSides.Sides>()[SideIndex];
        }

        void RaiseWalls()
        {
            for (int S = 0; S < DungeonSides.SideCount; S++)
            {
                for (int C = 0; C < RuinSide.CountCells(Ring, GetSide(S)); C++)
                {
                    Point WallPlace = RuinSide.GetCell(Ring, GetSide(S), C);
                    DungeonCell WallCell = Floor.At(WallPlace.X, WallPlace.Y);
                    WallCell.Role = DungeonRole.Wall;
                    WallCell.RoomId = RoomId;
                    Floor.SetKeptCell.Add(WallCell);
                }
            }
        }

        // Leaves a hole in the wall somewhere along the side. A way in stays clear on both sides of it.
        void OpenSide(DungeonSides.Sides Side, int CellCount, bool IsWay, Random Dice)
        {
            Point Outward = DungeonSides.GetOutward(Side);
            int First = Dice.Next(CornerCells, RuinSide.CountCells(Ring, Side) - CornerCells - CellCount + 1);
            for (int C = 0; C < CellCount; C++)
            {
                Point Place = RuinSide.GetCell(Ring, Side, First + C);
                DungeonCell HoleCell = Floor.At(Place.X, Place.Y);
                HoleCell.Role = DungeonRole.Floor;
                HoleCell.RoomId = -1;
                HoleCell.Reserved = IsWay;
                Floor.SetKeptCell.Remove(HoleCell);
                DungeonCell InnerCell = Floor.At(Place.X - Outward.X, Place.Y - Outward.Y);
                InnerCell.Reserved = InnerCell.Reserved || IsWay;
            }
        }
    }
}
