using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Creatures that go their round together on an open floor: they walk to the next stop one behind the other, stay there for a while, and walk on. A fight or a noise only takes them
    // away for a time.
    public sealed class DungeonPatrol
    {
        // From one creature to the next one.
        const float Spacing = 2.2f * PracticeMath.UnitsPerMeter;
        // They don't all walk in the same steps.
        const float SideStep = 0.55f * PracticeMath.UnitsPerMeter;
        const double ShortestRestSeconds = 5d;
        const double RestSpanSeconds = 11d;
        // The way is looked for again from one cell to another this many cells further: a trail winds less than its cells do.
        const int CellsPerPoint = 5;

        readonly DungeonPlace Place;
        readonly PatrolRoute Route;
        readonly List<PlayerCharacter> ListMember;
        // Not the dice of the rules.
        readonly Random Dice;
        int StopIndex;
        bool GoesBack;
        double RestSeconds;

        public DungeonPatrol(DungeonPlace Place, PatrolRoute Route)
        {
            this.Place = Place;
            this.Route = Route;
            ListMember = new List<PlayerCharacter>();
            Dice = new Random();
            RestSeconds = Dice.NextDouble() * RestSpanSeconds;
        }

        public void Join(PlayerCharacter Creature)
        {
            ListMember.Add(Creature);
        }

        public bool Contains(PlayerCharacter Creature)
        {
            return ListMember.Contains(Creature);
        }

        public void Update(double ElapsedSeconds)
        {
            List<PlayerCharacter> ListWalker = new List<PlayerCharacter>();
            foreach (PlayerCharacter Member in ListMember)
            {
                if (Member.CurrentHP <= 0)
                {
                    continue;
                }

                if (Member.Combat.CombatEncounter != null)
                {
                    RestSeconds = ShortestRestSeconds;
                    return;
                }

                if (Member.Orders.TopObjective() != null)
                {
                    return;
                }

                ListWalker.Add(Member);
            }

            RestSeconds -= ElapsedSeconds;
            if (ListWalker.Count > 0 && RestSeconds <= 0d)
            {
                RestSeconds = ShortestRestSeconds + Dice.NextDouble() * RestSpanSeconds;
                WalkOn(ListWalker);
            }
        }

        void WalkOn(List<PlayerCharacter> ListWalker)
        {
            if (StopIndex == Route.ListStretch.Count)
            {
                GoesBack = true;
            }
            else if (StopIndex == 0)
            {
                GoesBack = false;
            }

            List<Point> ListCell;
            if (GoesBack)
            {
                StopIndex--;
                ListCell = new List<Point>(Route.ListStretch[StopIndex]);
                ListCell.Reverse();
            }
            else
            {
                ListCell = Route.ListStretch[StopIndex];
                StopIndex++;
            }

            List<Vector3> ListTrailPoint = GetTrailPoints(GetFreeCells(ListCell));
            if (ListTrailPoint.Count < 2)
            {
                return;
            }

            // The one closest to where they go leads.
            Vector3 Ahead = ListTrailPoint[1];
            ListWalker.Sort((First, Second) => Vector3.Distance(ArenaGround.GetWorldPosition(First), Ahead).CompareTo(Vector3.Distance(ArenaGround.GetWorldPosition(Second), Ahead)));
            for (int W = 0; W < ListWalker.Count; W++)
            {
                Send(ListWalker[W], ListTrailPoint, W);
            }
        }

        // Those with nothing on them: what stands in the open came after the trails.
        List<Point> GetFreeCells(List<Point> ListCell)
        {
            List<Point> ListFreeCell = new List<Point>();
            foreach (Point Cell in ListCell)
            {
                Vector3 CellPoint = GetWorldPoint(Cell);
                if (!Place.IsFurnished(new Vector2(CellPoint.X, CellPoint.Y)))
                {
                    ListFreeCell.Add(Cell);
                }
            }

            return ListFreeCell;
        }

        // The points of the world to walk through from the first cell to the last one.
        List<Vector3> GetTrailPoints(List<Point> ListCell)
        {
            List<Vector3> ListTrailPoint = new List<Vector3>();
            if (ListCell.Count < 2)
            {
                return ListTrailPoint;
            }

            ListTrailPoint.Add(GetWorldPoint(ListCell[0]));
            for (int C = 0; C < ListCell.Count - 1; C += CellsPerPoint)
            {
                Vector3 Start = GetWorldPoint(ListCell[C]);
                Vector3 End = GetWorldPoint(ListCell[Math.Min(C + CellsPerPoint, ListCell.Count - 1)]);
                List<Vector3> ListWay = Place.GetWay(Start, End);
                for (int W = 1; W < ListWay.Count; W++)
                {
                    ListTrailPoint.Add(ListWay[W]);
                }
            }

            return ListTrailPoint;
        }

        Vector3 GetWorldPoint(Point Cell)
        {
            return Place.GetWorldPoint(Place.Floor.At(Cell.X, Cell.Y));
        }

        // Along the trail, to a place in line before its end.
        void Send(PlayerCharacter Walker, List<Vector3> ListTrailPoint, int Rank)
        {
            List<Vector3> ListWay = Place.GetWay(ArenaGround.GetWorldPosition(Walker), ListTrailPoint[1]);
            if (ListWay.Count == 0)
            {
                // Something pushed it where no way of the floor starts.
                CharacterJourney.QueueWalk(Walker, ArenaGround.GetLocalPosition(Walker, ListTrailPoint[1]), Walker.SharedMapContex.CurrentMapInfo);
                return;
            }

            float Side = SideStep * (Rank % 3 - 1);
            float Length = GetLength(ListTrailPoint) - Spacing * Rank;
            float Walked = Vector3.Distance(ListTrailPoint[0], ListTrailPoint[1]);
            PathSegment Way = new PathSegment();
            foreach (Vector3 FirstPoint in ListWay)
            {
                Way.Polyline.Add(ArenaGround.GetLocalPosition(Walker, FirstPoint));
            }

            for (int P = 2; P < ListTrailPoint.Count && Walked < Length; P++)
            {
                Vector3 Stretch = ListTrailPoint[P] - ListTrailPoint[P - 1];
                float StretchLength = Stretch.Length();
                if (StretchLength < 1f)
                {
                    continue;
                }

                float Share = Math.Min(1f, (Length - Walked) / StretchLength);
                Vector3 Aside = Vector3.Normalize(new Vector3(-Stretch.Y, Stretch.X, 0f)) * Side;
                Vector3 WayPoint = ListTrailPoint[P - 1] + Stretch * Share;
                if (HasRoom(WayPoint))
                {
                    WayPoint += Aside;
                }

                Way.Polyline.Add(ArenaGround.GetLocalPosition(Walker, WayPoint));
                Walked += StretchLength;
            }

            List<PathSegment> ListSegment = new List<PathSegment>();
            ListSegment.Add(Way);
            List<AutomatedAction> ListStep = new List<AutomatedAction>();
            ListStep.Add(new FollowPath(Walker, ListSegment, Walker.SharedMapContex.CurrentMapInfo));
            Walker.Orders.GiveOrder("Patrol", ListStep);
        }

        // Whether nothing stands on the ground around the point.
        bool HasRoom(Vector3 WorldPoint)
        {
            for (int Y = -1; Y <= 1; Y++)
            {
                for (int X = -1; X <= 1; X++)
                {
                    Vector3 NearPoint = WorldPoint + new Vector3(X, Y, 0f) * DungeonKit.CellSize;
                    if (Place.GetThemeAt(NearPoint) == null || Place.IsFurnished(new Vector2(NearPoint.X, NearPoint.Y)))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        static float GetLength(List<Vector3> ListTrailPoint)
        {
            float Length = 0f;
            for (int P = 1; P < ListTrailPoint.Count; P++)
            {
                Length += Vector3.Distance(ListTrailPoint[P - 1], ListTrailPoint[P]);
            }

            return Length;
        }
    }
}
