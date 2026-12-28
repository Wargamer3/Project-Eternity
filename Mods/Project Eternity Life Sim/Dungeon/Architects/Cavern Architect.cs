using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Caves of no regular shape, joined by winding ways that get narrow and wide.
    public sealed class CavernArchitect : DungeonArchitect
    {
        const int SmallestCave = 6;
        const int LargestCave = 13;
        const int ArrivalCave = 8;
        const int GapCells = 2;
        const int CellsPerCave = 140;
        const int FewestCaves = 3;
        const int MostCaves = 28;
        // How many cells of a cave go with each pillar.
        const int CellsPerPillar = 24;
        // The ground around the stairs and between two pillars stays clear this far.
        const int PillarGap = 4;
        // How wide a way into a cave drawn by hand is.
        const int DrawnWayCells = 2;
        // The rock that juts into a cave as much as this, in radians, is worn this far, and what is left of the sharpest corners half as far again.
        const float TipTurn = 1f;
        const float TipLength = 0.5f * DungeonKit.CellSize;

        public CavernArchitect()
            : base(40, 40, false, new DungeonWallShape(true, TipTurn, new float[] { TipLength, TipLength * 0.5f }, true))
        {
        }

        public override void DigRooms(DungeonFloor Floor, List<DungeonPlannedRoom> ListPlannedRoom, Point Link, Random Dice)
        {
            if (Link.X >= 0)
            {
                DigCave(Floor, GetArrivalPlace(Floor, Link, ArrivalCave), Dice);
            }
            else
            {
                DigCaveSomewhere(Floor, Dice);
            }

            DigPlannedRooms(Floor, ListPlannedRoom, Link, GapCells, DrawnWayCells, Dice);
            int CaveCount = Math.Clamp(Floor.Width * Floor.Height / CellsPerCave, FewestCaves, MostCaves);
            for (int C = Floor.Rooms.Count; C < CaveCount; C++)
            {
                DigCaveSomewhere(Floor, Dice);
            }
        }

        static void DigCaveSomewhere(DungeonFloor Floor, Random Dice)
        {
            int Width = Dice.Next(SmallestCave, LargestCave + 1);
            int Height = Dice.Next(SmallestCave, LargestCave + 1);
            Rectangle Place = FindRoomPlace(Floor, Width, Height, GapCells, Dice);
            if (Place.IsEmpty)
            {
                Place = FindRoomPlace(Floor, SmallestCave, SmallestCave, GapCells, Dice);
            }

            if (!Place.IsEmpty)
            {
                DigCave(Floor, Place, Dice);
            }
        }

        public override void DigHall(DungeonFloor Floor, DungeonLink Hall, Random Dice)
        {
            Point Start = GetHallEnd(Floor, Hall.A, Floor.Rooms[Hall.B].Center);
            Point End = GetHallEnd(Floor, Hall.B, Floor.Rooms[Hall.A].Center);
            CavernHallRoute Route = new CavernHallRoute(Floor, Hall.A, Hall.B, Start, End, Dice.Next());
            DigRoute(Floor, Route);
            OpenWayIn(Floor, Hall.A, Route.GetCells());
            OpenWayIn(Floor, Hall.B, Route.GetCells());
        }

        public override void DigWayOut(DungeonFloor Floor, int RoomId, Point End, Point Outward, Random Dice)
        {
            CavernHallRoute Route = new CavernHallRoute(Floor, RoomId, RoomId, GetHallEnd(Floor, RoomId, End), End, Dice.Next());
            DigRoute(Floor, Route);
            OpenWayIn(Floor, RoomId, Route.GetCells());
        }

        static void DigRoute(DungeonFloor Floor, CavernHallRoute Route)
        {
            foreach (Point WayCell in Route.GetCells())
            {
                DigHallCell(Floor, WayCell.X, WayCell.Y);
            }

            foreach (Point WideCell in Route.GetWideCells())
            {
                if (!Floor.At(WideCell.X, WideCell.Y).Walkable())
                {
                    DigHallCell(Floor, WideCell.X, WideCell.Y);
                }
            }
        }

        // A group arrives in the first cave.
        public override Point DigEntry(DungeonFloor Floor, Point Link, Random Dice)
        {
            return Floor.Rooms[0].Center;
        }

        // Rock that still holds the roof, here and there.
        public override void AdornRooms(DungeonFloor Floor, Point Entry, bool[] ArrayPillarChoice, Random Dice)
        {
            for (int C = 0; C < Floor.Rooms.Count; C++)
            {
                if (Floor.RoomDetails[C].IsDrawn)
                {
                    continue;
                }

                Rectangle Cave = Floor.Rooms[C];
                Point LastPillar = Cave.Center;
                for (int P = 0; P < Cave.Width * Cave.Height / CellsPerPillar; P++)
                {
                    int X = Dice.Next(Cave.Left, Cave.Right);
                    int Y = Dice.Next(Cave.Top, Cave.Bottom);
                    int Distance = Math.Abs(X - LastPillar.X) + Math.Abs(Y - LastPillar.Y);
                    int CenterDistance = Math.Abs(X - Cave.Center.X) + Math.Abs(Y - Cave.Center.Y);
                    if (Distance >= PillarGap && CenterDistance >= PillarGap && !Floor.At(X, Y).Reserved && IsClearAround(Floor, X, Y))
                    {
                        LeavePillar(Floor.At(X, Y));
                        LastPillar = new Point(X, Y);
                    }
                }
            }
        }

        static void DigCave(DungeonFloor Floor, Rectangle Place, Random Dice)
        {
            int RoomId = AddRoom(Floor, Place, Dice);
            foreach (Point CaveCell in new CavernRoomShape(Place, Dice).GetCells())
            {
                DigRoomCell(Floor, CaveCell.X, CaveCell.Y, RoomId);
            }

            Floor.At(Place.Center.X, Place.Center.Y).Reserved = true;
        }
    }
}
