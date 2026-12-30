using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class RoadTravel
    {
        public const float Nearby = 20f;

        public static NavArea Area(BuildingItem Piece)
        {
            if (Piece.Kind != BuildingKind.Floor)
            {
                return NavArea.Ground;
            }
        
            switch (Piece.Interaction)
            {
                case "Dirt Road":
                case RoadTile.FrontPathName:
                    return NavArea.DirtRoad;

                case "Ford":
                    return NavArea.ShallowWater;

                case "Gravel Road":
                    return NavArea.GravelRoad;

                case "Bridge":
                case "Paved Road":
                    return NavArea.PavedRoad;
            }
        
            return NavArea.Ground;
        }

        public static float Speed(NavArea Area)
        {
            switch (Area)
            {
                case NavArea.DirtRoad:
                    return 1.1f;

                case NavArea.GravelRoad:
                    return 1.2f;

                case NavArea.PavedRoad:
                    return 1.3f;
            }
            return 1f;
        }

        public static float Preference(PlayerCharacter Who)
        {
            if (Who.AI.ListPersonality.Count == 0)
            {
                return 0f;
            }
        
            float Total = 0f;
            foreach (Personality ActivePersonality in Who.AI.ListPersonality)
            {
                ActivePersonality.ValidateRoadPreference();
                Total += ActivePersonality.RoadPreference;
            }
        
            return Total / Who.AI.ListPersonality.Count;
        }

        public static float MovementMultiplier(PlayerCharacter Who)
        {
            if (Who == null)
            {
                return 1f;
            }
        
            if (Who.Movement.CurrentPose == Pose.MidAir || Who.Movement.CurrentPose == Pose.Climb)
            {
                return 1f;
            }
        
            MapInfo Chunk;

            if (Who.SharedMapContex != null)
            {
                Chunk = Who.SharedMapContex.CurrentMapInfo;
            }
            else
            {
                Chunk = null;
            }
            if (Chunk == null)
            {
                return 1f;
            }
        
            float Best = 1f;
            Who.Movement.ListRoadStructures.Clear();
            Who.Movement.ListRoadGroups.Clear();
            StructureWorld.Near(Chunk, Who.Position.X, Who.Position.Y, Who.Position.X, Who.Position.Y, Who.Movement.ListRoadStructures, Who.Movement.ListRoadGroups);
            Best = MovementInGroups(Who.Movement.ListRoadGroups, Who.Position, Best);
            foreach (MapInfo ActiveNeighbour in Chunk.DicNeighbourByName.Values)
            {
                if (ActiveNeighbour == null)
                {
                    continue;
                }
        
                Vector3 Local = ChunkOrigin.Rebase(Who.Position, Chunk, ActiveNeighbour);
                Best = MovementInLooseBuildings(ActiveNeighbour.LooseBuildings, Local, Best);
            }
        
            return Best;
        }

        static float MovementInLooseBuildings(IList<BuildingItem> Buildings, Vector3 Position, float Best)
        {
            foreach (BuildingItem ActivePiece in Buildings)
            {
                if (ActivePiece == null)
                {
                    continue;
                }
        
                NavArea Surface = Area(ActivePiece);
                if (Surface == NavArea.Ground)
                {
                    continue;
                }
        
                RoadPatch Patch = new RoadPatch
                { Box = ActivePiece.Body, Area = Surface };
                if (Patch.Contains(Position, 0f))
                {
                    Best = Math.Max(Best, Speed(Surface));
                }
            }
        
            return Best;
        }

        static float MovementInGroups(List<PieceGroup> Groups, Vector3 Position, float Best)
        {
            foreach (PieceGroup ActiveGroup in Groups)
            {
                Best = MovementInLooseBuildings(ActiveGroup.Buildings, Position - ActiveGroup.Shift, Best);
            }
            return Best;
        }

        public static bool IsNearby(MapInfo Chunk, Vector3 Position)
        {
            foreach (RoadPatch ActivePatch in Collect(Chunk, Position.X - Nearby, Position.Y - Nearby, Position.X + Nearby, Position.Y + Nearby))
            {
                if (ActivePatch.Contains(Position, Nearby))
                {
                    return true;
                }
            }
        
            if (Chunk != null)
            {
                foreach (MapInfo ActiveNeighbour in Chunk.DicNeighbourByName.Values)
                {
                    if (ActiveNeighbour == null)
                    {
                        continue;
                    }
        
                    Vector3 Local = ChunkOrigin.Rebase(Position, Chunk, ActiveNeighbour);
                    foreach (BuildingItem ActivePiece in ActiveNeighbour.LooseBuildings)
                    {
                        if (ActivePiece == null || Area(ActivePiece) == NavArea.Ground)
                        {
                            continue;
                        }
        
                        RoadPatch Patch = new RoadPatch
                        { Box = ActivePiece.Body, Area = Area(ActivePiece) };
                        if (Patch.Contains(Local, Nearby))
                        {
                            return true;
                        }
                    }
                }
            }
        
            return false;
        }

        internal static List<RoadPatch> Collect(MapInfo Chunk, float MinX, float MinY, float MaxX, float MaxY)
        {
            List<RoadPatch> ListFound = new List<RoadPatch>();
            if (Chunk == null)
            {
                return ListFound;
            }
        
            List<Structure> ListScratch = new List<Structure>();
            List<PieceGroup> ListGroups = new List<PieceGroup>();
            StructureWorld.Near(Chunk, MinX, MinY, MaxX, MaxY, ListScratch, ListGroups);
            foreach (PieceGroup ActiveGroup in ListGroups)
            {
                AddRoads(ActiveGroup.Buildings, ActiveGroup.Shift, ListFound);
            }
        
            return ListFound;
        }

        internal static void AddRoads(IList<BuildingItem> Buildings, Vector3 Shift, List<RoadPatch> ListRoad)
        {
            foreach (BuildingItem ActivePiece in Buildings)
            {
                if (ActivePiece == null)
                {
                    continue;
                }

                NavArea Surface = Area(ActivePiece);
                if (Surface == NavArea.Ground)
                {
                    continue;
                }

                BoxVolume Box = ActivePiece.Body;
                Box.Position += Shift;
                ListRoad.Add(new RoadPatch { Box = Box, Area = Surface });
            }
        }

        internal static List<BoxVolume> FordBeds(MapInfo Chunk)
        {
            List<BoxVolume> ListBeds = new List<BoxVolume>();
            if (Chunk.MapMapContainer == null || Chunk.Water == null || Chunk.Water.Count == 0)
            {
                return ListBeds;
            }
            foreach (RoadPatch Road in Collect(Chunk, 0f, 0f, Chunk.MapMapContainer.SpanX, Chunk.MapMapContainer.SpanY))
            {
                if (Road.Area == NavArea.ShallowWater)
                {
                    ListBeds.Add(Road.Box);
                }
            }
            foreach (MapInfo Neighbor in Chunk.DicNeighbourByName.Values)
            {
                if (Neighbor == null || Neighbor == Chunk)
                {
                    continue;
                }
                foreach (BuildingItem Piece in Neighbor.LooseBuildings)
                {
                    if (Piece.Interaction == "Ford")
                    {
                        BoxVolume Bed = Piece.Body;
                        Bed.Position = ChunkOrigin.Rebase(Bed.Position, Neighbor, Chunk);
                        ListBeds.Add(Bed);
                    }
                }
            }
            return ListBeds;
        }

        // Retain only the part of a submerged terrain triangle inside the surveyed ford.
        // Interpolating the cut vertices preserves the actual riverbed height and slope.
        internal static void AddFordBed(MapInfo Chunk, List<BoxVolume> ListBeds, NavSourceGeometry Geometry, Vector3 A, Vector3 B, Vector3 C)
        {
            if (ListBeds.Count == 0)
            {
                return;
            }
            Span<Vector3> Input = stackalloc Vector3[8];
            Span<Vector3> Output = stackalloc Vector3[8];
            foreach (BoxVolume Bed in ListBeds)
            {
                Vector3 Right = new Vector3(MathF.Cos(Bed.Angle), MathF.Sin(Bed.Angle), 0f);
                Vector3 Along = new Vector3(-Right.Y, Right.X, 0f);
                Input[0] = A;
                Input[1] = B;
                Input[2] = C;
                int Count = 3;
                for (int S = 0; S < 4 && Count >= 3; S++)
                {
                    Vector3 Axis = Right;
                    float Half = Bed.Width * .5f;
                    if (S >= 2)
                    {
                        Axis = Along;
                        Half = Bed.Length * .5f - RoadTile.DirtOverhang;
                    }
                    if ((S & 1) != 0)
                    {
                        Axis = -Axis;
                    }
                    int Written = 0;
                    Vector3 Previous = Input[Count - 1];
                    float PreviousGap = Half - Vector3.Dot(Previous - Bed.Position, Axis);
                    for (int V = 0; V < Count; V++)
                    {
                        Vector3 Vertex = Input[V];
                        float Gap = Half - Vector3.Dot(Vertex - Bed.Position, Axis);
                        if ((PreviousGap > 0f && Gap < 0f) || (Gap > 0f && PreviousGap < 0f))
                        {
                            Output[Written++] = Vector3.Lerp(Previous, Vertex, PreviousGap / (PreviousGap - Gap));
                        }
                        if (Gap >= 0f)
                        {
                            Output[Written++] = Vertex;
                        }
                        Previous = Vertex;
                        PreviousGap = Gap;
                    }
                    Output.Slice(0, Written).CopyTo(Input);
                    Count = Written;
                }
                for (int V = 0; V < Count; V++)
                {
                    Vector3 Vertex = Input[V];
                    float Surface = Ocean.Level;
                    foreach (WaterVolume Water in Chunk.Water)
                    {
                        if (Water.Footprint(Vertex.X, Vertex.Y, out float Level, out _))
                        {
                            Surface = Math.Max(Surface, Level);
                        }
                    }
                    if (Surface - Vertex.Z > RoadCrossing.MaximumFordDepth + .01f)
                    {
                        Count = 0;
                        break;
                    }
                }
                for (int V = 2; V < Count; V++)
                {
                    Geometry.Triangles.Add(new NavTriangle(Input[0], Input[V - 1], Input[V], NavArea.ShallowWater));
                }
            }
        }

        internal static void Mark(MapInfo Chunk, NavSourceGeometry Geometry)
        {
            if ((Chunk == null || Chunk.MapMapContainer == null))
            {
                return;
            }
        
            List<RoadPatch> ListRoads = Collect(Chunk, 0f, 0f, Chunk.MapMapContainer.SpanX, Chunk.MapMapContainer.SpanY);
            if (ListRoads.Count == 0)
            {
                return;
            }
        
            Dictionary<long, List<RoadPatch>> DicCells = new Dictionary<long, List<RoadPatch>>();
            foreach (RoadPatch ActivePatch in ListRoads)
            {
                float Radius = (ActivePatch.Box.Width + ActivePatch.Box.Length) * 0.5f;
                for (int X = Cell(ActivePatch.Box.Position.X - Radius); X <= Cell(ActivePatch.Box.Position.X + Radius); X++)
                {
                    for (int Y = Cell(ActivePatch.Box.Position.Y - Radius); Y <= Cell(ActivePatch.Box.Position.Y + Radius); Y++)
                    {
                        long Key = Pack(X, Y);
                        if (!DicCells.TryGetValue(Key, out List<RoadPatch> ListPatches))
                        {
                            ListPatches = new List<RoadPatch>();
                            DicCells.Add(Key, ListPatches);
                        }
        
                        ListPatches.Add(ActivePatch);
                    }
                }
            }
        
            for (int T = 0; T < Geometry.Triangles.Count; T++)
            {
                NavTriangle ActiveTriangle = Geometry.Triangles[T];
                if (ActiveTriangle.Area != NavArea.Ground && ActiveTriangle.Area != NavArea.Slope)
                {
                    continue;
                }
        
                Vector3 Center = (ActiveTriangle.A + ActiveTriangle.B + ActiveTriangle.C) / 3f;
                if (!DicCells.TryGetValue(Pack(Cell(Center.X), Cell(Center.Y)), out List<RoadPatch> ListPatches))
                {
                    continue;
                }
        
                NavArea FastestArea = ActiveTriangle.Area;
                foreach (RoadPatch ActivePatch in ListPatches)
                {
                    if (ActivePatch.Contains(Center, 0f) && Speed(ActivePatch.Area) > Speed(FastestArea))
                    {
                        FastestArea = ActivePatch.Area;
                    }
                }

                // The triangle itself can be a part of another reading of the same land.
                if (FastestArea != ActiveTriangle.Area)
                {
                    Geometry.Triangles[T] = new NavTriangle(ActiveTriangle.A, ActiveTriangle.B, ActiveTriangle.C, FastestArea);
                }
            }
        }

        internal static List<PathSegment> Choose(List<PathSegment> Direct, Vector3 Start, Vector3 Goal, float Preference, List<RoadPatch> Roads, Func<Vector3, Vector3, List<PathSegment>> Query)
        {
            if (Direct.Count == 0)
            {
                return Direct;
            }
        
            List<RoadPatch> ListEntries = Roads.FindAll(ActivePatch => ActivePatch.Contains(Start, Nearby));
            if (ListEntries.Count == 0)
            {
                return Direct;
            }
        
            Roads.Sort((A, B) => Vector3.DistanceSquared(A.PointNear(Goal), Goal).CompareTo(Vector3.DistanceSquared(B.PointNear(Goal), Goal)));
            ListEntries.Sort((A, B) => Vector3.DistanceSquared(A.PointNear(Start), Start).CompareTo(Vector3.DistanceSquared(B.PointNear(Start), Start)));
            List<PathSegment> ListBest = Direct;
            float BestCost = Cost(Direct, Preference);
            for (int E = 0; E < Math.Min(4, ListEntries.Count); E++)
            {
                Vector3 Entry = ListEntries[E].PointNear(Start);
                if (GetLeastCost(Start, Entry, Preference) + GetLeastCost(Entry, Goal, Preference) >= BestCost)
                {
                    continue;
                }

                List<PathSegment> ListApproach = Query(Start, Entry);
                if (ListApproach.Count == 0)
                {
                    continue;
                }
        
                for (int R = 0; R < Math.Min(4, Roads.Count); R++)
                {
                    Vector3 Exit = Roads[R].PointNear(Goal);
                    if (Cost(ListApproach, Preference) + GetLeastCost(Entry, Exit, Preference) + GetLeastCost(Exit, Goal, Preference) >= BestCost)
                    {
                        continue;
                    }

                    List<PathSegment> ListAlong = Query(Entry, Exit);
                    List<PathSegment> ListDepart = Query(Exit, Goal);
                    if (ListAlong.Count == 0 || ListDepart.Count == 0)
                    {
                        continue;
                    }
        
                    float CandidateCost = Cost(ListApproach, Preference) + Cost(ListAlong, Preference) + Cost(ListDepart, Preference);
                    if (CandidateCost >= BestCost - 0.01f)
                    {
                        continue;
                    }
        
                    BestCost = CandidateCost;
                    ListBest = new List<PathSegment>(ListApproach);
                    ListBest.AddRange(ListAlong);
                    ListBest.AddRange(ListDepart);
                }
            }
        
            return ListBest;
        }

        // What a route between two points can cost at the least: a straight line on the best road. A search that can't do better than the route already found is left out.
        static float GetLeastCost(Vector3 From, Vector3 To, float Preference)
        {
            // A route can start and end a little beside the points it was asked for.
            const float LooseEnds = 40f;
            float BestRate = Math.Max(1f, Speed(NavArea.PavedRoad) * (float)Math.Pow(2d, Preference));
            float Distance = Vector2.Distance(new Vector2(From.X, From.Y), new Vector2(To.X, To.Y));

            return Math.Max(0f, Distance - LooseEnds) / BestRate;
        }

        static float Cost(List<PathSegment> Path, float Preference)
        {
            float Total = 0f;
            foreach (PathSegment ActiveSegment in Path)
            {
                float Rate = Speed(ActiveSegment.Surface);
                if (Rate > 1f)
                {
                    Rate *= (float)Math.Pow(2d, Preference);
                }
        
                for (int P = 1; P < ActiveSegment.Polyline.Count; P++)
                {
                    Total += Vector3.Distance(ActiveSegment.Polyline[P - 1], ActiveSegment.Polyline[P]) / Rate;
                }
            }
        
            return Total;
        }

        static int Cell(float Position)
        {
            return (int)Math.Floor(Position / 32f);
        }
        static long Pack(int X, int Y)
        {
            return ((long)X << 32) | (uint)Y;
        }

        internal struct RoadPatch
        {
            public BoxVolume Box;
            public NavArea Area;

            public Vector3 PointNear(Vector3 Point)
            {
                Box.MapToLocal(Point.X, Point.Y, out float Along, out float Across);
                float HalfW = Math.Max(0f, Box.Width * 0.5f - NavMeshLimits.AgentRadius - 2f);
                float HalfL = Math.Max(0f, Box.Length * 0.5f - NavMeshLimits.AgentRadius - 2f);
                Along = MathHelper.Clamp(Along, -HalfW, HalfW);
                Across = MathHelper.Clamp(Across, -HalfL, HalfL);
                float C = (float)Math.Cos(Box.Angle);
                float S = (float)Math.Sin(Box.Angle);
                return Box.Position + new Vector3(Along * C - Across * S, Along * S + Across * C, 0f);
            }

            public bool Contains(Vector3 Point, float Margin)
            {
                if (Point.Z < Box.Position.Z - 4f || Point.Z > Box.Position.Z + Box.Height + 4f)
                {
                    return false;
                }
            
                Box.MapToLocal(Point.X, Point.Y, out float Along, out float Across);
                float DX = Math.Max(0f, Math.Abs(Along) - Box.Width * 0.5f);
                float DY = Math.Max(0f, Math.Abs(Across) - Box.Length * 0.5f);
                return DX * DX + DY * DY <= Margin * Margin;
            }
        }
    }
}
