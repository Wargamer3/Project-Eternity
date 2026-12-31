using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Finds the way between two points of a floor, from cell to cell, however long the detour is. Points are in the floor's units, their Z the
    // level people stand at.
    public sealed class DungeonRoute
    {
        // How far the middle of a body stays from walls, ledges and furniture where it cuts across a room.
        const float Clearance = PhysicsManager.CharacterRadius + 2f;
        // Near its two ends a way may start or stop closer to them than that.
        const float LooseEnd = Clearance * 1.5f;
        const float SightStep = 4f;
        const int PointsInTurn = 14;

        readonly DungeonFloorPlan Plan;
        readonly DungeonFurnishing Furnishing;
        // The cells people walk through from middle to middle: doorways, steps, and the ground a stair reaches over.
        readonly HashSet<DungeonCell> SetNarrowCell;
        // The cells without furniture people walk to straight from each open cell, and back.
        readonly Dictionary<DungeonCell, List<DungeonCell>> DicNextCellsByCell;

        public DungeonRoute(DungeonFloorPlan Plan, DungeonFurnishing Furnishing)
        {
            this.Plan = Plan;
            this.Furnishing = Furnishing;
            SetNarrowCell = new HashSet<DungeonCell>();
            DicNextCellsByCell = new Dictionary<DungeonCell, List<DungeonCell>>();
            foreach (DungeonCell OpenCell in Plan.Floor.Cells)
            {
                if (!OpenCell.Walkable())
                {
                    continue;
                }

                List<DungeonCell> ListNextCell = Plan.GetNextCells(OpenCell);
                ListNextCell.RemoveAll(Furnishing.SetFurnishedCell.Contains);
                ListNextCell.RemoveAll(NextCell => Plan.Floor.IsBarred(DungeonFloorLayout.GetCenter(OpenCell), DungeonFloorLayout.GetCenter(NextCell)));
                DicNextCellsByCell.Add(OpenCell, ListNextCell);
                if (OpenCell.Role == DungeonRole.Door || Plan.IsStep(OpenCell) || IsBesideStairs(OpenCell))
                {
                    SetNarrowCell.Add(OpenCell);
                }
            }
        }

        // What is left of a way once its first stretch, of this length, is walked.
        public static PathSegment GetRest(PathSegment Way, float Length)
        {
            int Next = 1;
            float Left = Length;
            while (Next < Way.Polyline.Count - 1 && Vector3.Distance(Way.Polyline[Next - 1], Way.Polyline[Next]) <= Left)
            {
                Left -= Vector3.Distance(Way.Polyline[Next - 1], Way.Polyline[Next]);
                Next++;
            }

            float Span = Vector3.Distance(Way.Polyline[Next - 1], Way.Polyline[Next]);
            PathSegment Rest = new PathSegment();
            Rest.Polyline.Add(Vector3.Lerp(Way.Polyline[Next - 1], Way.Polyline[Next], Left / Math.Max(Left, Span)));
            for (int P = Next; P < Way.Polyline.Count; P++)
            {
                Rest.Polyline.Add(Way.Polyline[P]);
            }

            return Rest;
        }

        // The points to walk through from the start to the goal, both included. Empty when no way leads there.
        public List<Vector3> Find(Vector3 Start, Vector3 Goal)
        {
            DungeonCell StartCell = GetCell(Start);
            DungeonCell GoalCell = GetCell(Goal);
            if (GoalCell != null && GoalCell.IsGap())
            {
                // Whoever swims or flies there is waited for on the shore.
                GoalCell = GetShoreCell(GoalCell);
                Goal = new Vector3(DungeonFloorLayout.GetCenter(GoalCell), Plan.GetLevel(GoalCell));
            }

            if (StartCell != null && StartCell.IsGap())
            {
                StartCell = GetShoreCell(StartCell);
            }

            if (StartCell == null || GoalCell == null || !StartCell.Walkable() || !GoalCell.Walkable())
            {
                return new List<Vector3>();
            }

            if (StartCell == GoalCell)
            {
                return new List<Vector3> { Start, Goal };
            }

            DungeonCell FirstCell = GetWayIn(StartCell);
            DungeonCell LastCell = GetWayIn(GoalCell);
            if (FirstCell == null || LastCell == null)
            {
                return new List<Vector3>();
            }

            List<DungeonCell> ListCell = GetCellsBetween(FirstCell, LastCell);
            if (ListCell.Count == 0)
            {
                return new List<Vector3>();
            }

            List<Vector3> ListPoint = new List<Vector3>();
            ListPoint.Add(Start);
            for (int C = 0; C < ListCell.Count; C++)
            {
                if (Plan.IsStep(ListCell[C]))
                {
                    AddSteps(ListCell, C, ListPoint);
                }
                else
                {
                    AddPoint(new Vector3(DungeonFloorLayout.GetCenter(ListCell[C]), Plan.GetLevel(ListCell[C])), ListPoint);
                }
            }

            AddPoint(Goal, ListPoint);
            return CutCorners(ListPoint);
        }

        // The nearest cell people walk on to one of the sea.
        DungeonCell GetShoreCell(DungeonCell SeaCell)
        {
            DungeonCell NearestCell = null;
            float ShortestDistance = float.MaxValue;
            foreach (DungeonCell OpenCell in DicNextCellsByCell.Keys)
            {
                float Distance = Vector2.Distance(DungeonFloorLayout.GetCenter(OpenCell), DungeonFloorLayout.GetCenter(SeaCell));
                if (Distance < ShortestDistance && !Furnishing.SetFurnishedCell.Contains(OpenCell))
                {
                    ShortestDistance = Distance;
                    NearestCell = OpenCell;
                }
            }

            return NearestCell;
        }

        // The cells nearest to the first one, itself included, with room for one body each.
        public List<DungeonCell> GetStandingCells(DungeonCell FirstCell, int Count)
        {
            List<DungeonCell> ListStandingCell = new List<DungeonCell>();
            HashSet<DungeonCell> SetReached = new HashSet<DungeonCell>();
            Queue<DungeonCell> ListReached = new Queue<DungeonCell>();
            SetReached.Add(FirstCell);
            ListReached.Enqueue(FirstCell);
            while (ListReached.Count > 0 && ListStandingCell.Count < Count)
            {
                DungeonCell Reached = ListReached.Dequeue();
                if (Reached.Role == DungeonRole.Floor && !Plan.IsStep(Reached))
                {
                    ListStandingCell.Add(Reached);
                }

                foreach (DungeonCell NextCell in DicNextCellsByCell[Reached])
                {
                    if (SetReached.Add(NextCell))
                    {
                        ListReached.Enqueue(NextCell);
                    }
                }
            }

            return ListStandingCell;
        }

        DungeonCell GetCell(Vector3 Point)
        {
            return Plan.Ground.GetCell(new Vector2(Point.X, Point.Y));
        }

        DungeonCell GetNeighbor(DungeonCell Cell, DungeonSides.Sides Side)
        {
            return Plan.GetNeighbor(new Point(Cell.X, Cell.Y), Side);
        }

        bool IsBesideStairs(DungeonCell OpenCell)
        {
            foreach (DungeonSides.Sides Side in Enum.GetValues<DungeonSides.Sides>())
            {
                DungeonCell Neighbor = GetNeighbor(OpenCell, Side);
                if (Neighbor != null && Neighbor.Role == DungeonRole.StairUp)
                {
                    return true;
                }
            }

            return false;
        }

        // The cell a point is reached from: its own, or the one its furniture is used from when some stands there. Null when furniture closes it off.
        DungeonCell GetWayIn(DungeonCell Cell)
        {
            if (!Furnishing.SetFurnishedCell.Contains(Cell))
            {
                return Cell;
            }

            DungeonCell UseCell = Furnishing.GetUseCell(Cell);
            if (UseCell != null)
            {
                return UseCell;
            }

            return GetNearestOpenCell(Cell);
        }

        // People stand in the middle of the widest pieces too, under a canopy or in a hut: the first cell without furniture on the way out. Null when there is none.
        DungeonCell GetNearestOpenCell(DungeonCell FurnishedCell)
        {
            HashSet<DungeonCell> SetSeenCell = new HashSet<DungeonCell>();
            Queue<DungeonCell> ListReached = new Queue<DungeonCell>();
            SetSeenCell.Add(FurnishedCell);
            ListReached.Enqueue(FurnishedCell);
            while (ListReached.Count > 0)
            {
                foreach (DungeonCell NextCell in Plan.GetNextCells(ListReached.Dequeue()))
                {
                    if (!Furnishing.SetFurnishedCell.Contains(NextCell))
                    {
                        return NextCell;
                    }

                    if (SetSeenCell.Add(NextCell))
                    {
                        ListReached.Enqueue(NextCell);
                    }
                }
            }

            return null;
        }

        // The cells of a shortest way, both ends included. Empty when there is none.
        List<DungeonCell> GetCellsBetween(DungeonCell First, DungeonCell Last)
        {
            List<DungeonCell> ListCell = new List<DungeonCell>();
            // The cell after each reached one, on the way to the last.
            Dictionary<DungeonCell, DungeonCell> DicNextByCell = new Dictionary<DungeonCell, DungeonCell>();
            Queue<DungeonCell> ListReached = new Queue<DungeonCell>();
            DicNextByCell.Add(Last, Last);
            ListReached.Enqueue(Last);
            while (ListReached.Count > 0 && !DicNextByCell.ContainsKey(First))
            {
                DungeonCell Reached = ListReached.Dequeue();
                foreach (DungeonCell PreviousCell in DicNextCellsByCell[Reached])
                {
                    if (DicNextByCell.TryAdd(PreviousCell, Reached))
                    {
                        ListReached.Enqueue(PreviousCell);
                    }
                }
            }

            if (!DicNextByCell.ContainsKey(First))
            {
                return ListCell;
            }

            DungeonCell Walked = First;
            while (Walked != Last)
            {
                ListCell.Add(Walked);
                Walked = DicNextByCell[Walked];
            }

            ListCell.Add(Last);
            return ListCell;
        }

        // Up, down or along the steps. A way that starts or ends on them leaves out what is behind it.
        void AddSteps(List<DungeonCell> ListCell, int StepIndex, List<Vector3> ListPoint)
        {
            if (StepIndex > 0)
            {
                AddPoint(GetStepSide(ListCell[StepIndex], ListCell[StepIndex - 1]), ListPoint);
            }

            if (StepIndex + 1 < ListCell.Count)
            {
                AddPoint(GetStepSide(ListCell[StepIndex], ListCell[StepIndex + 1]), ListPoint);
            }
        }

        // Where people pass between the steps and the cell: the middle of their top or of their foot, or their own middle for the steps beside.
        Vector3 GetStepSide(DungeonCell Step, DungeonCell Other)
        {
            Vector2 Climb = DungeonSides.GetOutward(Plan.GetClimbSide(Step)).ToVector2();
            float Ahead = Vector2.Dot(new Vector2(Other.X - Step.X, Other.Y - Step.Y), Climb) * 0.5f;
            return new Vector3(DungeonFloorLayout.GetCenter(Step) + Climb * Ahead * DungeonKit.CellSize, Plan.GetLevel(Step) + (Ahead + 0.5f) * DungeonKit.Rise);
        }

        static void AddPoint(Vector3 Point, List<Vector3> ListPoint)
        {
            if (ListPoint[ListPoint.Count - 1] != Point)
            {
                ListPoint.Add(Point);
            }
        }

        // Leaves out the points a straight walk passes by.
        List<Vector3> CutCorners(List<Vector3> ListPoint)
        {
            List<Vector3> ListKept = new List<Vector3>();
            int Last = ListPoint.Count - 1;
            int Kept = 0;
            ListKept.Add(ListPoint[0]);
            while (Kept < Last)
            {
                Kept = GetFarPoint(ListPoint, Kept);
                ListKept.Add(ListPoint[Kept]);
            }

            return ListKept;
        }

        // A point far along the way that people reach straight from this one. The first ones are looked at in turn. On open ground, doing so to the end of a long way takes far too long:
        // the next one is looked for twice as far each time, then between the last one found and the first that something hides.
        int GetFarPoint(List<Vector3> ListPoint, int From)
        {
            int Reached = From + 1;
            while (Reached + 1 < ListPoint.Count && Reached - From < PointsInTurn)
            {
                if (!IsClear(ListPoint[From], ListPoint[Reached + 1]))
                {
                    return Reached;
                }

                Reached++;
            }

            int Hidden = ListPoint.Count;
            int Stride = 1;
            while (Reached + 1 < Hidden)
            {
                int Middle = (Reached + Hidden) / 2;
                if (Hidden == ListPoint.Count)
                {
                    Middle = Math.Min(Reached + Stride, Hidden - 1);
                    Stride *= 2;
                }

                if (IsClear(ListPoint[From], ListPoint[Middle]))
                {
                    Reached = Middle;
                }
                else
                {
                    Hidden = Middle;
                }
            }

            return Reached;
        }

        bool IsClear(Vector3 From, Vector3 To)
        {
            if (MathF.Abs(From.Z - To.Z) > 1f || Plan.Floor.IsBarred(new Vector2(From.X, From.Y), new Vector2(To.X, To.Y)))
            {
                return false;
            }

            float Length = Vector3.Distance(From, To);
            for (float Walked = 0f; Walked < Length + SightStep; Walked += SightStep)
            {
                float Along = MathF.Min(Walked, Length);
                float Margin = Clearance;
                if (Along < LooseEnd || Length - Along < LooseEnd)
                {
                    Margin = 0f;
                }

                if (!IsOpenGround(From + (To - From) * (Along / Length), Margin))
                {
                    return false;
                }
            }

            return true;
        }

        // Whether nothing stands within the margin of the point, on ground of its level. The sides are looked at between their corners too, where the tip of a rock may reach in.
        bool IsOpenGround(Vector3 Point, float Margin)
        {
            for (int Y = -1; Y <= 1; Y++)
            {
                for (int X = -1; X <= 1; X++)
                {
                    Vector3 Corner = Point + new Vector3(X * Margin, Y * Margin, 0f);
                    DungeonCell Cell = GetCell(Corner);
                    if (Cell == null || !Cell.Walkable() || Plan.Ground.HasPillar(new Vector2(Corner.X, Corner.Y)) || SetNarrowCell.Contains(Cell)
                        || Furnishing.SetFurnishedCell.Contains(Cell) || MathF.Abs(Plan.GetLevel(Cell) - Point.Z) > 2f)
                    {
                        return false;
                    }
                }
            }

            return true;
        }
    }
}
