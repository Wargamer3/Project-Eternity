using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Islands in the open sky, each with a place people come to, and bridges between them.
    public sealed class SkyArchitect : OpenArchitect
    {
        const int SmallestSite = 7;
        const int LargestSite = 12;
        // The ground around a place, up to the rim of its island.
        const float SiteGap = 3.2f;
        // People keep this far inside the rim, in cells.
        const float RimGap = 0.9f;
        // The great hall keeps this far inside the rim, and this far from the bridges.
        const float HallGap = 1.4f;
        const int HallBridgeGap = 2;
        const string HallKindPath = "Sky/High Hall";
        static readonly DungeonPurpose[] ArrayRuinPurpose = new DungeonPurpose[] { DungeonPurpose.Treasure, DungeonPurpose.Rescue, DungeonPurpose.Shrine, DungeonPurpose.Guard };

        public override void DigRooms(DungeonFloor Floor, List<DungeonPlannedRoom> ListPlannedRoom, Point Link, Random Dice)
        {
            IslandChain Chain = new IslandChain(Floor, Link);
            if (Link.X >= 0)
            {
                ClearSite(Floor, GetArrivalPlace(Floor, Link, SmallestSite + 1), Dice);
            }

            foreach (SkyIsland Island in Chain.ListIsland)
            {
                if (Floor.Rooms.Count > 0 && Island == Chain.ListIsland[0])
                {
                    continue;
                }

                HighHall Hall = null;
                if (Floor.Rooms.Count > 0 && Island == Chain.GetWidestIsland())
                {
                    Hall = FindHall(Chain, Island, Dice);
                }

                if (Hall == null)
                {
                    ClearSite(Floor, GetSite(Island, Dice), Dice);
                }
                else
                {
                    RaiseHall(Floor, Hall, Dice);
                }
            }

            foreach (DungeonCell SkyCell in Floor.Cells)
            {
                if (SkyCell.RoomId >= 0)
                {
                    continue;
                }

                SkyCell.Role = DungeonRole.Sky;
                float Inside;
                Chain.GetNearestIsland(new Vector2(SkyCell.X + 0.5f, SkyCell.Y + 0.5f), out Inside);
                if (Inside >= RimGap)
                {
                    SkyCell.Role = DungeonRole.Floor;
                }
            }

            foreach (SkyBridge Bridge in Chain.ListBridge)
            {
                LayBridge(Floor, Bridge.Cells);
                CloseSides(Floor, Bridge);
            }

            RaiseRuins(Floor, ArrayRuinPurpose, Dice);
        }

        // A bridge that no trail goes over yet gets one from the places of both its islands.
        public override void AdornRooms(DungeonFloor Floor, Point Entry, bool[] ArrayPillarChoice, Random Dice)
        {
            Point Arrival = new Point(-1, -1);
            if (Floor.Index > 0)
            {
                Arrival = Entry;
            }

            IslandChain Chain = new IslandChain(Floor, Arrival);
            foreach (SkyBridge Bridge in Chain.ListBridge)
            {
                DigTrail(Floor, Floor.Rooms[Chain.ListIsland.IndexOf(Bridge.First)].Center, Bridge.Cells.Location, Dice);
                DigTrail(Floor, Floor.Rooms[Chain.ListIsland.IndexOf(Bridge.Second)].Center, new Point(Bridge.Cells.Right - 1, Bridge.Cells.Bottom - 1), Dice);
            }
        }

        // As large as the island leaves room for around it.
        static Rectangle GetSite(SkyIsland Island, Random Dice)
        {
            int LargestSide = Math.Clamp(Convert.ToInt32(MathF.Floor((Island.Reach * 0.8f - SiteGap) * 1.4142f)), SmallestSite, LargestSite);
            int SiteWidth = Dice.Next(SmallestSite, LargestSide + 1);
            int SiteHeight = Dice.Next(SmallestSite, LargestSide + 1);
            return new Rectangle(Convert.ToInt32(Island.Center.X) - SiteWidth / 2, Convert.ToInt32(Island.Center.Y) - SiteHeight / 2, SiteWidth, SiteHeight);
        }

        // Its ropes go on over the rims, up to its posts: people only step on it at its ends.
        static void CloseSides(DungeonFloor Floor, SkyBridge Bridge)
        {
            Rectangle Sides = Bridge.Cells;
            if (Bridge.GoesAlongX)
            {
                Sides.Inflate(0, 1);
            }
            else
            {
                Sides.Inflate(1, 0);
            }

            for (int Y = Sides.Top; Y < Sides.Bottom; Y++)
            {
                for (int X = Sides.Left; X < Sides.Right; X++)
                {
                    DungeonCell SideCell = Floor.At(X, Y);
                    if (SideCell.RoomId < 0 && !Bridge.Cells.Contains(X, Y))
                    {
                        SideCell.Role = DungeonRole.Sky;
                    }
                }
            }
        }

        // Null when it fits on the island neither way.
        static HighHall FindHall(IslandChain Chain, SkyIsland Island, Random Dice)
        {
            DungeonSides.Sides BrokenSide = Enum.GetValues<DungeonSides.Sides>()[Dice.Next(DungeonSides.SideCount)];
            for (int S = 0; S < DungeonSides.SideCount; S++)
            {
                HighHall Hall = new HighHall(Island.Center.ToPoint(), BrokenSide);
                if (Fits(Hall.Place, Chain, Island))
                {
                    return Hall;
                }

                BrokenSide = DungeonSides.GetNext(BrokenSide);
            }

            return null;
        }

        static bool Fits(Rectangle Place, IslandChain Chain, SkyIsland Island)
        {
            for (int C = 0; C < DungeonSides.SideCount; C++)
            {
                if (Island.GetInside(new Vector2(Place.Left + C % 2 * Place.Width, Place.Top + C / 2 * Place.Height)) < HallGap)
                {
                    return false;
                }
            }

            Place.Inflate(HallBridgeGap, HallBridgeGap);
            foreach (SkyBridge Bridge in Chain.ListBridge)
            {
                if (Place.Intersects(Bridge.Cells))
                {
                    return false;
                }
            }

            return true;
        }

        // What watches over it is always there, and its chest stands before its statue.
        static void RaiseHall(DungeonFloor Floor, HighHall Hall, Random Dice)
        {
            ClearSite(Floor, Hall.Place, Dice);
            DungeonRoom Room = Floor.RoomDetails[Floor.RoomDetails.Count - 1];
            Room.Purpose = DungeonPurpose.Guard;
            Room.Kind = DungeonTheme.GetThemeOf(HallKindPath).GetNamedRoomKind(HallKindPath);
            Room.ListMark.Add(new DungeonDrawnMark(DungeonDrawnMark.Kinds.Chest, Hall.GetChestCell()));
            foreach (Point StoneCell in Hall.GetStoneCells())
            {
                DungeonCell WallCell = Floor.At(StoneCell.X, StoneCell.Y);
                WallCell.Role = DungeonRole.Wall;
                Floor.SetKeptCell.Add(WallCell);
            }
        }

        // Nothing is ever set on it.
        static void LayBridge(DungeonFloor Floor, Rectangle Cells)
        {
            for (int Y = Cells.Top; Y < Cells.Bottom; Y++)
            {
                for (int X = Cells.Left; X < Cells.Right; X++)
                {
                    DigHallCell(Floor, X, Y);
                }
            }
        }
    }
}
