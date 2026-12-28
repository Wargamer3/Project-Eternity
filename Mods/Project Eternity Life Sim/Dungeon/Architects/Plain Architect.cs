using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One wide stretch of open ground with a winding edge, some outcrops of rock in it, and places people come there for, in the open or within the walls of a ruin.
    public sealed class PlainArchitect : DungeonArchitect
    {
        // How deep the edge goes into the floor, at least and at most.
        const int LeastEdge = 4;
        const int EdgeDepth = 17;
        const float EdgeWave = 27f;
        const int CutCorner = 22;
        const int SmallestSite = 7;
        const int LargestSite = 12;
        const int SiteGap = 9;
        const int CellsPerSite = 1400;
        const int FewestSites = 4;
        const int MostSites = 14;
        // How many places are looked for before there are enough. Those that reach into the edge don't count.
        const int SiteAttempts = 120;
        const int CellsPerOutcrop = 330;
        const float SmallestOutcrop = 2.7f;
        const float LargestOutcrop = 6.5f;
        // The ground left around an outcrop, so that people walk around it.
        const int OutcropGap = 4;
        // The rock of the edge is at least this wide.
        const int ThinnestRock = 4;
        // People walk all around the walls of a ruin.
        const int RuinGap = 3;
        // One of the other places out of this many has broken walls.
        const int BrokenRuinEvery = 3;
        // One camp out of this many is a peaceful one, and one of the others out of this many has walls.
        const int RestEvery = 3;
        const int FortEvery = 3;
        // What is worth keeping goes behind walls, even broken ones.
        static readonly DungeonPurpose[] ArrayRuinPurpose = new DungeonPurpose[] { DungeonPurpose.Treasure, DungeonPurpose.Rescue, DungeonPurpose.Shrine, DungeonPurpose.Guard };

        public PlainArchitect()
            : base(128, 128, false, new DungeonWallShape(true, 0f, new float[0], false))
        {
        }

        public override void DigRooms(DungeonFloor Floor, List<DungeonPlannedRoom> ListPlannedRoom, Point Link, Random Dice)
        {
            Point Drift = new Point(Dice.Next(4096), Dice.Next(4096));
            if (Link.X >= 0)
            {
                ClearSite(Floor, GetArrivalPlace(Floor, Link, SmallestSite + 1), Dice);
            }

            int SiteCount = Math.Clamp(Floor.Width * Floor.Height / CellsPerSite, FewestSites, MostSites);
            for (int S = 0; S < SiteAttempts && Floor.Rooms.Count < SiteCount; S++)
            {
                Rectangle Place = FindRoomPlace(Floor, Dice.Next(SmallestSite, LargestSite + 1), Dice.Next(SmallestSite, LargestSite + 1), SiteGap, Dice);
                if (!Place.IsEmpty && IsWithinEdge(Floor, Place, Drift))
                {
                    ClearSite(Floor, Place, Dice);
                }
            }

            foreach (DungeonCell OpenCell in Floor.Cells)
            {
                if (OpenCell.RoomId < 0 && IsWithinEdge(Floor, OpenCell.X, OpenCell.Y, Drift))
                {
                    OpenCell.Role = DungeonRole.Floor;
                }
            }

            RemoveThinRock(Floor);
            RaiseRuins(Floor, Dice);
            LeaveOutcrops(Floor, Dice);
        }

        // People walk anywhere: only the trail is marked, and nothing is set on it.
        public override void DigHall(DungeonFloor Floor, DungeonLink Hall, Random Dice)
        {
            DigTrail(Floor, Floor.Rooms[Hall.A].Center, Floor.Rooms[Hall.B].Center, Dice);
        }

        public override void DigWayOut(DungeonFloor Floor, int RoomId, Point End, Point Outward, Random Dice)
        {
            DigTrail(Floor, Floor.Rooms[RoomId].Center, End, Dice);
        }

        // A group arrives in the first place.
        public override Point DigEntry(DungeonFloor Floor, Point Link, Random Dice)
        {
            return Floor.Rooms[0].Center;
        }

        public override void AdornRooms(DungeonFloor Floor, Point Entry, bool[] ArrayPillarChoice, Random Dice)
        {
        }

        static void DigTrail(DungeonFloor Floor, Point Start, Point End, Random Dice)
        {
            foreach (Point TrailCell in new TrailRoute(Floor, Start, End, Dice.Next()).GetCells())
            {
                DigHallCell(Floor, TrailCell.X, TrailCell.Y);
            }
        }

        // The place furthest from where people arrive has walls that a gate can close, and so has another one. Some of the rest have what is left of theirs.
        static void RaiseRuins(DungeonFloor Floor, Random Dice)
        {
            List<int> ListRoomId = new List<int>();
            for (int R = 1; R < Floor.Rooms.Count; R++)
            {
                if (IsOpenAround(Floor, Floor.Rooms[R]))
                {
                    ListRoomId.Add(R);
                }
            }

            ListRoomId.Sort((FirstId, SecondId) => GetWalkToArrival(Floor, SecondId).CompareTo(GetWalkToArrival(Floor, FirstId)));
            int SecondWalled = 1 + Dice.Next(Math.Max(1, ListRoomId.Count - 1));
            for (int R = 0; R < ListRoomId.Count; R++)
            {
                RuinDigger Ruin = new RuinDigger(Floor, ListRoomId[R]);
                DungeonRoom Place = Floor.RoomDetails[ListRoomId[R]];
                Place.Purpose = ArrayRuinPurpose[Dice.Next(ArrayRuinPurpose.Length)];
                if (R == 0 || R == SecondWalled)
                {
                    Ruin.RaiseWhole(Dice);
                }
                else if (Dice.Next(BrokenRuinEvery) == 0)
                {
                    Ruin.RaiseBroken(Dice);
                }
                else
                {
                    Place.Purpose = ChooseCamp(Dice);
                    if (Place.Purpose == DungeonPurpose.Guard && Dice.Next(FortEvery) == 0)
                    {
                        Ruin.RaiseBroken(Dice);
                    }
                }
            }
        }

        // What a place without walls is for.
        static DungeonPurpose ChooseCamp(Random Dice)
        {
            if (Dice.Next(RestEvery) == 0)
            {
                return DungeonPurpose.Rest;
            }

            return DungeonPurpose.Guard;
        }

        static int GetWalkToArrival(DungeonFloor Floor, int RoomId)
        {
            return DungeonGenerator.GetWalkLength(Floor.Rooms[RoomId].Center, Floor.Rooms[0].Center);
        }

        static bool IsOpenAround(DungeonFloor Floor, Rectangle Place)
        {
            Place.Inflate(RuinGap, RuinGap);
            for (int Y = Place.Top; Y < Place.Bottom; Y++)
            {
                for (int X = Place.Left; X < Place.Right; X++)
                {
                    if (Floor.IsRock(X, Y))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        static void ClearSite(DungeonFloor Floor, Rectangle Place, Random Dice)
        {
            int RoomId = AddRoom(Floor, Place, Dice);
            Floor.RoomDetails[RoomId].Purpose = ChooseCamp(Dice);
            for (int Y = Place.Top; Y < Place.Bottom; Y++)
            {
                for (int X = Place.Left; X < Place.Right; X++)
                {
                    DigRoomCell(Floor, X, Y, RoomId);
                }
            }

            Floor.At(Place.Center.X, Place.Center.Y).Reserved = true;
        }

        static bool IsWithinEdge(DungeonFloor Floor, Rectangle Place, Point Drift)
        {
            return IsWithinEdge(Floor, Place.Left, Place.Top, Drift) && IsWithinEdge(Floor, Place.Right - 1, Place.Top, Drift)
                && IsWithinEdge(Floor, Place.Left, Place.Bottom - 1, Drift) && IsWithinEdge(Floor, Place.Right - 1, Place.Bottom - 1, Drift);
        }

        // The edge winds, and cuts the corners of the floor.
        static bool IsWithinEdge(DungeonFloor Floor, int X, int Y, Point Drift)
        {
            int SideX = Math.Min(X, Floor.Width - 1 - X);
            int SideY = Math.Min(Y, Floor.Height - 1 - Y);
            float Wave = Math.Clamp(LandNoise.Get((X + Drift.X) / EdgeWave, (Y + Drift.Y) / EdgeWave) * 0.6f + 0.5f, 0f, 1f);
            float Edge = LeastEdge + Wave * EdgeDepth;
            return SideX >= Edge && SideY >= Edge && SideX + SideY >= Edge * 2f + CutCorner;
        }

        // The crest of a narrow strip of rock rises slowly enough to walk up. Only the rock a whole block fits in is left.
        static void RemoveThinRock(DungeonFloor Floor)
        {
            HashSet<Point> SetThickRock = new HashSet<Point>();
            for (int Y = 1 - ThinnestRock; Y < Floor.Height; Y++)
            {
                for (int X = 1 - ThinnestRock; X < Floor.Width; X++)
                {
                    if (!IsRock(Floor, X, Y))
                    {
                        continue;
                    }

                    for (int C = 0; C < ThinnestRock * ThinnestRock; C++)
                    {
                        SetThickRock.Add(new Point(X + C % ThinnestRock, Y + C / ThinnestRock));
                    }
                }
            }

            foreach (DungeonCell EdgeCell in Floor.Cells)
            {
                if (!SetThickRock.Contains(new Point(EdgeCell.X, EdgeCell.Y)) && Floor.IsRock(EdgeCell.X, EdgeCell.Y))
                {
                    EdgeCell.Role = DungeonRole.Floor;
                }
            }
        }

        // Whether nothing but rock is in the block that starts there.
        static bool IsRock(DungeonFloor Floor, int Left, int Top)
        {
            for (int C = 0; C < ThinnestRock * ThinnestRock; C++)
            {
                if (!Floor.IsRock(Left + C % ThinnestRock, Top + C / ThinnestRock))
                {
                    return false;
                }
            }

            return true;
        }

        // Rock left standing here and there, away from the places and from each other.
        static void LeaveOutcrops(DungeonFloor Floor, Random Dice)
        {
            int OutcropCount = Floor.Width * Floor.Height / CellsPerOutcrop;
            for (int O = 0; O < OutcropCount; O++)
            {
                float Reach = MathHelper.Lerp(SmallestOutcrop, LargestOutcrop, Convert.ToSingle(Dice.NextDouble()));
                float Stretch = 0.65f + Convert.ToSingle(Dice.NextDouble()) * 0.7f;
                Point Center = new Point(Dice.Next(Floor.Width), Dice.Next(Floor.Height));
                if (IsClear(Floor, Center, Convert.ToInt32(Reach * MathF.Max(1f, Stretch)) + OutcropGap))
                {
                    LeaveOutcrop(Floor, Center, Reach, Stretch);
                }
            }
        }

        static void LeaveOutcrop(DungeonFloor Floor, Point Center, float Reach, float Stretch)
        {
            int Side = Convert.ToInt32(MathF.Ceiling(Reach * MathF.Max(1f, Stretch)));
            for (int Y = Center.Y - Side; Y <= Center.Y + Side; Y++)
            {
                for (int X = Center.X - Side; X <= Center.X + Side; X++)
                {
                    if (new Vector2(X - Center.X, (Y - Center.Y) / Stretch).Length() <= Reach)
                    {
                        Floor.At(X, Y).Role = DungeonRole.Empty;
                    }
                }
            }
        }

        // Whether the ground is open and free this far around the cell.
        static bool IsClear(DungeonFloor Floor, Point Center, int Reach)
        {
            for (int Y = Center.Y - Reach; Y <= Center.Y + Reach; Y++)
            {
                for (int X = Center.X - Reach; X <= Center.X + Reach; X++)
                {
                    if (Floor.IsSolid(X, Y) || Floor.At(X, Y).RoomId >= 0)
                    {
                        return false;
                    }
                }
            }

            return true;
        }
    }
}
