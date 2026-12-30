using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A bay of sand between the sea and the rock, with stacks of rock in the water, the places people come there for, and a ship that ran aground on the edge of the water.
    public sealed class BeachArchitect : OpenArchitect
    {
        const int SmallestSite = 8;
        const int LargestSite = 12;
        const int SiteGap = 8;
        const int SiteCount = 9;
        const int SiteAttempts = 220;
        // The sand is dry this far from the water, in meters. Nobody camps closer.
        const float DryReach = 6f;
        const int CellsPerOutcrop = 520;
        const float SmallestOutcrop = 2.6f;
        const float LargestOutcrop = 5f;
        const int StackCount = 9;
        const int StackAttempts = 60;
        const float SmallestStack = 1.9f;
        const float LargestStack = 3.6f;
        // How many cells of water are around a stack.
        const int StackGap = 3;
        // The middle of the ship lies this far from the edge of the water, in meters, and the ship this many cells at least from the two sides of the bay.
        const float WreckInland = 4f;
        const int WreckEdge = 34;
        const int WreckAttempts = 24;
        const int WreckGap = 6;
        const string WreckKindPath = "Beach/Shipwreck";
        // Some places are close to the water, for what comes out of it.
        const int ShoreSiteCount = 2;
        const float ShoreReach = 15f;
        const float ShoreSiteReach = 3.5f;
        static readonly string[] ArrayShoreKindPath = new string[] { "Beach/Boat Landing", "Beach/Tide Nest" };
        static readonly DungeonPurpose[] ArrayRuinPurpose = new DungeonPurpose[] { DungeonPurpose.Treasure, DungeonPurpose.Rescue, DungeonPurpose.Guard };

        public override void DigRooms(DungeonFloor Floor, List<DungeonPlannedRoom> ListPlannedRoom, Point Link, Random Dice)
        {
            CoastLine Coast = new CoastLine(Floor, Link);
            Point Drift = GetDrift(Dice);
            if (Link.X >= 0)
            {
                ClearSite(Floor, GetArrivalPlace(Floor, Link, SmallestSite), Dice);
            }

            // People arrive in the first place: the ship is another one.
            ClearSites(Floor, Coast, Drift, 1, Dice);
            GroundShip(Floor, Coast, Dice);
            ClearShoreSites(Floor, Coast, Drift, Dice);
            ClearSites(Floor, Coast, Drift, SiteCount, Dice);
            foreach (DungeonCell OpenCell in Floor.Cells)
            {
                if (OpenCell.RoomId < 0 && Coast.IsSea(new Point(OpenCell.X, OpenCell.Y)))
                {
                    OpenCell.Role = DungeonRole.Sea;
                }
                else if (OpenCell.RoomId < 0 && IsWithinEdge(Floor, OpenCell.X, OpenCell.Y, Drift))
                {
                    OpenCell.Role = DungeonRole.Floor;
                }
            }

            RemoveThinRock(Floor);
            RaiseRuins(Floor, ArrayRuinPurpose, Dice);
            LeaveOutcrops(Floor, CellsPerOutcrop, SmallestOutcrop, LargestOutcrop, Dice);
            LeaveStacks(Floor, Dice);
            CloseCutOffCells(Floor, Coast);
        }

        // On dry sand, until there are this many places.
        static void ClearSites(DungeonFloor Floor, CoastLine Coast, Point Drift, int PlaceCount, Random Dice)
        {
            for (int S = 0; S < SiteAttempts && Floor.Rooms.Count < PlaceCount; S++)
            {
                Rectangle Place = FindRoomPlace(Floor, Dice.Next(SmallestSite, LargestSite + 1), Dice.Next(SmallestSite, LargestSite + 1), SiteGap, Dice);
                if (!Place.IsEmpty && IsWithinEdge(Floor, Place, Drift) && GetLeastInland(Coast, Place) >= DryReach)
                {
                    ClearSite(Floor, Place, Dice);
                }
            }
        }

        // Close to the water, one of each kind.
        static void ClearShoreSites(DungeonFloor Floor, CoastLine Coast, Point Drift, Random Dice)
        {
            int Left = ShoreSiteCount;
            for (int S = 0; S < SiteAttempts && Left > 0; S++)
            {
                Rectangle Place = FindRoomPlace(Floor, Dice.Next(SmallestSite, LargestSite + 1), Dice.Next(SmallestSite, LargestSite + 1), SiteGap, Dice);
                if (Place.IsEmpty || !IsWithinEdge(Floor, Place, Drift))
                {
                    continue;
                }

                float Inland = GetLeastInland(Coast, Place);
                if (Inland >= ShoreSiteReach && Inland <= ShoreReach)
                {
                    Left--;
                    ClearSite(Floor, Place, Dice);
                    SetKind(Floor, ArrayShoreKindPath[Left % ArrayShoreKindPath.Length]);
                }
            }
        }

        // What the last place is, instead of what chance would make of it. Creatures wait there.
        static void SetKind(DungeonFloor Floor, string KindPath)
        {
            DungeonRoom Room = Floor.RoomDetails[Floor.RoomDetails.Count - 1];
            Room.Purpose = DungeonPurpose.Guard;
            Room.Kind = DungeonTheme.GetThemeOf(KindPath).GetNamedRoomKind(KindPath);
        }

        // How far from the water the corner of the place that is the closest to it lies.
        static float GetLeastInland(CoastLine Coast, Rectangle Place)
        {
            float LeastInland = float.MaxValue;
            for (int C = 0; C < DungeonSides.SideCount; C++)
            {
                LeastInland = MathF.Min(LeastInland, Coast.GetInland(new Point(Place.Left + C % 2 * (Place.Width - 1), Place.Top + C / 2 * (Place.Height - 1))));
            }

            return LeastInland;
        }

        // Lays the ship along the edge of the water, where there is room for it.
        static void GroundShip(DungeonFloor Floor, CoastLine Coast, Random Dice)
        {
            DungeonSides.Sides BowSide = DungeonSides.GetNext(Coast.Side);
            if (Dice.Next(2) == 0)
            {
                BowSide = DungeonSides.GetOpposite(BowSide);
            }

            for (int W = 0; W < WreckAttempts; W++)
            {
                Shipwreck Ship = new Shipwreck(GetShoreCell(Floor, Coast, Dice.Next(WreckEdge, Floor.Width - WreckEdge)), BowSide);
                if (!IsFarFromPlaces(Floor, Ship.Place))
                {
                    continue;
                }

                ClearSite(Floor, Ship.Place, Dice);
                SetKind(Floor, WreckKindPath);
                Floor.RoomDetails[Floor.RoomDetails.Count - 1].ListMark.Add(new DungeonDrawnMark(DungeonDrawnMark.Kinds.Chest, Ship.GetChestCell()));
                foreach (Point HullCell in Ship.GetHullCells())
                {
                    DungeonCell WallCell = Floor.At(HullCell.X, HullCell.Y);
                    WallCell.Role = DungeonRole.Wall;
                    Floor.SetKeptCell.Add(WallCell);
                }

                return;
            }
        }

        // The cell where the middle of the ship lies, on the row or the column that goes from this cell of the side into the land.
        static Point GetShoreCell(DungeonFloor Floor, CoastLine Coast, int SideCell)
        {
            Point Inward = DungeonSides.GetOutward(DungeonSides.GetOpposite(Coast.Side));
            Point ShoreCell = RuinSide.GetCell(new Rectangle(0, 0, Floor.Width, Floor.Height), Coast.Side, SideCell);
            while (Coast.GetInland(ShoreCell) < WreckInland)
            {
                ShoreCell += Inward;
            }

            return ShoreCell;
        }

        static bool IsFarFromPlaces(DungeonFloor Floor, Rectangle Place)
        {
            Place.Inflate(WreckGap, WreckGap);
            foreach (Rectangle OtherPlace in Floor.Rooms)
            {
                if (Place.Intersects(OtherPlace))
                {
                    return false;
                }
            }

            return true;
        }

        // Rock that stands alone in the sea.
        static void LeaveStacks(DungeonFloor Floor, Random Dice)
        {
            int Left = StackCount;
            for (int S = 0; S < StackAttempts && Left > 0; S++)
            {
                float Reach = MathHelper.Lerp(SmallestStack, LargestStack, Convert.ToSingle(Dice.NextDouble()));
                Point Center = new Point(Dice.Next(Floor.Width), Dice.Next(Floor.Height));
                if (IsSeaAround(Floor, Center, Convert.ToInt32(Reach) + StackGap))
                {
                    LeaveOutcrop(Floor, Center, Reach, 0.75f + Convert.ToSingle(Dice.NextDouble()) * 0.5f);
                    Left--;
                }
            }
        }

        static bool IsSeaAround(DungeonFloor Floor, Point Center, int Reach)
        {
            for (int Y = Center.Y - Reach; Y <= Center.Y + Reach; Y++)
            {
                for (int X = Center.X - Reach; X <= Center.X + Reach; X++)
                {
                    DungeonCell SeaCell = Floor.At(X, Y);
                    if (SeaCell == null || SeaCell.Role != DungeonRole.Sea)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        // The rock of the headlands cuts off some corners of the bay. Nobody gets there: they are rock too, or sea when they are wet.
        static void CloseCutOffCells(DungeonFloor Floor, CoastLine Coast)
        {
            HashSet<DungeonCell> SetReached = new HashSet<DungeonCell>();
            Queue<DungeonCell> ListReached = new Queue<DungeonCell>();
            DungeonCell FirstCell = Floor.At(Floor.Rooms[0].Center.X, Floor.Rooms[0].Center.Y);
            SetReached.Add(FirstCell);
            ListReached.Enqueue(FirstCell);
            while (ListReached.Count > 0)
            {
                DungeonCell Reached = ListReached.Dequeue();
                foreach (DungeonSides.Sides CellSide in Enum.GetValues<DungeonSides.Sides>())
                {
                    Point Outward = DungeonSides.GetOutward(CellSide);
                    DungeonCell NextCell = Floor.At(Reached.X + Outward.X, Reached.Y + Outward.Y);
                    if (NextCell != null && NextCell.Walkable() && SetReached.Add(NextCell))
                    {
                        ListReached.Enqueue(NextCell);
                    }
                }
            }

            foreach (DungeonCell OpenCell in Floor.Cells)
            {
                bool IsAtSide = OpenCell.X < LeastEdge || OpenCell.Y < LeastEdge || OpenCell.X >= Floor.Width - LeastEdge || OpenCell.Y >= Floor.Height - LeastEdge;
                if (!OpenCell.Walkable() || OpenCell.RoomId >= 0 || (SetReached.Contains(OpenCell) && !IsAtSide))
                {
                    continue;
                }

                OpenCell.Role = DungeonRole.Empty;
                if (Coast.GetInland(new Point(OpenCell.X, OpenCell.Y)) < 0f)
                {
                    OpenCell.Role = DungeonRole.Sea;
                }
            }
        }
    }
}
