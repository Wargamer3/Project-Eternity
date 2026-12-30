using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Finds the rounds that creatures go on an open floor: along the trails from one place to the next, and through the wilds between them, or along the water where there is some.
    // The same floor always gets the same ones. They stay away from where a group arrives, and never go through a gate.
    public sealed class PatrolRouteFinder
    {
        const int StretchCount = 3;
        const int LeastStretchCount = 2;
        // How far a stop is from the one before, in cells walked.
        const int ShortestStretch = 12;
        const int LongestStretch = 46;
        // How far from the stairs a round stays, in cells.
        const int StairsGap = 15;
        // How far from the middle of a place the trail that leads there can be.
        const int DoorstepCells = 14;
        // The wilds start this far from the places, and the shore ends this far from the water, in meters.
        const int WildGap = 4;
        const float ShoreStart = 1.5f;
        const float ShoreEnd = 9f;
        const int WildStopCount = 40;
        const int AttemptCount = 6;
        // The dice of the routes are not those of the creatures.
        const int RouteSeed = 7919;

        readonly DungeonFloor Floor;
        readonly Random Dice;
        // Where people get to while the gates are closed.
        readonly HashSet<DungeonCell> SetReachedCell;
        // Null on a floor without a sea.
        readonly CoastLine Coast;

        public PatrolRouteFinder(DungeonFloor Floor)
        {
            this.Floor = Floor;
            Dice = new Random(Floor.VisualSeed + RouteSeed);
            SetReachedCell = new DungeonGateFinder(Floor).GetReachedCells(Floor.At(Floor.EntryX, Floor.EntryY));
            if (Floor.GetLand().HasCoast)
            {
                Coast = CoastLine.GetCoast(Floor);
            }
        }

        public List<PatrolRoute> GetRoutes()
        {
            List<PatrolRoute> ListRoute = new List<PatrolRoute>();
            AddRoute(ListRoute, PatrolRoute.Kinds.Trail, GetTrailStops());
            AddRoute(ListRoute, PatrolRoute.Kinds.Wilds, GetWildStops());
            return ListRoute;
        }

        // The cell of a trail in front of each place, but for the one of the chief: it receives nobody.
        List<Point> GetTrailStops()
        {
            List<Point> ListStop = new List<Point>();
            for (int R = 1; R < Floor.Rooms.Count; R++)
            {
                if (Floor.RoomDetails[R].Purpose == DungeonPurpose.Lair)
                {
                    continue;
                }

                DungeonCell Doorstep = null;
                int ShortestWalk = DoorstepCells + 1;
                foreach (DungeonCell TrailCell in Floor.Cells)
                {
                    int Walk = DungeonGenerator.GetWalkLength(new Point(TrailCell.X, TrailCell.Y), Floor.Rooms[R].Center);
                    if (Walk < ShortestWalk && TrailCell.Reserved && IsOpen(TrailCell))
                    {
                        ShortestWalk = Walk;
                        Doorstep = TrailCell;
                    }
                }

                if (Doorstep != null)
                {
                    ListStop.Add(new Point(Doorstep.X, Doorstep.Y));
                }
            }

            return ListStop;
        }

        List<Point> GetWildStops()
        {
            List<DungeonCell> ListWildCell = new List<DungeonCell>();
            foreach (DungeonCell OpenCell in Floor.Cells)
            {
                if (!OpenCell.Reserved && IsOpen(OpenCell) && IsWild(OpenCell))
                {
                    ListWildCell.Add(OpenCell);
                }
            }

            List<Point> ListStop = new List<Point>();
            for (int S = 0; S < WildStopCount && ListWildCell.Count > 0; S++)
            {
                DungeonCell WildCell = ListWildCell[Dice.Next(ListWildCell.Count)];
                ListStop.Add(new Point(WildCell.X, WildCell.Y));
            }

            return ListStop;
        }

        // Out of the places, on ground people get to, far enough from the stairs.
        bool IsOpen(DungeonCell Cell)
        {
            return Cell.RoomId < 0 && Cell.Role == DungeonRole.Floor && SetReachedCell.Contains(Cell) && !IsNearStairs(Cell);
        }

        bool IsNearStairs(DungeonCell Cell)
        {
            Point Place = new Point(Cell.X, Cell.Y);
            bool IsNearDescent = Floor.DownX >= 0 && DungeonGenerator.GetWalkLength(Place, new Point(Floor.DownX, Floor.DownY)) < StairsGap;
            return IsNearDescent || DungeonGenerator.GetWalkLength(Place, new Point(Floor.UpX, Floor.UpY)) < StairsGap;
        }

        bool IsWild(DungeonCell Cell)
        {
            if (Coast != null)
            {
                float Inland = Coast.GetInland(new Point(Cell.X, Cell.Y));
                return Inland >= ShoreStart && Inland <= ShoreEnd;
            }

            foreach (Rectangle Place in Floor.Rooms)
            {
                Rectangle Surroundings = Place;
                Surroundings.Inflate(WildGap, WildGap);
                if (Surroundings.Contains(Cell.X, Cell.Y))
                {
                    return false;
                }
            }

            return true;
        }

        void AddRoute(List<PatrolRoute> ListRoute, PatrolRoute.Kinds Kind, List<Point> ListStop)
        {
            for (int A = 0; A < AttemptCount && ListStop.Count > LeastStretchCount; A++)
            {
                List<List<Point>> ListStretch = FindStretches(Kind, ListStop, ListStop[Dice.Next(ListStop.Count)]);
                if (ListStretch.Count >= LeastStretchCount && !IsShared(ListRoute, ListStretch[0][0]))
                {
                    ListRoute.Add(new PatrolRoute(Kind, ListStretch));
                    return;
                }
            }
        }

        // Two groups don't start from the same place: nobody would know who goes where.
        static bool IsShared(List<PatrolRoute> ListRoute, Point FirstStop)
        {
            foreach (PatrolRoute OtherRoute in ListRoute)
            {
                if (DungeonGenerator.GetWalkLength(OtherRoute.GetFirstStop(), FirstStop) <= PatrolRoute.GatheringCells * 4)
                {
                    return true;
                }
            }

            return false;
        }

        // Each time to the nearest stop that is far enough from all those before it.
        List<List<Point>> FindStretches(PatrolRoute.Kinds Kind, List<Point> ListStop, Point FirstStop)
        {
            List<Point> ListVisited = new List<Point>();
            ListVisited.Add(FirstStop);
            List<Point> ListLeft = new List<Point>(ListStop);
            List<List<Point>> ListStretch = new List<List<Point>>();
            while (ListStretch.Count < StretchCount)
            {
                Point LastStop = ListVisited[ListVisited.Count - 1];
                ListLeft.RemoveAll(LeftStop => IsVisited(ListVisited, LeftStop));
                Point NextStop = GetNearest(ListLeft, LastStop);
                if (ListLeft.Count == 0 || DungeonGenerator.GetWalkLength(LastStop, NextStop) > LongestStretch)
                {
                    return ListStretch;
                }

                ListLeft.Remove(NextStop);
                List<Point> ListCell = new TrailRoute(Floor, LastStop, NextStop, Dice.Next()).GetCells();
                ListCell.Reverse();
                if (CanWalk(Kind, ListCell))
                {
                    ListVisited.Add(NextStop);
                    ListStretch.Add(ListCell);
                }
            }

            return ListStretch;
        }

        static bool IsVisited(List<Point> ListVisited, Point Stop)
        {
            foreach (Point VisitedStop in ListVisited)
            {
                if (DungeonGenerator.GetWalkLength(VisitedStop, Stop) < ShortestStretch)
                {
                    return true;
                }
            }

            return false;
        }

        static Point GetNearest(List<Point> ListStop, Point From)
        {
            Point Nearest = From;
            int ShortestWalk = int.MaxValue;
            foreach (Point Stop in ListStop)
            {
                int Walk = DungeonGenerator.GetWalkLength(From, Stop);
                if (Walk < ShortestWalk)
                {
                    ShortestWalk = Walk;
                    Nearest = Stop;
                }
            }

            return Nearest;
        }

        // A trail goes through the places people go to. The wilds don't.
        bool CanWalk(PatrolRoute.Kinds Kind, List<Point> ListCell)
        {
            foreach (Point WalkedPoint in ListCell)
            {
                DungeonCell WalkedCell = Floor.At(WalkedPoint.X, WalkedPoint.Y);
                bool IsInPlace = WalkedCell.RoomId >= 0;
                if (!WalkedCell.Walkable() || !SetReachedCell.Contains(WalkedCell) || IsNearStairs(WalkedCell) || (IsInPlace && !IsOpenPlace(Kind, WalkedCell.RoomId)))
                {
                    return false;
                }
            }

            return true;
        }

        bool IsOpenPlace(PatrolRoute.Kinds Kind, int RoomId)
        {
            return Kind == PatrolRoute.Kinds.Trail && Floor.RoomDetails[RoomId].Purpose != DungeonPurpose.Lair;
        }
    }
}
