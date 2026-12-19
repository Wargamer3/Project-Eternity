using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class TownRoadNetwork
    {
        sealed class Junction
        {
            internal readonly int Index;
            internal readonly Vector2 Site;
            internal readonly List<Leg> ListDepartures;
            internal float Remaining;
            internal float StreetDistance;

            internal Junction(int Index, Vector2 Site)
            {
                this.Index = Index;
                this.Site = Site;
                ListDepartures = new List<Leg>();
            }
        }

        sealed class Span : IComparable<Span>
        {
            internal readonly RoadCrossing Crossing;
            internal readonly float Length;
            internal readonly int Order;
            internal int Users;
            internal bool Closed;

            internal Span(RoadCrossing Crossing, int Order)
            {
                this.Crossing = Crossing;
                this.Order = Order;
                Length = Vector2.Distance(Crossing.Start, Crossing.End);
            }

            public int CompareTo(Span Other)
            {
                int Rank = Other.Users.CompareTo(Users);
                if (Rank == 0)
                {
                    Rank = Length.CompareTo(Other.Length);
                }
                if (Rank == 0)
                {
                    Rank = Order.CompareTo(Other.Order);
                }
                return Rank;
            }
        }

        sealed class Leg
        {
            internal readonly Junction From;
            internal readonly Junction To;
            internal readonly Vector2 Direction;
            internal readonly float Cost;
            internal readonly Span WaterSpan;
            internal int Search;
            internal float Distance;
            internal Leg Previous;

            internal Leg(Junction From, Junction To, float Cost, Span WaterSpan)
            {
                this.From = From;
                this.To = To;
                this.Cost = Cost;
                this.WaterSpan = WaterSpan;
                Direction = Vector2.Normalize(To.Site - From.Site);
            }

            internal bool IsOpen()
            {
                return WaterSpan == null || !WaterSpan.Closed;
            }
        }

        readonly WorldGenerator Terrain;
        readonly float Step;
        readonly Dictionary<Vector2, Junction> DicJunctions;
        readonly List<Junction> ListJunctions;
        readonly Dictionary<Point, List<Junction>> DicNearby;
        readonly HashSet<Point> SetLegs;
        readonly List<Span> ListSpans;
        internal readonly List<RoadCrossing> ListSelectedCrossings;
        int Search;

        internal TownRoadNetwork(WorldGenerator Terrain)
        {
            this.Terrain = Terrain;
            Step = Math.Max(64f, Terrain.Chunks * Terrain.Slot.ChunkSize / 192f);
            DicJunctions = new Dictionary<Vector2, Junction>();
            ListJunctions = new List<Junction>();
            DicNearby = new Dictionary<Point, List<Junction>>();
            SetLegs = new HashSet<Point>();
            ListSpans = new List<Span>();
            ListSelectedCrossings = new List<RoadCrossing>();
        }

        Point Cell(Vector2 Site)
        {
            return new Point(Convert.ToInt32(Math.Floor(Site.X / Step)), Convert.ToInt32(Math.Floor(Site.Y / Step)));
        }

        Junction GetJunction(Vector2 Site)
        {
            if (!DicJunctions.TryGetValue(Site, out Junction Stop))
            {
                Stop = new Junction(ListJunctions.Count, Site);
                DicJunctions.Add(Site, Stop);
                ListJunctions.Add(Stop);
                Point Block = Cell(Site);
                if (!DicNearby.TryGetValue(Block, out List<Junction> ListStops))
                {
                    ListStops = new List<Junction>();
                    DicNearby.Add(Block, ListStops);
                }
                ListStops.Add(Stop);
            }
            return Stop;
        }

        void Connect(Junction From, Junction To, RoadCrossing Crossing)
        {
            if (From == To || !SetLegs.Add(new Point(Math.Min(From.Index, To.Index), Math.Max(From.Index, To.Index))))
            {
                return;
            }
            float Cost;
            Span WaterSpan = null;
            if (Crossing == null)
            {
                Cost = Terrain.LandRoadCost(From.Site, To.Site);
                if (float.IsPositiveInfinity(Cost))
                {
                    return;
                }
            }
            else
            {
                WaterSpan = new Span(Crossing, ListSpans.Count);
                ListSpans.Add(WaterSpan);
                Cost = WaterSpan.Length * 1.15f;
                if (Crossing.Kind == RoadCrossing.CrossingKinds.Bridge)
                {
                    Cost = WaterSpan.Length * 1.5f;
                }
            }
            From.ListDepartures.Add(new Leg(From, To, Cost, WaterSpan));
            To.ListDepartures.Add(new Leg(To, From, Cost, WaterSpan));
        }

        List<Junction>[] Build(List<Vector2> ListSites, List<Vector2>[] ArrayEntrances)
        {
            float Minimum = Terrain.MinChunk * Terrain.Slot.ChunkSize;
            float Maximum = Minimum + Terrain.Chunks * Terrain.Slot.ChunkSize;
            int First = Convert.ToInt32(Math.Floor(Minimum / Step)) + 1;
            int Last = Convert.ToInt32(Math.Ceiling(Maximum / Step));
            for (int Z = First; Z < Last; Z++)
            {
                for (int X = First; X < Last; X++)
                {
                    Vector2 Site = new Vector2(X, Z) * Step;
                    if (Terrain.RoadGroundIsDry(Site, Site, 0f))
                    {
                        GetJunction(Site);
                    }
                }
            }
            int GridCount = ListJunctions.Count;
            List<Junction>[] ArrayGates = new List<Junction>[ListSites.Count];
            for (int T = 0; T < ListSites.Count; T++)
            {
                ArrayGates[T] = new List<Junction>();
                foreach (Vector2 Entrance in ArrayEntrances[T])
                {
                    Junction Gate = GetJunction(Entrance);
                    if (!ArrayGates[T].Contains(Gate))
                    {
                        ArrayGates[T].Add(Gate);
                    }
                }
                if (ArrayGates[T].Count == 0)
                {
                    ArrayGates[T].Add(GetJunction(ListSites[T]));
                }
            }
            float BankStep = Math.Max(Terrain.Slot.Spacing, Math.Min(Step * 0.5f, RoadCrossing.MaximumSpan * 0.5f));
            int FirstBank = Convert.ToInt32(Math.Floor(Minimum / BankStep)) + 1;
            int LastBank = Convert.ToInt32(Math.Ceiling(Maximum / BankStep));
            for (int Z = FirstBank; Z < LastBank; Z++)
            {
                for (int X = FirstBank; X < LastBank; X++)
                {
                    foreach (RoadCrossing Crossing in Terrain.CrossingsFromBank(new Point(X, Z), BankStep))
                    {
                        Connect(GetJunction(Crossing.Start), GetJunction(Crossing.End), Crossing);
                    }
                }
            }
            for (int J = 0; J < GridCount; J++)
            {
                Junction Origin = ListJunctions[J];
                Point GridCell = new Point(Convert.ToInt32(Origin.Site.X / Step), Convert.ToInt32(Origin.Site.Y / Step));
                for (int Z = 0; Z <= 3; Z++)
                {
                    for (int X = -3; X <= 3; X++)
                    {
                        int Across = Math.Abs(X);
                        if ((Z == 0 && X != 1) || (Z > 1 && (Across == 0 || Across == Z)))
                        {
                            continue;
                        }
                        Vector2 Next = new Vector2(GridCell.X + X, GridCell.Y + Z) * Step;
                        if (DicJunctions.TryGetValue(Next, out Junction Neighbor))
                        {
                            Connect(Origin, Neighbor, null);
                        }
                    }
                }
            }
            float Reach = Step * (155f / 64f);
            for (int J = GridCount; J < ListJunctions.Count; J++)
            {
                Junction Stop = ListJunctions[J];
                Point Block = Cell(Stop.Site);
                for (int Z = Block.Y - 3; Z <= Block.Y + 3; Z++)
                {
                    for (int X = Block.X - 3; X <= Block.X + 3; X++)
                    {
                        if (DicNearby.TryGetValue(new Point(X, Z), out List<Junction> ListNearby))
                        {
                            foreach (Junction Neighbor in ListNearby)
                            {
                                if (Neighbor.Index < J && Vector2.DistanceSquared(Stop.Site, Neighbor.Site) <= Reach * Reach)
                                {
                                    Connect(Stop, Neighbor, null);
                                }
                            }
                        }
                    }
                }
            }
            return ArrayGates;
        }

        // Ignoring turn costs gives a lower bound for each arrival heading, including the last town street.
        void MeasureRemaining(List<Junction> ListGates, Vector2 Center)
        {
            PriorityQueue<Junction, float> Open = new PriorityQueue<Junction, float>();
            foreach (Junction Stop in ListJunctions)
            {
                Stop.Remaining = float.PositiveInfinity;
                Stop.StreetDistance = float.PositiveInfinity;
            }
            foreach (Junction Gate in ListGates)
            {
                Gate.StreetDistance = Vector2.Distance(Gate.Site, Center);
                Gate.Remaining = Gate.StreetDistance;
                Open.Enqueue(Gate, Gate.Remaining);
            }
            while (Open.TryDequeue(out Junction Stop, out float Distance))
            {
                if (Distance > Stop.Remaining)
                {
                    continue;
                }
                foreach (Leg Exit in Stop.ListDepartures)
                {
                    float Next = Distance + Exit.Cost;
                    if (Exit.IsOpen() && Next < Exit.To.Remaining)
                    {
                        Exit.To.Remaining = Next;
                        Open.Enqueue(Exit.To, Next);
                    }
                }
            }
        }

        List<Leg> GetRoute(List<Junction> ListGates, Vector2 Center, out float Best)
        {
            Search++;
            Best = float.PositiveInfinity;
            Leg Arrival = null;
            PriorityQueue<Leg, float> Open = new PriorityQueue<Leg, float>();
            foreach (Junction Gate in ListGates)
            {
                if (float.IsPositiveInfinity(Gate.Remaining))
                {
                    continue;
                }
                foreach (Leg Exit in Gate.ListDepartures)
                {
                    if (Exit.IsOpen())
                    {
                        Exit.Previous = null;
                        Exit.Search = Search;
                        Exit.Distance = Vector2.Distance(Gate.Site, Center) + Exit.Cost;
                        Open.Enqueue(Exit, Exit.Distance + Exit.To.Remaining);
                    }
                }
            }
            while (Open.TryDequeue(out Leg Entry, out float Estimate))
            {
                if (Estimate >= Best)
                {
                    break;
                }
                if (Estimate > Entry.Distance + Entry.To.Remaining)
                {
                    continue;
                }
                float Complete = Entry.Distance + Entry.To.StreetDistance;
                if (Complete < Best)
                {
                    Arrival = Entry;
                    Best = Complete;
                }
                foreach (Leg Exit in Entry.To.ListDepartures)
                {
                    float Distance = Entry.Distance + Exit.Cost;
                    if (Exit.To == Entry.From || Distance + Exit.To.Remaining >= Best || !Exit.IsOpen() || (Exit.Search == Search && Distance >= Exit.Distance))
                    {
                        continue;
                    }
                    float Turn = MathF.Acos(Math.Clamp(Vector2.Dot(Entry.Direction, Exit.Direction), -1f, 1f));
                    Distance += 100f * Turn * Turn;
                    if (Exit.Search != Search || Distance < Exit.Distance)
                    {
                        Exit.Distance = Distance;
                        Exit.Previous = Entry;
                        Exit.Search = Search;
                        Open.Enqueue(Exit, Distance + Exit.To.Remaining);
                    }
                }
            }
            List<Leg> ListRoute = new List<Leg>();
            while (Arrival != null)
            {
                ListRoute.Add(Arrival);
                Arrival = Arrival.Previous;
            }
            ListRoute.Reverse();
            return ListRoute;
        }

        internal List<Vector2>[,] Plan(List<Vector2> ListSites, List<Vector2>[] ArrayEntrances)
        {
            int Count = ListSites.Count;
            List<Vector2>[,] ArrayRoutes = new List<Vector2>[Count, Count];
            if (Count < 2)
            {
                return ArrayRoutes;
            }
            List<Junction>[] ArrayGates = Build(ListSites, ArrayEntrances);
            List<Leg>[,] ArrayPaths = new List<Leg>[Count, Count];
            float[,] ArrayCosts = new float[Count, Count];
            bool Conflict;
            do
            {
                foreach (Span WaterSpan in ListSpans)
                {
                    WaterSpan.Users = 0;
                }
                for (int T = 1; T < Count; T++)
                {
                    MeasureRemaining(ArrayGates[T], ListSites[T]);
                    for (int O = 0; O < T; O++)
                    {
                        ArrayPaths[O, T] = GetRoute(ArrayGates[O], ListSites[O], out float Cost);
                        ArrayCosts[O, T] = Cost;
                        ArrayCosts[T, O] = Cost;
                    }
                }
                for (int T = 0; T < Count; T++)
                {
                    for (int N = T + 1; N < Count; N++)
                    {
                        ArrayRoutes[T, N] = null;
                        List<Leg> ListPath = ArrayPaths[T, N];
                        if (ListPath.Count == 0 || HasNearerTown(ArrayCosts, T, N, Count))
                        {
                            continue;
                        }
                        List<Vector2> ListRoad = new List<Vector2> { ListPath[0].From.Site };
                        foreach (Leg Section in ListPath)
                        {
                            ListRoad.Add(Section.To.Site);
                            if (Section.WaterSpan != null)
                            {
                                Section.WaterSpan.Users++;
                            }
                        }
                        ArrayRoutes[T, N] = ListRoad;
                    }
                }
                Conflict = CloseOverlappingSpans();
            } while (Conflict);
            return ArrayRoutes;
        }

        static bool HasNearerTown(float[,] ArrayCosts, int Start, int End, int Count)
        {
            float Direct = ArrayCosts[Start, End];
            for (int T = 0; T < Count; T++)
            {
                if (ArrayCosts[Start, T] < Direct && ArrayCosts[End, T] < Direct)
                {
                    return true;
                }
            }
            return false;
        }

        bool CloseOverlappingSpans()
        {
            List<Span> ListUsed = new List<Span>();
            foreach (Span WaterSpan in ListSpans)
            {
                if (WaterSpan.Users > 0)
                {
                    ListUsed.Add(WaterSpan);
                }
            }
            ListUsed.Sort();
            ListSelectedCrossings.Clear();
            bool Conflict = false;
            foreach (Span WaterSpan in ListUsed)
            {
                foreach (RoadCrossing Selected in ListSelectedCrossings)
                {
                    if (Selected.Footprint.FootprintOverlaps(WaterSpan.Crossing.Footprint))
                    {
                        WaterSpan.Closed = true;
                        Conflict = true;
                        break;
                    }
                }
                if (!WaterSpan.Closed)
                {
                    ListSelectedCrossings.Add(WaterSpan.Crossing);
                }
            }
            return Conflict;
        }
    }
}
