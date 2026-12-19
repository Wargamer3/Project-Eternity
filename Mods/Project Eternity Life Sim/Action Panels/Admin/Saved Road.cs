using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Relate a saved centerline to the physical road pieces, including tiles straddling a fork.
    internal sealed class SavedRoad
    {
        internal sealed class Strip
        {
            internal readonly BuildingItem Tile;
            internal readonly MapInfo Chunk;
            internal readonly Structure House;
            internal readonly Vector2 Start;
            internal readonly Vector2 Direction;
            internal readonly float Length;
            internal float From;
            internal float To;
            internal bool Shared;
            internal bool Support;

            internal Strip(BuildingItem Tile, MapInfo Chunk, Vector2 Origin)
            {
                this.Tile = Tile;
                this.Chunk = Chunk;
                House = Tile.Structure;
                Length = Tile.Length - RoadTile.DirtOverhang * 2f;
                if (Tile.Interaction == "Paved Road")
                {
                    Length = Tile.Length - 2f;
                }
                if (Tile.Interaction == "Bridge")
                {
                    Length = Tile.Length - 4f;
                }
                Direction = new Vector2(-MathF.Sin(Tile.Angle), MathF.Cos(Tile.Angle));
                Start = Origin + new Vector2(Tile.Position.X, Tile.Position.Y) - Direction * (Length * .5f);
                From = Length;
            }

            internal bool Overlap(Vector2 A, Vector2 B, out Vector2 Range)
            {
                Range = Vector2.Zero;
                Vector2 End = Start + Direction * Length;
                Vector2 Along = Vector2.Normalize(B - A);
                Vector2 Across = new Vector2(-Along.Y, Along.X);
                if (MathF.Abs(Vector2.Dot(Across, Start - A)) > .12f || MathF.Abs(Vector2.Dot(Across, End - A)) > .12f || MathF.Abs(Vector2.Dot(Along, Direction)) < .999f)
                {
                    return false;
                }
                float First = Vector2.Dot(A - Start, Direction);
                float Last = Vector2.Dot(B - Start, Direction);
                float Low = Math.Max(0f, Math.Min(First, Last));
                float High = Math.Min(Length, Math.Max(First, Last));
                if (High - Low < .025f)
                {
                    return false;
                }
                From = Math.Min(From, Low);
                To = Math.Max(To, High);
                float Entry = Vector2.Dot(Start + Direction * Low - A, Along);
                float Exit = Vector2.Dot(Start + Direction * High - A, Along);
                Range = new Vector2(Math.Min(Entry, Exit), Math.Max(Entry, Exit));
                return true;
            }
        }

        internal readonly Vector2[] Line;
        internal readonly Vector2[] Source;
        internal readonly int First;
        internal readonly int Last;
        internal RoadCrossing.CrossingKinds Crossing;
        internal readonly Vector2[][] Network;
        internal readonly List<Strip> ListStrips;
        internal readonly bool Standalone;
        internal bool Complete;
        internal bool Paved;

        SavedRoad(Vector2[] Source, int First, int Last, bool Standalone)
        {
            this.Source = Source;
            this.First = First;
            this.Last = Last;
            Line = Source;
            if (First != 0 || Last + 1 != Source.Length)
            {
                Line = new Vector2[Last - First + 1];
                Array.Copy(Source, First, Line, 0, Line.Length);
            }
            this.Standalone = Standalone;
            Network = RoadRibbon.Routes;
            ListStrips = new List<Strip>();
        }

        static bool Surface(BuildingItem Tile)
        {
            if (Tile.Interaction == "Bridge" || Tile.Interaction == "Ford")
            {
                return true;
            }
            return RoadTile.IsTile(Tile) && (Tile.Interaction == "Paved Road" || Tile.Interaction == "Dirt Road");
        }

        static List<Strip> StripsNear(Vector2 A, Vector2 B, Dictionary<Point, List<Strip>> DicCells)
        {
            float Size = WorldStream.Slot.ChunkSize;
            int Steps = Math.Max(1, Convert.ToInt32(MathF.Ceiling(Vector2.Distance(A, B) / (Size * .5f))));
            HashSet<Point> Cells = new HashSet<Point>();
            HashSet<BuildingItem> Tiles = new HashSet<BuildingItem>();
            List<Strip> ListNearby = new List<Strip>();
            for (int S = 0; S <= Steps; S++)
            {
                Vector2 At = Vector2.Lerp(A, B, S / Convert.ToSingle(Steps));
                int CX = Convert.ToInt32(MathF.Floor(At.X / Size));
                int CZ = Convert.ToInt32(MathF.Floor(At.Y / Size));
                for (int Z = CZ - 1; Z <= CZ + 1; Z++)
                {
                    for (int X = CX - 1; X <= CX + 1; X++)
                    {
                        Point Cell = new Point(X, Z);
                        if (!WorldStream.Slot.Holds(X, Z) || !Cells.Add(Cell))
                        {
                            continue;
                        }
                        if (!DicCells.TryGetValue(Cell, out List<Strip> ListLocal))
                        {
                            ListLocal = new List<Strip>();
                            DicCells.Add(Cell, ListLocal);
                            MapInfo Chunk = WorldStream.ChunkAt(X, Z, true);
                            if (Chunk != null)
                            {
                                Vector2 Origin = StructureWorld.OriginOf(Chunk);
                                foreach (BuildingItem Tile in Chunk.LooseBuildings)
                                {
                                    if (Surface(Tile))
                                    {
                                        ListLocal.Add(new Strip(Tile, Chunk, Origin));
                                    }
                                }
                                List<Structure> ListHouses = new List<Structure>();
                                WorldStream.Structures.Overlapping(Origin.X, Origin.Y, Origin.X + Size, Origin.Y + Size, ListHouses);
                                foreach (Structure House in ListHouses)
                                {
                                    if (House.Lot != null || !House.StorageChunkX.HasValue)
                                    {
                                        continue;
                                    }
                                    foreach (BuildingItem Tile in House.Buildings)
                                    {
                                        if (Surface(Tile))
                                        {
                                            MapInfo Storage = WorldStream.ChunkAt(House.StorageChunkX.Value, House.StorageChunkZ.Value, true);
                                            ListLocal.Add(new Strip(Tile, Storage, House.Origin));
                                        }
                                    }
                                }
                            }
                        }
                        foreach (Strip RoadStrip in ListLocal)
                        {
                            if (Tiles.Add(RoadStrip.Tile))
                            {
                                ListNearby.Add(RoadStrip);
                            }
                        }
                    }
                }
            }
            return ListNearby;
        }

        internal static SavedRoad Pick(Vector2 Site)
        {
            Vector2[] ClosestLine = null;
            int Leg = 1;
            float Best = RoadTile.PavedWidth * RoadTile.PavedWidth * .25f;
            foreach (Vector2[] Line in RoadRibbon.Routes)
            {
                for (int P = 1; P < Line.Length; P++)
                {
                    float Distance = Vector2.DistanceSquared(Site, RoadEdit.Closest(Line[P - 1], Line[P], Site));
                    if (Distance < Best)
                    {
                        Best = Distance;
                        ClosestLine = Line;
                        Leg = P;
                    }
                }
            }
            Dictionary<Point, List<Strip>> DicCells = new Dictionary<Point, List<Strip>>();
            Strip ClosestStrip = null;
            foreach (Strip RoadStrip in StripsNear(Site, Site, DicCells))
            {
                Vector2 End = RoadStrip.Start + RoadStrip.Direction * RoadStrip.Length;
                float Distance = Vector2.DistanceSquared(Site, RoadEdit.Closest(RoadStrip.Start, End, Site));
                if (Distance > RoadStrip.Tile.Width * RoadStrip.Tile.Width * .25f || Distance + .02f >= Best)
                {
                    continue;
                }
                ClosestStrip = RoadStrip;
                Best = Distance;
            }
            if (ClosestStrip != null && ClosestStrip.Tile.Interaction != "Bridge" && ClosestStrip.Tile.Interaction != "Ford")
            {
                Vector2[] Span = { ClosestStrip.Start, ClosestStrip.Start + ClosestStrip.Direction * ClosestStrip.Length };
                SavedRoad Single = new SavedRoad(Span, 0, 1, true);
                Single.ListStrips.Add(ClosestStrip);
                ClosestStrip.From = 0f;
                ClosestStrip.To = ClosestStrip.Length;
                Single.Paved = ClosestStrip.Tile.Interaction == "Paved Road";
                Single.Complete = true;
                return Single;
            }
            if (ClosestLine == null)
            {
                return null;
            }
            RoadCrossing.CrossingKinds Kind = KindOfLeg(ClosestLine, Leg, DicCells);
            int First = Leg - 1;
            int Last = Leg;
            while (First > 0 && KindOfLeg(ClosestLine, First, DicCells) == Kind)
            {
                First--;
            }
            while (Last + 1 < ClosestLine.Length && KindOfLeg(ClosestLine, Last + 1, DicCells) == Kind)
            {
                Last++;
            }
            SavedRoad Selection = new SavedRoad(ClosestLine, First, Last, false);
            Selection.Crossing = Kind;
            Dictionary<BuildingItem, Strip> DicStrips = new Dictionary<BuildingItem, Strip>();
            Selection.Complete = true;
            for (int P = First + 1; P <= Last; P++)
            {
                Vector2 A = ClosestLine[P - 1];
                Vector2 B = ClosestLine[P];
                List<Vector2> ListCoverage = new List<Vector2>();
                foreach (Strip Nearby in StripsNear(A, B, DicCells))
                {
                    if (KindOf(Nearby.Tile) != Kind)
                    {
                        continue;
                    }
                    if (!DicStrips.TryGetValue(Nearby.Tile, out Strip RoadStrip))
                    {
                        RoadStrip = Nearby;
                    }
                    if (RoadStrip.Overlap(A, B, out Vector2 Range))
                    {
                        ListCoverage.Add(Range);
                        if (DicStrips.TryAdd(RoadStrip.Tile, RoadStrip))
                        {
                            Selection.ListStrips.Add(RoadStrip);
                        }
                    }
                }
                ListCoverage.Sort(CompareStart);
                float Covered = 0f;
                foreach (Vector2 Range in ListCoverage)
                {
                    if (Range.X > Covered + .2f)
                    {
                        break;
                    }
                    Covered = Math.Max(Covered, Range.Y);
                }
                if (Covered + .2f < Vector2.Distance(A, B))
                {
                    Selection.Complete = false;
                }
            }
            if (Kind == RoadCrossing.CrossingKinds.Automatic)
            {
                Selection.KeepSharedSurface();
            }
            if (Selection.ListStrips.Count > 0)
            {
                Selection.Paved = Selection.Nearest(Site).Tile.Interaction == "Paved Road";
            }
            if (Kind == RoadCrossing.CrossingKinds.Bridge)
            {
                Selection.IncludeSupports();
            }
            return Selection;
        }

        static RoadCrossing.CrossingKinds KindOf(BuildingItem Tile)
        {
            if (Tile.Interaction == "Bridge")
            {
                return RoadCrossing.CrossingKinds.Bridge;
            }
            if (Tile.Interaction == "Ford")
            {
                return RoadCrossing.CrossingKinds.Ford;
            }
            return RoadCrossing.CrossingKinds.Automatic;
        }

        static RoadCrossing.CrossingKinds KindOfLeg(Vector2[] Line, int Leg, Dictionary<Point, List<Strip>> DicCells)
        {
            Vector2 A = Line[Leg - 1];
            Vector2 B = Line[Leg];
            Vector2 Mid = (A + B) * .5f;
            foreach (Strip RoadStrip in StripsNear(Mid, Mid, DicCells))
            {
                RoadCrossing.CrossingKinds Kind = KindOf(RoadStrip.Tile);
                if (Kind == RoadCrossing.CrossingKinds.Automatic)
                {
                    continue;
                }
                Vector2 End = RoadStrip.Start + RoadStrip.Direction * RoadStrip.Length;
                if (Vector2.DistanceSquared(Mid, RoadEdit.Closest(RoadStrip.Start, End, Mid)) < .04f && MathF.Abs(Vector2.Dot(Vector2.Normalize(B - A), RoadStrip.Direction)) > .999f)
                {
                    return Kind;
                }
            }
            return RoadCrossing.CrossingKinds.Automatic;
        }

        void IncludeSupports()
        {
            List<Strip> ListSupports = new List<Strip>();
            foreach (Strip Deck in ListStrips)
            {
                if (Deck.Shared)
                {
                    continue;
                }
                List<BuildingItem> ListBuildings = Deck.Chunk.LooseBuildings;
                Vector2 Origin = StructureWorld.OriginOf(Deck.Chunk);
                if (Deck.House != null)
                {
                    ListBuildings = Deck.House.Buildings;
                    Origin = Deck.House.Origin;
                }
                foreach (BuildingItem Piece in ListBuildings)
                {
                    if (Piece.Model == VillageDock.Support && Piece.Position.X == Deck.Tile.Position.X && Piece.Position.Y == Deck.Tile.Position.Y && Piece.Angle == Deck.Tile.Angle)
                    {
                        Strip Support = new Strip(Piece, Deck.Chunk, Origin);
                        Support.Support = true;
                        ListSupports.Add(Support);
                        break;
                    }
                }
            }
            ListStrips.AddRange(ListSupports);
        }

        internal bool Contains(BuildingItem Tile)
        {
            foreach (Strip RoadStrip in ListStrips)
            {
                if (RoadStrip.Tile == Tile)
                {
                    return true;
                }
            }
            return false;
        }

        internal bool Connected(bool AtStart)
        {
            Vector2 Bank = Line[Line.Length - 1];
            if (AtStart)
            {
                if (First > 0)
                {
                    return true;
                }
                Bank = Line[0];
            }
            else if (Last + 1 < Source.Length)
            {
                return true;
            }
            foreach (Vector2[] Neighbor in Network)
            {
                if (Neighbor != Source && Neighbor.Length >= 2 && (Neighbor[0] == Bank || Neighbor[Neighbor.Length - 1] == Bank))
                {
                    return true;
                }
            }
            return false;
        }

        void KeepSharedSurface()
        {
            if (ListStrips.Count == 0)
            {
                return;
            }
            Vector2 Low = Line[0];
            Vector2 High = Line[0];
            foreach (Vector2 Point in Line)
            {
                Low = Vector2.Min(Low, Point);
                High = Vector2.Max(High, Point);
            }
            List<Vector2> ListNearbyEnds = new List<Vector2>();
            foreach (Vector2[] Neighbor in Network)
            {
                if (Neighbor == Source)
                {
                    continue;
                }
                for (int P = 1; P < Neighbor.Length; P++)
                {
                    Vector2 A = Neighbor[P - 1];
                    Vector2 B = Neighbor[P];
                    Vector2 First = Vector2.Min(A, B);
                    Vector2 Last = Vector2.Max(A, B);
                    if (Last.X + .12f >= Low.X && Last.Y + .12f >= Low.Y && First.X <= High.X + .12f && First.Y <= High.Y + .12f)
                    {
                        ListNearbyEnds.Add(A);
                        ListNearbyEnds.Add(B);
                    }
                }
            }
            HashSet<Structure> BranchHouses = new HashSet<Structure>();
            foreach (Strip RoadStrip in ListStrips)
            {
                // Generated roads and a hand-drawn branch can occupy the same ground at a junction.
                // Keep the through-road tile if the edited branch shares that part of its centerline.
                Vector2 Start = RoadStrip.Start + RoadStrip.Direction * RoadStrip.From;
                Vector2 End = RoadStrip.Start + RoadStrip.Direction * RoadStrip.To;
                List<Vector2> ListCoverage = new List<Vector2>();
                for (int P = 1; P < ListNearbyEnds.Count; P += 2)
                {
                    Vector2 A = ListNearbyEnds[P - 1];
                    Vector2 B = ListNearbyEnds[P];
                    Vector2 Along = B - A;
                    if (Along.LengthSquared() <= .0001f)
                    {
                        continue;
                    }
                    Along.Normalize();
                    Vector2 Across = new Vector2(-Along.Y, Along.X);
                    if (MathF.Abs(Vector2.Dot(Across, Start - A)) > .12f || MathF.Abs(Vector2.Dot(Across, End - A)) > .12f || MathF.Abs(Vector2.Dot(Along, RoadStrip.Direction)) < .999f)
                    {
                        continue;
                    }
                    float First = Vector2.Dot(A - Start, RoadStrip.Direction);
                    float Last = Vector2.Dot(B - Start, RoadStrip.Direction);
                    ListCoverage.Add(new Vector2(Math.Min(First, Last), Math.Max(First, Last)));
                }
                ListCoverage.Sort(CompareStart);
                float Covered = 0f;
                foreach (Vector2 Range in ListCoverage)
                {
                    if (Range.X > Covered + .12f)
                    {
                        break;
                    }
                    Covered = Math.Max(Covered, Range.Y);
                }
                RoadStrip.Shared = Covered >= RoadStrip.To - RoadStrip.From - .025f;
                if (!RoadStrip.Shared && RoadStrip.House != null)
                {
                    BranchHouses.Add(RoadStrip.House);
                }
            }
            foreach (Strip RoadStrip in ListStrips)
            {
                // A separate editor stroke owns its overlay, even where it follows the through road.
                if (!RoadStrip.Shared || !BranchHouses.Contains(RoadStrip.House))
                {
                    continue;
                }
                RoadStrip.Shared = false;
            }
        }

        static int CompareStart(Vector2 First, Vector2 Second)
        {
            return First.X.CompareTo(Second.X);
        }

        internal Strip Nearest(Vector2 At)
        {
            Strip NearestStrip = null;
            float Best = float.MaxValue;
            foreach (Strip RoadStrip in ListStrips)
            {
                if (RoadStrip.Support)
                {
                    continue;
                }
                Vector2 First = RoadStrip.Start + RoadStrip.Direction * RoadStrip.From;
                Vector2 Last = RoadStrip.Start + RoadStrip.Direction * RoadStrip.To;
                float Distance = Vector2.DistanceSquared(At, RoadEdit.Closest(First, Last, At));
                if (Distance < Best)
                {
                    Best = Distance;
                    NearestStrip = RoadStrip;
                }
            }
            return NearestStrip;
        }
    }
}
