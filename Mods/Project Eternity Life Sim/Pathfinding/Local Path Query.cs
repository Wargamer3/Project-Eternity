using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using DotRecast.Core.Numerics;
using DotRecast.Detour;
using DotRecast.Recast;
using DotRecast.Recast.Geom;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Coarse route kept for a long walk. The detailed mesh covers one window and is rebuilt as the walker arrives.
    /// </summary>
    public sealed class WideTrail
    {
        public List<Vector3> Route;
        public Vector3 Goal;
        public int Covered = -1;
        public MapInfo Home;
        public IList<MapInfo> Chunks;
        public TraversalCapabilities Body;
        public RouteStyle Style;
        public bool PreferOptionalLinks;
        public float? Preference;
        public List<NavCut> Cuts;
        public List<NavOffMeshLink> Links;
        // Walkable surfaces added for this route, as a bridge a spell laid down.
        public List<NavTriangle> Surfaces;
        public bool Holding;
        public Vector3 HoldAt;

        public bool Waiting(Vector3 Here)
        {
            if (!Holding)
            {
                return false;
            }

            float DX = Here.X - HoldAt.X;
            float DY = Here.Y - HoldAt.Y;
            return DX * DX + DY * DY < 64f * 64f;
        }

        public void Hold(Vector3 Here)
        {
            Holding = true;
            HoldAt = Here;
        }

        public void Rebase(MapInfo From, MapInfo To)
        {
            if (Route != null)
            {
                for (int R = 0; R < Route.Count; R++)
                {
                    Route[R] = ChunkOrigin.Rebase(Route[R], From, To);
                }
            }

            Goal = ChunkOrigin.Rebase(Goal, From, To);
            HoldAt = ChunkOrigin.Rebase(HoldAt, From, To);
            if (Cuts != null)
            {
                for (int C = 0; C < Cuts.Count; C++)
                {
                    Cuts[C].Center = ChunkOrigin.Rebase(Cuts[C].Center, From, To);
                }
            }

            if (Links != null)
            {
                for (int L = 0; L < Links.Count; L++)
                {
                    Links[L].Start = ChunkOrigin.Rebase(Links[L].Start, From, To);
                    Links[L].End = ChunkOrigin.Rebase(Links[L].End, From, To);
                }
            }

            Home = To;
        }
    }

    public static class LocalPathQuery
    {
        const float NearSolids = 16f;
        const float AcrossReach = 48f;
        const int BakeCells = 128;
        const int MeshCacheCapacity = 8;
        static readonly object MeshCacheLock;
        static readonly List<CachedMesh> MeshCache;
        internal static long MeshBuildCount { get; private set; }

        sealed class CachedMesh
        {
            public readonly NavSourceGeometry Source;
            public readonly ChunkNavMesh Mesh;
            public readonly int Hash;
            public readonly float BlockerRadius;

            public CachedMesh(NavSourceGeometry Source, int Hash, float BlockerRadius)
            {
                this.Source = new NavSourceGeometry();
                foreach (NavTriangle ActiveTriangle in Source.Triangles)
                {
                    this.Source.Triangles.Add(new NavTriangle(ActiveTriangle.A, ActiveTriangle.B, ActiveTriangle.C, ActiveTriangle.Area));
                }

                foreach (NavOffMeshLink ActiveLink in Source.Links)
                {
                    this.Source.Links.Add(new NavOffMeshLink(ActiveLink.Kind, ActiveLink.Start, ActiveLink.End));
                }

                this.Source.Blockers.AddRange(Source.Blockers);
                this.Source.Trunks.AddRange(Source.Trunks);
                this.BlockerRadius = BlockerRadius;
                this.Mesh = ChunkNavMesh.Bake(this.Source, BlockerRadius);
                this.Hash = Hash;
            }
        }

        static LocalPathQuery()
        {
            MeshCacheLock = new object();
            MeshCache = new List<CachedMesh>();
        }


        static int GeometryHash(NavSourceGeometry Source)
        {
            HashCode Hash = new HashCode();
            foreach (NavTriangle ActiveTriangle in Source.Triangles)
            {
                Hash.Add(ActiveTriangle.A);
                Hash.Add(ActiveTriangle.B);
                Hash.Add(ActiveTriangle.C);
                Hash.Add(ActiveTriangle.Area);
            }

            foreach (NavOffMeshLink ActiveLink in Source.Links)
            {
                Hash.Add(ActiveLink.Kind);
                Hash.Add(ActiveLink.Start);
                Hash.Add(ActiveLink.End);
            }

            foreach (BoxVolume ActiveBlocker in Source.Blockers)
            {
                Hash.Add(ActiveBlocker.Position);
                Hash.Add(ActiveBlocker.Width);
                Hash.Add(ActiveBlocker.Height);
                Hash.Add(ActiveBlocker.Length);
                Hash.Add(ActiveBlocker.Angle);
                Hash.Add(ActiveBlocker.Floor);
            }

            foreach (TreeTrunk Trunk in Source.Trunks)
            {
                Hash.Add(Trunk.Collider);
                Hash.Add(Trunk.Position);
                Hash.Add(Trunk.Scale);
            }

            return Hash.ToHashCode();
        }

        static bool SameGeometry(NavSourceGeometry First, NavSourceGeometry Second)
        {
            if (First.Triangles.Count != Second.Triangles.Count || First.Links.Count != Second.Links.Count || First.Blockers.Count != Second.Blockers.Count
                || First.Trunks.Count != Second.Trunks.Count)
            {
                return false;
            }

            for (int T = 0; T < First.Triangles.Count; T++)
            {
                NavTriangle A = First.Triangles[T];
                NavTriangle B = Second.Triangles[T];
                if (A.A != B.A || A.B != B.B || A.C != B.C || A.Area != B.Area)
                {
                    return false;
                }
            }

            for (int L = 0; L < First.Links.Count; L++)
            {
                NavOffMeshLink A = First.Links[L];
                NavOffMeshLink B = Second.Links[L];
                if (A.Kind != B.Kind || A.Start != B.Start || A.End != B.End)
                {
                    return false;
                }
            }

            for (int I = 0; I < First.Blockers.Count; I++)
            {
                BoxVolume A = First.Blockers[I];
                BoxVolume B = Second.Blockers[I];
                if (A.Position != B.Position || A.Width != B.Width || A.Height != B.Height || A.Length != B.Length || A.Angle != B.Angle || A.Floor != B.Floor)
                {
                    return false;
                }
            }

            for (int T = 0; T < First.Trunks.Count; T++)
            {
                TreeTrunk A = First.Trunks[T];
                TreeTrunk B = Second.Trunks[T];
                if (A.Collider != B.Collider || A.Position != B.Position || A.Scale != B.Scale)
                {
                    return false;
                }
            }

            return true;
        }

        public static List<PathSegment> Find(LifeSimMap Chunk, Vector3 Start, Vector3 Goal, TraversalCapabilities Body, RouteStyle Style, bool PreferOptionalLinks = false, IList<NavCut> Cuts = null,
            IList<NavOffMeshLink> ExtraLinks = null, IList<FurnitureItem> Furniture = null, IList<BuildingItem> Buildings = null, PlacedPiece Ignore = null, float RoadPreference = 0f, FurnitureItem OpeningDoor = null,
            IList<NavTriangle> ExtraSurfaces = null)
        {
            FurnitureItem OmittedObstacle = null;
            if (Body != null)
            {
                OmittedObstacle = Body.OmittedObstacle;
            }
            MapInfo PieceChunk;

            if (Chunk.Chunk != null)
            {
                PieceChunk = Chunk.Chunk;
            }
            else
            {
                PieceChunk = Chunk.StandaloneInfo;
            }
            NavSourceGeometry Source = null;
            if (Chunk.Chunk != null && Chunk.Chunk.Heights != null)
            {
                Source = FromHeights(Chunk.Chunk);
            }

            if (Source == null || Source.Triangles.Count == 0)
            {
                Source = GridNavGeometry.Build(Chunk);
                if (Source.Triangles.Count == 0)
                {
                    Source = GridNavGeometry.Build(Chunk, true);
                }
                List<Structure> ListStructures = new List<Structure>();
                List<PieceGroup> ListGroups = new List<PieceGroup>();
                StructureWorld.Near(PieceChunk, 0f, 0f, Chunk.MapSize.X * Chunk.TileSize.X, Chunk.MapSize.Y * Chunk.TileSize.Y, ListStructures, ListGroups);
                AddStairAndLadderSurfaces(PieceChunk, Source, ListGroups);
            }

            RoadTravel.Mark(PieceChunk, Source);
            IList<FurnitureItem> ListFurniture2 = Furniture;

            IList<FurnitureItem> ListFurnitureOrDefault;

            if (ListFurniture2 != null)
            {
                ListFurnitureOrDefault = ListFurniture2;
            }
            else
            {
                ListFurnitureOrDefault = Chunk.Furniture;
            }

            IList<BuildingItem> ListBuildings2 = Buildings;

            IList<BuildingItem> ListBuildingsOrDefault;

            if (ListBuildings2 != null)
            {
                ListBuildingsOrDefault = ListBuildings2;
            }
            else
            {
                ListBuildingsOrDefault = Chunk.Buildings;
            }

            NavSourceGeometry Open = WithoutSolids(Source, ListFurnitureOrDefault, ListBuildingsOrDefault, Ignore, OmittedObstacle);
            StructureWorld.StructureSolidsAround(PieceChunk, NearSolids, Open.Blockers, Ignore, OmittedObstacle);
            BuiltDoor.AddSwungSolid(OpeningDoor, PieceChunk, Open.Blockers);
            ForestScatter.Collect(PieceChunk, Open.Blockers, Open.Trunks);

            bool NearRoad = RoadTravel.IsNearby(PieceChunk, Start);
            float? SelectedRoadPreference;

            if (NearRoad)
            {
                SelectedRoadPreference = RoadPreference;
            }
            else
            {
                SelectedRoadPreference = (float? )null;
            }

            NavSourceGeometry SelectedNavSourceGeometryBeforeSelection = WithLocalChanges(Open, Cuts, ExtraLinks, ExtraSurfaces);

            float? SelectedRoadPreferenceBeforeSelection = SelectedRoadPreference;

            List<RoadTravel.RoadPatch> ListSelectedRoads;

            if (NearRoad)
            {
                ListSelectedRoads = RoadTravel.Collect(PieceChunk, 0f, 0f, Chunk.MapSize.X * Chunk.TileSize.X, Chunk.MapSize.Y * Chunk.TileSize.Y);
            }
            else
            {
                ListSelectedRoads = null;
            }

            return FindWithRoads(SelectedNavSourceGeometryBeforeSelection, Start, Goal, Body, Style, PreferOptionalLinks, SelectedRoadPreferenceBeforeSelection, ListSelectedRoads);
        }

        public static List<PathSegment> Find(MapInfo Chunk, Vector3 Start, Vector3 Goal, TraversalCapabilities Body, RouteStyle Style, bool PreferOptionalLinks = false, IList<NavCut> Cuts = null,
            IList<NavOffMeshLink> ExtraLinks = null, IList<FurnitureItem> Furniture = null, IList<BuildingItem> Buildings = null, PlacedPiece Ignore = null, IList<MapInfo> RouteChunks = null,
            float RoadPreference = 0f, FurnitureItem OpeningDoor = null, IList<NavTriangle> ExtraSurfaces = null)
        {
            if (Chunk != null && Chunk.Kind == GroundKind.Grid && Chunk.MapMapContainer != null && Chunk.MapMapContainer.ActiveMap is LifeSimMap Grid)
            {
                return Find(Grid, Start, Goal, Body, Style, PreferOptionalLinks, Cuts, ExtraLinks, Furniture, Buildings, Ignore, RoadPreference, OpeningDoor, ExtraSurfaces);
            }
        
        
            FurnitureItem OmittedObstacle = null;
            if (Body != null)
            {
                OmittedObstacle = Body.OmittedObstacle;
            }
            NavSourceGeometry Source = FromHeights(Chunk);
            if (Source == null || Source.Triangles.Count == 0)
            {
                return new List<PathSegment>();
            }
        
        
            RoadTravel.Mark(Chunk, Source);
            bool NearRoad = RoadTravel.IsNearby(Chunk, Start);
            NavSourceGeometry Open = new NavSourceGeometry();
            Open.Triangles.AddRange(Source.Triangles);
            Open.Links.AddRange(Source.Links);
            Open.Blockers.AddRange(Source.Blockers);
            Open.Trunks.AddRange(Source.Trunks);
            float MinX = Math.Min(Start.X, Goal.X) - AcrossReach;
            float MinY = Math.Min(Start.Y, Goal.Y) - AcrossReach;
            float MaxX = Math.Max(Start.X, Goal.X) + AcrossReach;
            float MaxY = Math.Max(Start.Y, Goal.Y) + AcrossReach;
            // A route between two points in this chunk can still pass through a doorway in the next chunk.
            bool Across = ChunkCross.Outside(Chunk, MinX, MinY) || ChunkCross.Outside(Chunk, MaxX, MaxY);
            if (Furniture != null || Buildings != null)
            {
                StructureWorld.Solids(Furniture, Buildings, Vector2.Zero, Open.Blockers, Ignore, OmittedObstacle);
                if (Across)
                {
                    StructureWorld.StructureSolidsWithin(Chunk, MinX, MinY, MaxX, MaxY, Open.Blockers, Ignore, OmittedObstacle);
                }
                else
                {
                    StructureWorld.StructureSolidsAround(Chunk, NearSolids, Open.Blockers, Ignore, OmittedObstacle);
                }
            }
            else if (Across)
            {
                StructureWorld.SolidsWithin(Chunk, MinX, MinY, MaxX, MaxY, Open.Blockers, Ignore, OmittedObstacle);
            }
            else
            {
                StructureWorld.SolidsAround(Chunk, NearSolids, Open.Blockers, Ignore, OmittedObstacle);
            }
        
        
            BuiltDoor.AddSwungSolid(OpeningDoor, Chunk, Open.Blockers);
            ForestScatter.Collect(Chunk, Open.Blockers, Open.Trunks);
            if (Across)
            {
                IList<MapInfo> ListRouteChunks2 = RouteChunks;

                IList<MapInfo> ListRouteChunksOrDefault;

                if (ListRouteChunks2 != null)
                {
                    ListRouteChunksOrDefault = ListRouteChunks2;
                }
                else
                {
                    ListRouteChunksOrDefault = ChunkCross.Maps;
                }

                AddNeighbours(Chunk, MinX, MinY, MaxX, MaxY, Open, ListRouteChunksOrDefault, Ignore, OmittedObstacle);
            }
        
        
            List<RoadTravel.RoadPatch> ListRoads;
            if (NearRoad)
            {
                ListRoads = RoadTravel.Collect(Chunk, MinX, MinY, MaxX, MaxY);
            }
            else
            {
                ListRoads = null;
            }
            IList<MapInfo> ListRoadChunk = RouteChunks;
            if (ListRoadChunk == null)
            {
                ListRoadChunk = ChunkCross.Maps;
            }
            if (ListRoads != null && Across && ListRoadChunk != null)
            {
                foreach (MapInfo ActiveChunk in ListRoadChunk)
                {
                    if (ActiveChunk == null || ActiveChunk == Chunk)
                    {
                        continue;
                    }
            
                    Vector2 Shift = StructureWorld.Between(ActiveChunk, Chunk);
                    foreach (RoadTravel.RoadPatch ActivePatch in RoadTravel.Collect(ActiveChunk, MinX - Shift.X, MinY - Shift.Y, MaxX - Shift.X, MaxY - Shift.Y))
                    {
                        RoadTravel.RoadPatch Patch = ActivePatch;
                        Patch.Box.Position += new Vector3(Shift, 0f);
                        ListRoads.Add(Patch);
                    }
                }
            }
        
            NavSourceGeometry Ground = WithLocalChanges(Open, Cuts, ExtraLinks, ExtraSurfaces);
            float? RoadsPreferred;
            if (NearRoad)
            {
                RoadsPreferred = RoadPreference;
            }
            else
            {
                RoadsPreferred = (float? )null;
            }
            if (Wide(Chunk))
            {
                IList<MapInfo> ListRouteChunks3 = RouteChunks;

                IList<MapInfo> ListRouteChunksOrDefault2;

                if (ListRouteChunks3 != null)
                {
                    ListRouteChunksOrDefault2 = ListRouteChunks3;
                }
                else
                {
                    ListRouteChunksOrDefault2 = ChunkCross.Maps;
                }

                return FindWide(Chunk, ListRouteChunksOrDefault2, Ground, Start, Goal, Body, Style, PreferOptionalLinks, RoadsPreferred, ListRoads, Cuts, ExtraLinks, ExtraSurfaces);
            }

            // A great building goes far past its chunk, where nothing tells what stands in the way.
            if (!FitsOneMesh(Ground))
            {
                float SpanX = (Chunk.Heights.SamplesX - 1) * Chunk.Heights.Spacing;
                float SpanY = (Chunk.Heights.SamplesZ - 1) * Chunk.Heights.Spacing;
                Ground = Clip(Ground, Math.Min(MinX, -NearSolids), Math.Min(MinY, -NearSolids), Math.Max(MaxX, SpanX + NearSolids), Math.Max(MaxY, SpanY + NearSolids));
            }

            return FindWithRoads(Ground, Start, Goal, Body, Style, PreferOptionalLinks, RoadsPreferred, ListRoads, PhysicsManager.CharacterRadius);
        }

        static bool FitsOneMesh(NavSourceGeometry Ground)
        {
            Vector3 Lowest = new Vector3(float.MaxValue);
            Vector3 Highest = new Vector3(float.MinValue);
            foreach (NavTriangle Triangle in Ground.Triangles)
            {
                Lowest = Vector3.Min(Lowest, Vector3.Min(Triangle.A, Vector3.Min(Triangle.B, Triangle.C)));
                Highest = Vector3.Max(Highest, Vector3.Max(Triangle.A, Vector3.Max(Triangle.B, Triangle.C)));
            }

            return Math.Max(Highest.X - Lowest.X, Highest.Y - Lowest.Y) <= NavMeshLimits.CellSize * ChunkNavMesh.MostCells;
        }

        static bool Wide(MapInfo Chunk)
        {
            HeightField Field;
            if (Chunk == null)
            {
                Field = null;
            }
            else
            {
                Field = Chunk.Heights;
            }
            if (Field == null || Field.Spacing <= 0.01f)
            {
                return false;
            }

            float SpanX = (Field.SamplesX - 1) * Field.Spacing;
            float SpanY = (Field.SamplesZ - 1) * Field.Spacing;
            return Math.Max(SpanX, SpanY) > NavMeshLimits.CellSize * BakeCells;
        }

        static List<PathSegment> FindWide(MapInfo Chunk, IList<MapInfo> Chunks, NavSourceGeometry Ground, Vector3 Start, Vector3 Goal, TraversalCapabilities Body, RouteStyle Style,
            bool PreferOptionalLinks, float? RoadPreference, List<RoadTravel.RoadPatch> Roads, IList<NavCut> Cuts, IList<NavOffMeshLink> ExtraLinks, IList<NavTriangle> ExtraSurfaces)
        {
            List<RoadTravel.RoadPatch> ListJourney = null;
            if (RoadPreference.HasValue && RoadPreference.Value != 0f)
            {
                ListJourney = JourneyRoads(Chunk, Chunks);
            }

            List<Vector3> ListRoute = CoarseRoute(Chunk, Chunks, Ground, Start, Goal, ListJourney, RoadPreference);
            Vector3 Aim = Goal;
            bool Last = true;
            int Reach = -1;
            WideTrail Trail = null;
            if (ListRoute != null && AimAlong(ListRoute, Start, -1, out Aim, out Reach, out Last) && !Last)
            {
                Trail = new WideTrail
                {
                    Route = ListRoute,
                    Goal = Goal,
                    Covered = Reach,
                    Home = Chunk,
                    Chunks = Chunks,
                    Body = Body,
                    Style = Style,
                    PreferOptionalLinks = PreferOptionalLinks,
                    Preference = RoadPreference,
                    Cuts = CopyCuts(Cuts),
                    Links = CopyLinks(ExtraLinks),
                    Surfaces = CopySurfaces(ExtraSurfaces)
                };
            }
            else
            {
                Aim = Goal;
                Last = true;
            }

            List<PathSegment> ListDetail = BakeLeg(Ground, ListRoute, Start, Goal, Aim, Last, Trail, Body, Style, PreferOptionalLinks, RoadPreference, Roads);
            if (ListDetail.Count == 0 && ListRoute != null)
            {
                ListDetail = WalkLine(ListRoute);
                if (ListDetail.Count > 0)
                {
                    ListDetail[0].Coarse = true;
                    if (Trail != null)
                    {
                        ListDetail[0].Trail = Trail;
                    }
                }
            }

            return ListDetail;
        }

        public static List<PathSegment> Advance(WideTrail Trail, Vector3 Here, MapInfo Chunk)
        {
            if (Trail == null || Trail.Route == null || Chunk == null || Trail.Waiting(Here))
            {
                return null;
            }

            Vector3 Aim;
            int Reach;
            bool Last;
            if (!AimAlong(Trail.Route, Here, Trail.Covered, out Aim, out Reach, out Last) || (!Last && Reach <= Trail.Covered))
            {
                Trail.Hold(Here);
                return null;
            }

            IList<MapInfo> ListChunks;

            if (ChunkCross.Maps != null)
            {
                ListChunks = ChunkCross.Maps;
            }
            else
            {
                ListChunks = Trail.Chunks;
            }
            Vector3 Target;
            if (Last)
            {
                Target = Trail.Goal;
            }
            else
            {
                Target = Aim;
            }
            NavSourceGeometry Ground = WindowGround(Chunk, Here, Target, Trail.Cuts, Trail.Links, Trail.Surfaces, ListChunks);
            List<RoadTravel.RoadPatch> ListRoads = null;
            if (Trail.Preference.HasValue && Trail.Preference.Value != 0f)
            {
                ListRoads = WindowRoads(Chunk, Here, Target, ListChunks);
            }

            WideTrail Keep;
            if (Last)
            {
                Keep = null;
            }
            else
            {
                Keep = Trail;
            }
            List<PathSegment> ListPath = BakeLeg(Ground, Trail.Route, Here, Trail.Goal, Aim, Last, Keep, Trail.Body, Trail.Style, Trail.PreferOptionalLinks, Trail.Preference, ListRoads);
            if (ListPath.Count == 0)
            {
                Trail.Hold(Here);
                return null;
            }

            Trail.Covered = Reach;
            Trail.Holding = false;
            return ListPath;
        }

        static List<PathSegment> BakeLeg(NavSourceGeometry Ground, List<Vector3> Route, Vector3 Start, Vector3 Goal, Vector3 Aim, bool Last, WideTrail Trail, TraversalCapabilities Body,
            RouteStyle Style, bool PreferOptionalLinks, float? RoadPreference, List<RoadTravel.RoadPatch> Roads)
        {
            float MinX;
            float MinY;
            float MaxX;
            float MaxY;
            Vector3 Toward;
            if (Last)
            {
                Toward = Goal;
            }
            else
            {
                Toward = Aim;
            }
            BakeWindow(Start, Toward, out MinX, out MinY, out MaxX, out MaxY);
            Vector3 DetailGoal = Toward;
            if (!Inside(DetailGoal, MinX, MinY, MaxX, MaxY))
            {
                DetailGoal = Start;
                if (Route != null)
                {
                    for (int R = 0; R < Route.Count; R++)
                    {
                        if (Inside(Route[R], MinX, MinY, MaxX, MaxY))
                        {
                            DetailGoal = Route[R];
                        }
                    }
                }
            }

            List<PathSegment> ListDetail = FindWithRoads(Clip(Ground, MinX, MinY, MaxX, MaxY), Start, DetailGoal, Body, Style, PreferOptionalLinks, RoadPreference, Roads, PhysicsManager.CharacterRadius);
            if (ListDetail.Count == 0)
            {
                return ListDetail;
            }

            int Before = ListDetail.Count;
            if (!Last)
            {
                AppendTail(ListDetail, Route, DetailGoal);
            }

            if (Trail != null && ListDetail.Count > 0)
            {
                ListDetail[0].Trail = Trail;
                if (ListDetail.Count > Before)
                {
                    ListDetail[ListDetail.Count - 1].Coarse = true;
                }
            }

            return ListDetail;
        }

        static List<NavCut> CopyCuts(IList<NavCut> Cuts)
        {
            if (Cuts == null || Cuts.Count == 0)
            {
                return null;
            }

            List<NavCut> ListCopy = new List<NavCut>(Cuts.Count);
            for (int C = 0; C < Cuts.Count; C++)
            {
                NavCut Cut = Cuts[C];
                if (Cut == null)
                {
                    continue;
                }

                ListCopy.Add(new NavCut { Center = Cut.Center, Radius = Cut.Radius, IsUnderCeiling = Cut.IsUnderCeiling, Ceiling = Cut.Ceiling, BarredArea = Cut.BarredArea });
            }

            return ListCopy;
        }

        static List<NavTriangle> CopySurfaces(IList<NavTriangle> Surfaces)
        {
            if (Surfaces == null || Surfaces.Count == 0)
            {
                return null;
            }

            return new List<NavTriangle>(Surfaces);
        }

        static List<NavOffMeshLink> CopyLinks(IList<NavOffMeshLink> Links)
        {
            if (Links == null || Links.Count == 0)
            {
                return null;
            }

            List<NavOffMeshLink> ListCopy = new List<NavOffMeshLink>(Links.Count);
            for (int L = 0; L < Links.Count; L++)
            {
                NavOffMeshLink Link = Links[L];
                if (Link == null)
                {
                    continue;
                }

                ListCopy.Add(new NavOffMeshLink(Link.Kind, Link.Start, Link.End));
            }

            return ListCopy;
        }

        static bool AimAlong(List<Vector3> Route, Vector3 Here, int Covered, out Vector3 Aim, out int Reach, out bool Last)
        {
            Aim = Here;
            Reach = Covered;
            Last = true;
            if (Route == null || Route.Count == 0)
            {
                return false;
            }

            int Near = 0;
            float Best = float.MaxValue;
            for (int R = 0; R < Route.Count; R++)
            {
                float DX = Route[R].X - Here.X;
                float DY = Route[R].Y - Here.Y;
                float Distance = DX * DX + DY * DY;
                if (Distance < Best)
                {
                    Best = Distance;
                    Near = R;
                }
            }

            int Start;
            if (Covered < 0)
            {
                Start = Near;
            }
            else
            {
                Start = Math.Max(Covered, Near);
            }
            if (Start >= Route.Count)
            {
                Start = Route.Count - 1;
            }

            float Span = NavMeshLimits.CellSize * BakeCells;
            float Walked = 0f;
            Vector3 From = Here;
            bool Moved = false;
            for (int R = Start; R < Route.Count; R++)
            {
                Vector3 To = Route[R];
                float DX = To.X - From.X;
                float DY = To.Y - From.Y;
                float Edge = (float)Math.Sqrt(DX * DX + DY * DY);
                if (!Moved && Edge <= NavMeshLimits.AgentRadius && R < Route.Count - 1)
                {
                    continue;
                }

                if (Walked + Edge >= Span && Edge > 0.001f)
                {
                    float Blend = (Span - Walked) / Edge;
                    Aim = Vector3.Lerp(From, To, MathHelper.Clamp(Blend, 0f, 1f));
                    Reach = R;
                    Last = false;
                    return true;
                }

                Walked += Edge;
                From = To;
                Reach = R;
                Moved = true;
            }

            Aim = Route[Route.Count - 1];
            Reach = Route.Count - 1;
            Last = true;
            if (!Moved)
            {
                float LeftX = Aim.X - Here.X;
                float LeftY = Aim.Y - Here.Y;
                if (LeftX * LeftX + LeftY * LeftY <= NavMeshLimits.AgentRadius * NavMeshLimits.AgentRadius * 4f)
                {
                    return false;
                }
            }

            return true;
        }

        static NavSourceGeometry WindowGround(MapInfo Chunk, Vector3 Start, Vector3 Aim, IList<NavCut> Cuts, IList<NavOffMeshLink> Links, IList<NavTriangle> Surfaces,
            IList<MapInfo> Chunks)
        {
            NavSourceGeometry Source = FromHeights(Chunk);
            if (Source.Triangles.Count == 0)
            {
                return Source;
            }

            RoadTravel.Mark(Chunk, Source);
            NavSourceGeometry Open = new NavSourceGeometry();
            Open.Triangles.AddRange(Source.Triangles);
            Open.Links.AddRange(Source.Links);
            float MinX;
            float MinY;
            float MaxX;
            float MaxY;
            BakeWindow(Start, Aim, out MinX, out MinY, out MaxX, out MaxY);
            float Pad = AcrossReach;
            StructureWorld.SolidsWithin(Chunk, MinX - Pad, MinY - Pad, MaxX + Pad, MaxY + Pad, Open.Blockers);
            ForestScatter.Collect(Chunk, Open.Blockers, Open.Trunks);
            AddNeighbours(Chunk, MinX - Pad, MinY - Pad, MaxX + Pad, MaxY + Pad, Open, Chunks, null);
            return WithLocalChanges(Open, Cuts, Links, Surfaces);
        }

        static List<RoadTravel.RoadPatch> WindowRoads(MapInfo Chunk, Vector3 Start, Vector3 Aim, IList<MapInfo> Chunks)
        {
            float MinX;
            float MinY;
            float MaxX;
            float MaxY;
            BakeWindow(Start, Aim, out MinX, out MinY, out MaxX, out MaxY);
            List<RoadTravel.RoadPatch> ListRoads = RoadTravel.Collect(Chunk, MinX, MinY, MaxX, MaxY);
            if (Chunks == null)
            {
                return ListRoads;
            }

            foreach (MapInfo ActiveChunk in Chunks)
            {
                if (ActiveChunk == null || ActiveChunk == Chunk)
                {
                    continue;
                }

                Vector2 Shift = StructureWorld.Between(ActiveChunk, Chunk);
                foreach (RoadTravel.RoadPatch ActivePatch in RoadTravel.Collect(ActiveChunk, MinX - Shift.X, MinY - Shift.Y, MaxX - Shift.X, MaxY - Shift.Y))
                {
                    RoadTravel.RoadPatch Patch = ActivePatch;
                    Patch.Box.Position += new Vector3(Shift, 0f);
                    ListRoads.Add(Patch);
                }
            }

            return ListRoads;
        }

        static List<RoadTravel.RoadPatch> JourneyRoads(MapInfo Home, IList<MapInfo> Chunks)
        {
            List<RoadTravel.RoadPatch> ListRoads = new List<RoadTravel.RoadPatch>();
            AddJourneyRoads(ListRoads, Home, Home);
            if (Chunks != null)
            {
                for (int C = 0; C < Chunks.Count; C++)
                {
                    if (Chunks[C] != null && Chunks[C] != Home)
                    {
                        AddJourneyRoads(ListRoads, Home, Chunks[C]);
                    }
                }
            }

            return ListRoads;
        }

        static void AddJourneyRoads(List<RoadTravel.RoadPatch> Roads, MapInfo Home, MapInfo Chunk)
        {
            if (Chunk == null || Chunk.MapMapContainer == null)
            {
                return;
            }

            Vector2 Shift;
            if (Chunk == Home)
            {
                Shift = Vector2.Zero;
            }
            else
            {
                Shift = StructureWorld.Between(Chunk, Home);
            }
            foreach (RoadTravel.RoadPatch ActivePatch in RoadTravel.Collect(Chunk, 0f, 0f, Chunk.MapMapContainer.SpanX, Chunk.MapMapContainer.SpanY))
            {
                RoadTravel.RoadPatch Patch = ActivePatch;
                Patch.Box.Position += new Vector3(Shift, 0f);
                Roads.Add(Patch);
            }
        }

        static void BakeWindow(Vector3 Start, Vector3 Goal, out float MinX, out float MinY, out float MaxX, out float MaxY)
        {
            float Span = NavMeshLimits.CellSize * BakeCells;
            float Back = NavMeshLimits.AgentRadius * 4f;
            FitAxis(Start.X, Goal.X, Span, Back, out MinX, out MaxX);
            FitAxis(Start.Y, Goal.Y, Span, Back, out MinY, out MaxY);
        }

        static void FitAxis(float From, float To, float Span, float Back, out float Min, out float Max)
        {
            float Low = Math.Min(From, To);
            float High = Math.Max(From, To);
            if (High - Low > Span - Back)
            {
                if (To >= From)
                {
                    Min = From - Back;
                    Max = Min + Span;
                    return;
                }

                Max = From + Back;
                Min = Max - Span;
                return;
            }

            float Pad = (Span - (High - Low)) * 0.5f;
            Min = Low - Pad;
            Max = High + Pad;
        }

        static bool Inside(Vector3 Point, float MinX, float MinY, float MaxX, float MaxY)
        {
            return Point.X >= MinX && Point.X <= MaxX && Point.Y >= MinY && Point.Y <= MaxY;
        }

        static NavSourceGeometry Clip(NavSourceGeometry Source, float MinX, float MinY, float MaxX, float MaxY)
        {
            NavSourceGeometry Kept = new NavSourceGeometry();
            if (Source == null)
            {
                return Kept;
            }

            for (int T = 0; T < Source.Triangles.Count; T++)
            {
                NavTriangle Triangle = Source.Triangles[T];
                if (TriangleHits(Triangle, MinX, MinY, MaxX, MaxY))
                {
                    Kept.Triangles.Add(Triangle);
                }
            }

            for (int L = 0; L < Source.Links.Count; L++)
            {
                NavOffMeshLink Link = Source.Links[L];
                if (Inside(Link.Start, MinX, MinY, MaxX, MaxY) || Inside(Link.End, MinX, MinY, MaxX, MaxY))
                {
                    Kept.Links.Add(Link);
                }
            }

            BoxVolume Window = new BoxVolume();
            Window.Position = new Vector3((MinX + MaxX) * 0.5f, (MinY + MaxY) * 0.5f, 0f);
            Window.Width = MaxX - MinX;
            Window.Length = MaxY - MinY;
            for (int B = 0; B < Source.Blockers.Count; B++)
            {
                BoxVolume Blocker = Source.Blockers[B];
                if (Blocker.FootprintOverlaps(Window))
                {
                    Kept.Blockers.Add(Blocker);
                }
            }

            foreach (TreeTrunk Trunk in Source.Trunks)
            {
                BoundingBox Bounds = Trunk.Bounds();
                float Pad = TreeTrunk.WalkingClearance;
                if (Bounds.Max.X + Pad >= MinX && Bounds.Min.X - Pad <= MaxX && Bounds.Max.Z + Pad >= MinY && Bounds.Min.Z - Pad <= MaxY)
                {
                    Kept.Trunks.Add(Trunk);
                }
            }

            return Kept;
        }

        static bool TriangleHits(NavTriangle Triangle, float MinX, float MinY, float MaxX, float MaxY)
        {
            float Left = Math.Min(Triangle.A.X, Math.Min(Triangle.B.X, Triangle.C.X));
            float Right = Math.Max(Triangle.A.X, Math.Max(Triangle.B.X, Triangle.C.X));
            float Bottom = Math.Min(Triangle.A.Y, Math.Min(Triangle.B.Y, Triangle.C.Y));
            float Top = Math.Max(Triangle.A.Y, Math.Max(Triangle.B.Y, Triangle.C.Y));
            return Right >= MinX && Left <= MaxX && Top >= MinY && Bottom <= MaxY;
        }

        static List<PathSegment> WalkLine(List<Vector3> Points)
        {
            List<PathSegment> ListPath = new List<PathSegment>();
            if (Points == null || Points.Count < 2)
            {
                return ListPath;
            }

            PathSegment Segment = new PathSegment();
            Segment.Polyline.AddRange(Points);
            ListPath.Add(Segment);
            return ListPath;
        }

        static void AppendTail(List<PathSegment> Path, List<Vector3> Route, Vector3 After)
        {
            if (Route == null || Route.Count == 0)
            {
                return;
            }

            int Near = 0;
            float Best = float.MaxValue;
            for (int R = 0; R < Route.Count; R++)
            {
                float DX = Route[R].X - After.X;
                float DY = Route[R].Y - After.Y;
                float Distance = DX * DX + DY * DY;
                if (Distance < Best)
                {
                    Best = Distance;
                    Near = R;
                }
            }

            if (Near >= Route.Count - 1)
            {
                return;
            }

            // The tail starts where the detailed path ends, so that the way between them counts in the length of the walk.
            PathSegment Tail = new PathSegment();
            Tail.Polyline.Add(After);
            for (int R = Near + 1; R < Route.Count; R++)
            {
                Tail.Polyline.Add(Route[R]);
            }

            Path.Add(Tail);
        }

        static List<Vector3> CoarseRoute(MapInfo Home, IList<MapInfo> Chunks, NavSourceGeometry Ground, Vector3 Start, Vector3 Goal, List<RoadTravel.RoadPatch> Roads, float? Preference)
        {
            HeightField Field;
            if (Home == null)
            {
                Field = null;
            }
            else
            {
                Field = Home.Heights;
            }
            if (Field == null || Field.Spacing <= 0.01f)
            {
                return null;
            }

            float Step = Field.Spacing;
            Dictionary<long, int> DicId = new Dictionary<long, int>();
            List<Vector3> ListPoint = new List<Vector3>();
            List<int> ListCellX = new List<int>();
            List<int> ListCellZ = new List<int>();
            List<bool> ListWalk = new List<bool>();
            AddChunkSamples(DicId, ListPoint, ListCellX, ListCellZ, ListWalk, Home, Home, Step);
            if (Chunks != null)
            {
                for (int C = 0; C < Chunks.Count; C++)
                {
                    if (Chunks[C] != null && Chunks[C] != Home)
                    {
                        AddChunkSamples(DicId, ListPoint, ListCellX, ListCellZ, ListWalk, Home, Chunks[C], Step);
                    }
                }
            }

            if (Ground != null)
            {
                foreach (BoxVolume Blocker in Ground.Blockers)
                {
                    StampBlocked(DicId, ListWalk, ListPoint, ListCellX, ListCellZ, Step, Blocker);
                }
                foreach (TreeTrunk Trunk in Ground.Trunks)
                {
                    StampTrunk(DicId, ListWalk, ListCellX, ListCellZ, Step, Trunk.WalkingFootprint());
                }
            }

            float[] ArrayEase = null;
            float Optimistic = 1f;
            if (Roads != null && Roads.Count > 0 && Preference.HasValue && Preference.Value != 0f)
            {
                ArrayEase = new float[ListPoint.Count];
                float Margin = Step * 0.6f;
                float PreferenceValue = Preference.Value;
                for (int P = 0; P < ListPoint.Count; P++)
                {
                    ArrayEase[P] = RoadEase(ListPoint[P], Roads, Margin, PreferenceValue);
                    if (ArrayEase[P] < Optimistic)
                    {
                        Optimistic = ArrayEase[P];
                    }
                }
            }

            int FromCell = NearestWalk(DicId, ListWalk, SampleIndex(Start.X, Step, int.MaxValue), SampleIndex(Start.Y, Step, int.MaxValue));
            int GoalX = SampleIndex(Goal.X, Step, int.MaxValue);
            int GoalZ = SampleIndex(Goal.Y, Step, int.MaxValue);
            int ToCell = NearestWalk(DicId, ListWalk, GoalX, GoalZ);
            if (FromCell < 0 || ToCell < 0)
            {
                return null;
            }

            int Count = ListPoint.Count;
            int[] ArrayCame = new int[Count];
            float[] ArrayCost = new float[Count];
            for (int C = 0; C < Count; C++)
            {
                ArrayCame[C] = -2;
                ArrayCost[C] = float.MaxValue;
            }

            ArrayCame[FromCell] = -1;
            ArrayCost[FromCell] = 0f;
            List<int> ListOpen = new List<int>();
            ListOpen.Add(FromCell);
            int[] ArrayNeighborX = { 1, -1, 0, 0, 1, 1, -1, -1 };
            int[] ArrayNeighborZ = { 0, 0, 1, -1, 1, -1, 1, -1 };
            while (ListOpen.Count > 0)
            {
                int Pick = 0;
                float Best = float.MaxValue;
                for (int O = 0; O < ListOpen.Count; O++)
                {
                    int Cell = ListOpen[O];
                    float DX = ListCellX[Cell] - ListCellX[ToCell];
                    float DZ = ListCellZ[Cell] - ListCellZ[ToCell];
                    float Score = ArrayCost[Cell] + (float)Math.Sqrt(DX * DX + DZ * DZ) * Step * Optimistic;
                    if (Score < Best)
                    {
                        Best = Score;
                        Pick = O;
                    }
                }

                int At = ListOpen[Pick];
                ListOpen.RemoveAt(Pick);
                if (At == ToCell)
                {
                    break;
                }

                for (int N = 0; N < 8; N++)
                {
                    int NX = ListCellX[At] + ArrayNeighborX[N];
                    int NZ = ListCellZ[At] + ArrayNeighborZ[N];
                    int Next;
                    if (!DicId.TryGetValue(SampleKey(NX, NZ), out Next) || !ListWalk[Next])
                    {
                        continue;
                    }

                    if (ArrayNeighborX[N] != 0 && ArrayNeighborZ[N] != 0)
                    {
                        int SideA;
                        int SideB;
                        if (!DicId.TryGetValue(SampleKey(NX, ListCellZ[At]), out SideA) || !ListWalk[SideA] || !DicId.TryGetValue(SampleKey(ListCellX[At], NZ), out SideB) || !ListWalk[SideB])
                        {
                            continue;
                        }
                    }

                    float StepCost;
                    if (ArrayNeighborX[N] != 0 && ArrayNeighborZ[N] != 0)
                    {
                        StepCost = Step * 1.41421356f;
                    }
                    else
                    {
                        StepCost = Step;
                    }
                    if (ArrayEase != null)
                    {
                        StepCost *= ArrayEase[Next];
                    }

                    float Paid = ArrayCost[At] + StepCost;
                    if (Paid >= ArrayCost[Next])
                    {
                        continue;
                    }

                    ArrayCost[Next] = Paid;
                    ArrayCame[Next] = At;
                    if (!ListOpen.Contains(Next))
                    {
                        ListOpen.Add(Next);
                    }
                }
            }

            if (ArrayCame[ToCell] == -2)
            {
                return null;
            }

            List<Vector3> ListReversed = new List<Vector3>();
            for (int P = ToCell; P >= 0; P = ArrayCame[P])
            {
                ListReversed.Add(ListPoint[P]);
                if (P == FromCell)
                {
                    break;
                }
            }

            ListReversed.Reverse();
            if (ListReversed.Count == 0 || ListReversed[0] != Start)
            {
                ListReversed.Insert(0, Start);
            }

            if (ListCellX[ToCell] == GoalX && ListCellZ[ToCell] == GoalZ && ListReversed[ListReversed.Count - 1] != Goal)
            {
                ListReversed.Add(new Vector3(Goal.X, Goal.Y, ListReversed[ListReversed.Count - 1].Z));
            }

            return ListReversed;
        }

        static float RoadEase(Vector3 At, List<RoadTravel.RoadPatch> Roads, float Margin, float Preference)
        {
            float Best = 1f;
            for (int R = 0; R < Roads.Count; R++)
            {
                if (!Roads[R].Contains(At, Margin))
                {
                    continue;
                }

                float Speed = RoadTravel.Speed(Roads[R].Area);
                if (Speed > Best)
                {
                    Best = Speed;
                }
            }

            if (Best <= 1f)
            {
                return 1f;
            }

            float Rate = Best * (float)Math.Pow(2d, Math.Abs(Preference));
            if (Preference > 0f)
            {
                return 1f / Rate;
            }
            else
            {
                return Rate;
            }
        }

        static void AddChunkSamples(Dictionary<long, int> Id, List<Vector3> Point, List<int> CellX, List<int> CellZ, List<bool> Walk, MapInfo Home, MapInfo Chunk, float Step)
        {
            HeightField Field;
            if (Chunk == null)
            {
                Field = null;
            }
            else
            {
                Field = Chunk.Heights;
            }
            if (Field == null || Field.SamplesX < 2 || Field.SamplesZ < 2 || Field.Spacing <= 0.01f)
            {
                return;
            }

            Vector2 Shift;
            if (Chunk == Home)
            {
                Shift = Vector2.Zero;
            }
            else
            {
                Shift = StructureWorld.Between(Chunk, Home);
            }
            for (int Z = 0; Z < Field.SamplesZ; Z++)
            {
                for (int X = 0; X < Field.SamplesX; X++)
                {
                    float LocalX = X * Field.Spacing;
                    float LocalY = Z * Field.Spacing;
                    float HomeX = LocalX + Shift.X;
                    float HomeY = LocalY + Shift.Y;
                    int QX = SampleIndex(HomeX, Step, int.MaxValue);
                    int QZ = SampleIndex(HomeY, Step, int.MaxValue);
                    long Key = SampleKey(QX, QZ);
                    int Index;
                    bool Can = WalkableSample(Chunk, Field, X, Z, Field.Spacing);
                    float Ground;
                    float SlopeX;
                    float SlopeY;
                    if (!Field.Sample(LocalX, LocalY, out Ground, out SlopeX, out SlopeY))
                    {
                        Ground = 0f;
                    }

                    if (Id.TryGetValue(Key, out Index))
                    {
                        if (!Can)
                        {
                            Walk[Index] = false;
                        }

                        continue;
                    }

                    Id.Add(Key, Point.Count);
                    Point.Add(new Vector3(HomeX, HomeY, Ground));
                    CellX.Add(QX);
                    CellZ.Add(QZ);
                    Walk.Add(Can);
                }
            }
        }

        static long SampleKey(int X, int Z)
        {
            return ((long)X << 32) | (uint)Z;
        }

        static bool WalkableSample(MapInfo Chunk, HeightField Field, int X, int Z, float Step)
        {
            if (Field.Excavation != null && Field.Excavation.Affects(X * Step, Z * Step, (X + 1) * Step, (Z + 1) * Step))
            {
                // Coarse heightfield routing cannot represent stacked tunnel floors.
                // The local navigation mesh below uses the actual excavated triangles.
                return false;
            }
            int X1 = Math.Min(X + 1, Field.SamplesX - 1);
            int Z1 = Math.Min(Z + 1, Field.SamplesZ - 1);
            float A;
            float B;
            float C;
            float D;
            if (!Field.Sample(X * Step, Z * Step, out A, out _, out _) || !Field.Sample(X * Step, Z1 * Step, out B, out _, out _) || !Field.Sample(X1 * Step, Z1 * Step, out C, out _, out _)
                || !Field.Sample(X1 * Step, Z * Step, out D, out _, out _))
            {
                return false;
            }

            float Low = Math.Min(Math.Min(A, B), Math.Min(C, D));
            float High = Math.Max(Math.Max(A, B), Math.Max(C, D));
            float Angle = (float)(Math.Atan2(High - Low, Math.Max(Step, 0.01f)) * (180.0 / Math.PI));
            if (Angle > NavMeshLimits.MaxWalkableSlope)
            {
                return false;
            }

            float Mid = (A + B + C + D) * 0.25f;
            return !Flooded(Chunk, (X + X1) * 0.5f * Step, (Z + Z1) * 0.5f * Step, Mid);
        }

        static void StampBlocked(Dictionary<long, int> Id, List<bool> Walk, List<Vector3> Points, List<int> CellX, List<int> CellZ, float Step, BoxVolume Box)
        {
            float Reach = 0.5f * (float)Math.Sqrt(Box.Width * Box.Width + Box.Length * Box.Length) + NavMeshLimits.AgentRadius;
            int X0 = SampleIndex(Box.Position.X - Reach, Step, int.MaxValue);
            int X1 = SampleIndex(Box.Position.X + Reach, Step, int.MaxValue);
            int Z0 = SampleIndex(Box.Position.Y - Reach, Step, int.MaxValue);
            int Z1 = SampleIndex(Box.Position.Y + Reach, Step, int.MaxValue);
            float LimitX = Box.Width * 0.5f + NavMeshLimits.AgentRadius;
            float LimitY = Box.Length * 0.5f + NavMeshLimits.AgentRadius;
            for (int Z = Z0; Z <= Z1; Z++)
            {
                for (int X = X0; X <= X1; X++)
                {
                    int Index;
                    if (!Id.TryGetValue(SampleKey(X, Z), out Index))
                    {
                        continue;
                    }

                    float Feet = Points[Index].Z;
                    if (Box.Position.Z > Feet + NavMeshLimits.StandingHeight || Box.Position.Z + Box.Height < Feet)
                    {
                        continue;
                    }

                    float Along;
                    float Across;
                    Box.MapToLocal(CellX[Index] * Step, CellZ[Index] * Step, out Along, out Across);
                    if (Math.Abs(Along) <= LimitX && Math.Abs(Across) <= LimitY)
                    {
                        Walk[Index] = false;
                    }
                }
            }
        }

        static void StampTrunk(Dictionary<long, int> Id, List<bool> Walk, List<int> CellX, List<int> CellZ, float Step, Vector2[] Outline)
        {
            if (Outline.Length < 3)
            {
                return;
            }
            Vector2 Min = Outline[0];
            Vector2 Max = Min;
            foreach (Vector2 OutlinePoint in Outline)
            {
                Min = Vector2.Min(Min, OutlinePoint);
                Max = Vector2.Max(Max, OutlinePoint);
            }

            int X0 = SampleIndex(Min.X, Step, int.MaxValue);
            int X1 = SampleIndex(Max.X, Step, int.MaxValue);
            int Z0 = SampleIndex(Min.Y, Step, int.MaxValue);
            int Z1 = SampleIndex(Max.Y, Step, int.MaxValue);
            for (int Z = Z0; Z <= Z1; Z++)
            {
                for (int X = X0; X <= X1; X++)
                {
                    int Index;
                    if (!Id.TryGetValue(SampleKey(X, Z), out Index))
                    {
                        continue;
                    }
                    Vector2 Point = new Vector2(CellX[Index] * Step, CellZ[Index] * Step);
                    bool Inside = true;
                    for (int P = 0; P < Outline.Length; P++)
                    {
                        Vector2 A = Outline[P];
                        if (TreeTrunk.Cross(Outline[(P + 1) % Outline.Length] - A, Point - A) < 0f)
                        {
                            Inside = false;
                            break;
                        }
                    }
                    if (Inside)
                    {
                        Walk[Index] = false;
                    }
                }
            }
        }

        static int SampleIndex(float Value, float Step, int Samples)
        {
            int Index = (int)Math.Round(Value / Step);
            if (Samples >= int.MaxValue)
            {
                return Index;
            }

            if (Index < 0)
            {
                return 0;
            }

            if (Index >= Samples)
            {
                return Samples - 1;
            }

            return Index;
        }

        static int NearestWalk(Dictionary<long, int> Id, List<bool> Walk, int X, int Z)
        {
            int Index;
            if (Id.TryGetValue(SampleKey(X, Z), out Index) && Walk[Index])
            {
                return Index;
            }

            for (int R = 1; R <= 8; R++)
            {
                for (int D = -R; D <= R; D++)
                {
                    for (int I = -R; I <= R; I++)
                    {
                        if (Math.Abs(I) != R && Math.Abs(D) != R)
                        {
                            continue;
                        }

                        if (Id.TryGetValue(SampleKey(X + I, Z + D), out Index) && Walk[Index])
                        {
                            return Index;
                        }
                    }
                }
            }

            return -1;
        }

        // Ground and trees of the loaded chunks under a rectangle local to Chunk, moved into Chunk's frame.
        static void AddNeighbours(MapInfo Chunk, float MinX, float MinY, float MaxX, float MaxY, NavSourceGeometry Into, IList<MapInfo> Chunks, PlacedPiece Ignore, FurnitureItem OmittedObstacle = null)
        {
            if (Chunks == null)
            {
                return;
            }

            List<BoxVolume> ListTrees = new List<BoxVolume>();
            List<TreeTrunk> ListTrunks = new List<TreeTrunk>();
            foreach (MapInfo ActiveChunk in Chunks)
            {
                if (ActiveChunk == null || ActiveChunk == Chunk || ActiveChunk.Heights == null || ActiveChunk.MapMapContainer == null)
                {
                    continue;
                }

                Vector2 Shift = StructureWorld.Between(ActiveChunk, Chunk);
                float Left = Shift.X;
                float Bottom = Shift.Y;
                if (Left > MaxX || Bottom > MaxY || Left + ActiveChunk.MapMapContainer.SpanX < MinX || Bottom + ActiveChunk.MapMapContainer.SpanY < MinY)
                {
                    continue;
                }

                Vector3 Offset = new Vector3(Shift, 0f);
                StructureWorld.Solids(ActiveChunk.LooseFurniture, ActiveChunk.LooseBuildings, Shift, Into.Blockers, Ignore, OmittedObstacle);
                if (ActiveChunk.Structures != Chunk.Structures)
                {
                    StructureWorld.StructureSolidsWithin(ActiveChunk, MinX - Shift.X, MinY - Shift.Y, MaxX - Shift.X, MaxY - Shift.Y, Into.Blockers, Ignore, OmittedObstacle);
                }
                NavSourceGeometry Neighbour = FromHeights(ActiveChunk);
                RoadTravel.Mark(ActiveChunk, Neighbour);
                foreach (NavOffMeshLink Link in Neighbour.Links)
                {
                    Vector3 Start = Link.Start + Offset;
                    if (Start.X >= MinX && Start.X <= MaxX && Start.Y >= MinY && Start.Y <= MaxY)
                    {
                        Into.Links.Add(new NavOffMeshLink(Link.Kind, Start, Link.End + Offset));
                    }
                }
                foreach (NavTriangle ActiveTriangle in Neighbour.Triangles)
                {
                    Vector3 A = ActiveTriangle.A + Offset;
                    Vector3 B = ActiveTriangle.B + Offset;
                    Vector3 C = ActiveTriangle.C + Offset;
                    Vector3 Center = (A + B + C) / 3f;
                    if (Center.X < MinX || Center.Y < MinY || Center.X > MaxX || Center.Y > MaxY)
                    {
                        continue;
                    }

                    Into.Triangles.Add(new NavTriangle(A, B, C, ActiveTriangle.Area));
                }

                ListTrees.Clear();
                ListTrunks.Clear();
                ForestScatter.Collect(ActiveChunk, ListTrees, ListTrunks);
                foreach (TreeTrunk Trunk in ListTrunks)
                {
                    Into.Trunks.Add(new TreeTrunk(Trunk.Collider, Trunk.Position + new Vector3(Shift.X, 0f, Shift.Y), Trunk.Scale));
                }
                foreach (BoxVolume ActiveTree in ListTrees)
                {
                    BoxVolume Tree = ActiveTree;
                    Tree.Position = new Vector3(Tree.Position.X + Shift.X, Tree.Position.Y + Shift.Y, Tree.Position.Z);
                    Into.Blockers.Add(Tree);
                }
            }
        }

        // What the path search walks over in a chunk, for the editor's walk overlay: the ground triangles with their road and water kinds,
        // the climb links, and the blockers and trunks within the window, all chunk-local.
        public static NavSourceGeometry GetWalkSource(MapInfo Chunk, float MinX, float MinY, float MaxX, float MaxY)
        {
            NavSourceGeometry Source = FromHeights(Chunk);
            RoadTravel.Mark(Chunk, Source);
            StructureWorld.SolidsWithin(Chunk, MinX, MinY, MaxX, MaxY, Source.Blockers);
            ForestScatter.Collect(Chunk, Source.Blockers, Source.Trunks);
            return Source;
        }

        static NavSourceGeometry FromHeights(MapInfo Chunk)
        {
            NavSourceGeometry Geometry = new NavSourceGeometry();
            HeightField Field;
            if (Chunk == null)
            {
                Field = null;
            }
            else
            {
                Field = Chunk.Heights;
            }
            if (Field == null || Field.Heights == null || Field.Spacing <= 0.01f || Field.SamplesX < 2 || Field.SamplesZ < 2)
            {
                return Geometry;
            }

            List<BoxVolume> ListFordBeds = RoadTravel.FordBeds(Chunk);
            if (Field.Excavation != null && Field.Excavation.ListCuts.Count > 0)
            {
                for (int P = 0; P < Field.PhysicsIndices.Length; P += 3)
                {
                    Vector3 A = Field.PhysicsVertices[Field.PhysicsIndices[P]];
                    Vector3 B = Field.PhysicsVertices[Field.PhysicsIndices[P + 1]];
                    Vector3 C = Field.PhysicsVertices[Field.PhysicsIndices[P + 2]];
                    Vector3 Center = (A + B + C) / 3f;
                    if (Flooded(Chunk, Center.X, Center.Z, Center.Y))
                    {
                        RoadTravel.AddFordBed(Chunk, ListFordBeds, Geometry, new Vector3(A.X, A.Z, A.Y), new Vector3(B.X, B.Z, B.Y), new Vector3(C.X, C.Z, C.Y));
                        continue;
                    }
                    Geometry.Triangles.Add(new NavTriangle(new Vector3(A.X, A.Z, A.Y), new Vector3(B.X, B.Z, B.Y), new Vector3(C.X, C.Z, C.Y), NavArea.Ground));
                }
                AddGroundConnectedSurfaces(Chunk, Geometry);
                return Geometry;
            }

            float Step = Field.Spacing;
            float SpanX = (Field.SamplesX - 1) * Step;
            float SpanY = (Field.SamplesZ - 1) * Step;
            for (float Y = 0f; Y < SpanY - 0.01f; Y += Step)
            {
                float Y1 = Math.Min(Y + Step, SpanY);
                for (float X = 0f; X < SpanX - 0.01f; X += Step)
                {
                    float X1 = Math.Min(X + Step, SpanX);
                    float A;
                    float B;
                    float C;
                    float D;
                    if (!Field.Sample(X, Y, out A, out _, out _) || !Field.Sample(X, Y1, out B, out _, out _) || !Field.Sample(X1, Y1, out C, out _, out _)
                        || !Field.Sample(X1, Y, out D, out _, out _))
                    {
                        continue;
                    }

                    float Low = Math.Min(Math.Min(A, B), Math.Min(C, D));
                    float High = Math.Max(Math.Max(A, B), Math.Max(C, D));
                    float Run = Math.Max(X1 - X, Y1 - Y);
                    float Angle = (float)(Math.Atan2(High - Low, Math.Max(Run, 0.01f)) * (180.0 / Math.PI));
                    if (Angle > NavMeshLimits.MaxWalkableSlope)
                    {
                        continue;
                    }

                    float Mid = (A + B + C + D) * 0.25f;
                    if (Flooded(Chunk, (X + X1) * 0.5f, (Y + Y1) * 0.5f, Mid))
                    {
                        Vector3 CornerA = new Vector3(X, Y, A);
                        Vector3 CornerB = new Vector3(X, Y1, B);
                        Vector3 CornerD = new Vector3(X1, Y, D);
                        RoadTravel.AddFordBed(Chunk, ListFordBeds, Geometry, CornerA, CornerB, CornerD);
                        RoadTravel.AddFordBed(Chunk, ListFordBeds, Geometry, CornerD, CornerB, new Vector3(X1, Y1, C));
                        continue;
                    }

                    NavArea Area;
                    if (Angle > 20f)
                    {
                        Area = NavArea.Slope;
                    }
                    else
                    {
                        Area = NavArea.Ground;
                    }
                    Geometry.Triangles.Add(new NavTriangle(new Vector3(X, Y, A), new Vector3(X, Y1, B), new Vector3(X1, Y, D), Area));
                    Geometry.Triangles.Add(new NavTriangle(new Vector3(X1, Y, D), new Vector3(X, Y1, B), new Vector3(X1, Y1, C), Area));
                }
            }

            AddGroundConnectedSurfaces(Chunk, Geometry);
            return Geometry;
        }

        static void AddGroundConnectedSurfaces(MapInfo Chunk, NavSourceGeometry Geometry)
        {
            HeightField Field = Chunk.Heights;
            float SpanX = (Field.SamplesX - 1) * Field.Spacing;
            float SpanY = (Field.SamplesZ - 1) * Field.Spacing;
            List<Structure> ListStructures = new List<Structure>();
            List<PieceGroup> ListGroups = new List<PieceGroup>();
            StructureWorld.Near(Chunk, 0f, 0f, SpanX, SpanY, ListStructures, ListGroups);
            foreach (PieceGroup Group in ListGroups)
            {
                foreach (BuildingItem Building in Group.Buildings)
                {
                    SurfaceItem Card = WallCatalog.FittedModel(Building.Model);
                    if (Card == null || !Card.GroundConnectedWalkSurface)
                    {
                        continue;
                    }

                    foreach (BoxVolume WalkSurface in Building.FloorSurfaces())
                    {
                        BoxVolume Surface = WalkSurface;
                        Surface.Position += Group.Shift;
                        RemoveSubmergedGround(Geometry, Surface);
                        // Include the connected deck even when the model pivot is across the chunk edge.
                        AddWalkSurfaceTriangles(Geometry, Surface);
                    }
                }
            }
            AddStairAndLadderSurfaces(Chunk, Geometry, ListGroups);
        }

        static void AddStairAndLadderSurfaces(MapInfo Chunk, NavSourceGeometry Geometry, List<PieceGroup> ListGroups)
        {
            foreach (PieceGroup Group in ListGroups)
            {
                bool HasAccess = false;
                foreach (BuildingItem Stair in Group.Buildings)
                {
                    if (Stair.Kind == BuildingKind.Stairs && Stair.HasModelCollision())
                    {
                        foreach (BoxVolume Tread in Stair.ModelSolids())
                        {
                            BoxVolume Surface = Tread;
                            Surface.Position += Group.Shift;
                            AddWalkSurfaceTriangles(Geometry, Surface);
                        }
                        HasAccess = true;
                    }
                }
                foreach (FurnitureItem Ladder in Group.Furniture)
                {
                    NavOffMeshLink Link = BuiltLadder.Link(Ladder, Group.Buildings, Chunk, Group.Shift);
                    if (Link != null && !ChunkCross.Outside(Chunk, Link.Start.X, Link.Start.Y))
                    {
                        Geometry.Links.Add(Link);
                        HasAccess = true;
                    }
                }
                if (!HasAccess)
                {
                    continue;
                }

                foreach (BuildingItem Landing in Group.Buildings)
                {
                    if (Landing.Kind != BuildingKind.Floor)
                    {
                        continue;
                    }

                    SurfaceItem Card = WallCatalog.FittedModel(Landing.Model);
                    if (Card != null && Card.GroundConnectedWalkSurface)
                    {
                        continue;
                    }
                    if (Landing.WalkTriangleCount() > 0)
                    {
                        foreach (PieceTriangle Triangle in Landing.WalkTriangles())
                        {
                            Geometry.Triangles.Add(new NavTriangle(Triangle.A + Group.Shift, Triangle.B + Group.Shift, Triangle.C + Group.Shift, NavArea.Ground));
                        }
                    }
                    else
                    {
                        BoxVolume Floor = Landing.Body;
                        Floor.Position += Group.Shift;
                        AddWalkSurfaceTriangles(Geometry, Floor);
                    }
                }
            }
        }

        static void RemoveSubmergedGround(NavSourceGeometry Geometry, BoxVolume Surface)
        {
            for (int T = Geometry.Triangles.Count - 1; T >= 0; T--)
            {
                NavTriangle Triangle = Geometry.Triangles[T];
                Vector3 Center = (Triangle.A + Triangle.B + Triangle.C) / 3f;
                if (Ocean.Covers(Center.Z) && Surface.FootprintContains(Center.X, Center.Y))
                {
                    Geometry.Triangles.RemoveAt(T);
                }
            }
        }

        static bool Flooded(MapInfo Chunk, float X, float Y, float Ground)
        {
            if (Chunk.Water == null)
            {
                return false;
            }

            for (int W = 0; W < Chunk.Water.Count; W++)
            {
                WaterVolume Volume = Chunk.Water[W];
                float Surface;
                Vector2 Flow;
                if (Volume != null && Volume.Footprint(X, Y, out Surface, out Flow) && Surface > Ground + 1.2f && !WaterVolume.UnderBed(Chunk.Heights, X, Y, Surface, Ground))
                {
                    return true;
                }
            }

            return false;
        }

        // The source with the changes of one route: the cut triangles removed, the extra links and the extra walkable surfaces added, as a bridge a spell laid down.
        static NavSourceGeometry WithLocalChanges(NavSourceGeometry Source, IList<NavCut> Cuts, IList<NavOffMeshLink> ExtraLinks, IList<NavTriangle> ExtraSurfaces)
        {
            bool HasCuts = Cuts != null && Cuts.Count > 0;
            bool HasLinks = ExtraLinks != null && ExtraLinks.Count > 0;
            bool HasSurfaces = ExtraSurfaces != null && ExtraSurfaces.Count > 0;
            if (Source == null || (!HasCuts && !HasLinks && !HasSurfaces))
            {
                return Source;
            }

            NavSourceGeometry Copy = new NavSourceGeometry();
            for (int T = 0; T < Source.Triangles.Count; T++)
            {
                NavTriangle Triangle = Source.Triangles[T];
                if (HasCuts)
                {
                    AddUncutGround(Triangle, Cuts, Copy.Triangles);
                }
                else
                {
                    Copy.Triangles.Add(Triangle);
                }
            }

            if (HasSurfaces)
            {
                Copy.Triangles.AddRange(ExtraSurfaces);
            }

            Copy.Links.AddRange(Source.Links);
            Copy.Blockers.AddRange(Source.Blockers);
            Copy.Trunks.AddRange(Source.Trunks);
            if (HasLinks)
            {
                Copy.Links.AddRange(ExtraLinks);
            }

            return Copy;
        }

        // Adds what the cuts leave of the ground triangle. One the edge of a barred area passes through is split until it is as fine as the mesh, so the ground right next to
        // the area stays.
        static void AddUncutGround(NavTriangle Triangle, IList<NavCut> Cuts, List<NavTriangle> ListGround)
        {
            if (IsSplit(Triangle, Cuts))
            {
                foreach (NavTriangle Quarter in Triangle.CreateQuarters())
                {
                    AddUncutGround(Quarter, Cuts, ListGround);
                }
            }
            else if (!Covered(Triangle, Cuts))
            {
                ListGround.Add(Triangle);
            }
        }

        static bool IsSplit(NavTriangle Triangle, IList<NavCut> Cuts)
        {
            foreach (NavCut GroundCut in Cuts)
            {
                if (GroundCut.SplitsGround(Triangle))
                {
                    return true;
                }
            }

            return false;
        }

        static bool Covered(NavTriangle Triangle, IList<NavCut> Cuts)
        {
            for (int C = 0; C < Cuts.Count; C++)
            {
                if (Cuts[C].Removes(Triangle))
                {
                    return true;
                }
            }

            return false;
        }

        static NavSourceGeometry WithoutSolids(NavSourceGeometry Source, IList<FurnitureItem> Furniture, IList<BuildingItem> Buildings, PlacedPiece Ignore, FurnitureItem OmittedObstacle)
        {
            bool HasFurniture = Furniture != null && Furniture.Count > 0;
            bool HasBuildings = Buildings != null && Buildings.Count > 0;
            if (Source == null || (!HasFurniture && !HasBuildings))
            {
                return Source;
            }

            NavSourceGeometry Open = new NavSourceGeometry();
            Open.Triangles.AddRange(Source.Triangles);
            Open.Links.AddRange(Source.Links);
            Open.Blockers.AddRange(Source.Blockers);
            Open.Trunks.AddRange(Source.Trunks);
            StructureWorld.Solids(Furniture, Buildings, Vector2.Zero, Open.Blockers, Ignore, OmittedObstacle);
            return Open;
        }

        internal static List<PathSegment> FindRaisedFloor(MapInfo Chunk, Vector3 Start, Vector3 Goal, TraversalCapabilities Body, PlacedPiece Ignore)
        {
            NavSourceGeometry Source = new NavSourceGeometry();
            if (Math.Abs(Start.Z - Goal.Z) > NavMeshLimits.CellHeight)
            {
                return new List<PathSegment>();
            }

            List<Structure> ListNearby = new List<Structure>();
            List<PieceGroup> ListGroups = new List<PieceGroup>();
            StructureWorld.Near(Chunk, Math.Min(Start.X, Goal.X), Math.Min(Start.Y, Goal.Y), Math.Max(Start.X, Goal.X), Math.Max(Start.Y, Goal.Y), ListNearby, ListGroups);
            bool SupportsStart = false;
            bool SupportsGoal = false;
            foreach (PieceGroup ActiveGroup in ListGroups)
            {
                foreach (BuildingItem ActiveBuilding in ActiveGroup.Buildings)
                {
                    foreach (BoxVolume ActiveSurface in ActiveBuilding.FloorSurfaces())
                    {
                        AddRaisedFloor(Source, ActiveSurface, ActiveGroup.Shift, Start, Goal, ref SupportsStart, ref SupportsGoal);
                    }
                    if (ActiveBuilding.WalkTriangleCount() > 0)
                    {
                        Vector3 Shift = ActiveGroup.Shift;
                        SupportsStart |= MathF.Abs(ActiveBuilding.WalkHeightAt(Start.X - Shift.X, Start.Y - Shift.Y) + Shift.Z - Goal.Z) <= NavMeshLimits.CellHeight;
                        SupportsGoal |= MathF.Abs(ActiveBuilding.WalkHeightAt(Goal.X - Shift.X, Goal.Y - Shift.Y) + Shift.Z - Goal.Z) <= NavMeshLimits.CellHeight;
                        foreach (PieceTriangle Triangle in ActiveBuilding.WalkTriangles())
                        {
                            if (MathF.Abs(Triangle.A.Z + Shift.Z - Goal.Z) <= NavMeshLimits.CellHeight)
                            {
                                Source.Triangles.Add(new NavTriangle(Triangle.A + Shift, Triangle.B + Shift, Triangle.C + Shift, NavArea.Ground));
                            }
                        }
                    }
                }

                StructureWorld.Solids(ActiveGroup.Furniture, ActiveGroup.Buildings, new Vector2(ActiveGroup.Shift.X, ActiveGroup.Shift.Y), Source.Blockers, Ignore, Body.OmittedObstacle);
            }

            if (!SupportsStart || !SupportsGoal)
            {
                return new List<PathSegment>();
            }

            if (Chunk.Kind == GroundKind.Heightmap)
            {
                return FindWithRoads(Source, Start, Goal, Body, RouteStyle.Direct, false, null, null, PhysicsManager.CharacterRadius);
            }
            return Find(Source, Start, Goal, Body, RouteStyle.Direct);
        }

        static void AddRaisedFloor(NavSourceGeometry Source, BoxVolume Surface, Vector3 Shift, Vector3 Start, Vector3 Goal, ref bool SupportsStart, ref bool SupportsGoal)
        {
            Surface.Position += Shift;
            Vector3 Center = Surface.Position + Vector3.UnitZ * Surface.Height;
            if (Math.Abs(Center.Z - Goal.Z) > NavMeshLimits.CellHeight)
            {
                return;
            }

            SupportsStart |= Surface.FootprintContains(Start.X, Start.Y);
            SupportsGoal |= Surface.FootprintContains(Goal.X, Goal.Y);
            AddWalkSurfaceTriangles(Source, Surface);
        }

        static void AddWalkSurfaceTriangles(NavSourceGeometry Source, BoxVolume Surface)
        {
            Vector3 Center = Surface.Position + Vector3.UnitZ * Surface.Height;
            float Cos = MathF.Cos(Surface.Angle);
            float Sin = MathF.Sin(Surface.Angle);
            Vector3 Along = new Vector3(Cos, Sin, 0f) * Surface.Width * 0.5f;
            Vector3 Across = new Vector3(-Sin, Cos, 0f) * Surface.Length * 0.5f;
            Vector3 A = Center - Along - Across;
            Vector3 B = Center - Along + Across;
            Vector3 C = Center + Along + Across;
            Vector3 D = Center + Along - Across;
            Source.Triangles.Add(new NavTriangle(A, B, C, NavArea.Ground));
            Source.Triangles.Add(new NavTriangle(A, C, D, NavArea.Ground));
        }

        public static List<PathSegment> Find(NavSourceGeometry Source, Vector3 Start, Vector3 Goal, TraversalCapabilities Body, RouteStyle Style, bool PreferOptionalLinks = false,
            float? RoadPreference = null)
        {
            return FindWithRoads(Source, Start, Goal, Body, Style, PreferOptionalLinks, RoadPreference, null);
        }

        static List<PathSegment> FindWithRoads(NavSourceGeometry Source, Vector3 Start, Vector3 Goal, TraversalCapabilities Body, RouteStyle Style, bool PreferOptionalLinks, float? RoadPreference,
            List<RoadTravel.RoadPatch> Roads, float BlockerRadius = NavMeshLimits.AgentRadius)
        {
            if (Source == null || Source.Triangles.Count == 0)
            {
                return new List<PathSegment>();
            }
        
        
            // Compare immutable snapshots as geometry lists and their elements are edited in place.
            lock (MeshCacheLock)
            {
                int Hash = GeometryHash(Source);
                CachedMesh Cached = null;
                for (int M = 0; M < MeshCache.Count; M++)
                {
                    if (MeshCache[M].Hash == Hash && MeshCache[M].BlockerRadius == BlockerRadius && SameGeometry(MeshCache[M].Source, Source))
                    {
                        Cached = MeshCache[M];
                        MeshCache.RemoveAt(M);
                        break;
                    }
                }
        
        
                if (Cached == null)
                {
                    Cached = new CachedMesh(Source, Hash, BlockerRadius);
                    MeshBuildCount++;
                    if (MeshCache.Count == MeshCacheCapacity)
                    {
                        MeshCache.RemoveAt(0);
                    }
                }
        
        
                MeshCache.Add(Cached);
                if (Cached.Mesh == null)
                {
                    return new List<PathSegment>();
                }
        
                List<PathSegment> ListDirect = Cached.Mesh.Find(Start, Goal, Body, Style, PreferOptionalLinks, RoadPreference);
                if (Roads == null)
                {
                    return ListDirect;
                }
                else
                {
                    return RoadTravel.Choose(ListDirect, Start, Goal, RoadPreference.Value, Roads, (From, To) => Cached.Mesh.Find(From, To, Body, Style, PreferOptionalLinks, RoadPreference));
                }
            }
        }
    }

    public class ChunkNavMesh
    {
        // No mesh is made of ground that is wider than this.
        public const int MostCells = 400;
        private const int LinkAreaBase = 20;
        private const int RecastWalkableArea = 63;
        private const float SnapHorizontal = 12f;
        private const float SnapVertical = 24f;
        // In cells. A looser outline cuts the corners of the walls, which people keep one cell away from.
        private const float MaxOutlineError = 0.6f;

        private readonly DtNavMesh NavMesh;
        private readonly DtNavMeshQuery Query;
        private readonly List<NavOffMeshLink> Links;

        private ChunkNavMesh(DtNavMesh NavMesh, List<NavOffMeshLink> Links)
        {
            this.NavMesh = NavMesh;
            this.Links = Links;
            Query = new DtNavMeshQuery(NavMesh);
        }

        public static ChunkNavMesh Bake(NavSourceGeometry Source, float BlockerRadius = NavMeshLimits.AgentRadius)
        {
            if (Source == null || Source.Triangles.Count == 0)
            {
                return null;
            }

            float[] ArrayVertices = new float[Source.Triangles.Count * 9];
            int[] ArrayFaces = new int[Source.Triangles.Count * 3];
            for (int T = 0; T < Source.Triangles.Count; T++)
            {
                NavTriangle Triangle = Source.Triangles[T];
                int First = T * 3;
                WriteVertex(ArrayVertices, First, Triangle.A);
                WriteVertex(ArrayVertices, First + 1, Triangle.B);
                WriteVertex(ArrayVertices, First + 2, Triangle.C);
                ArrayFaces[T * 3] = First;
                ArrayFaces[T * 3 + 1] = First + 1;
                ArrayFaces[T * 3 + 2] = First + 2;
            }

            RcSampleInputGeomProvider Geom = new RcSampleInputGeomProvider(ArrayVertices, ArrayFaces);
            MarkBlockers(Geom, Source.Blockers, BlockerRadius);
            MarkTrunks(Geom, Source.Trunks);
            for (int T = 0; T < Source.Triangles.Count; T++)
            {
                NavTriangle Triangle = Source.Triangles[T];
                if (Triangle.Area == NavArea.Ground)
                {
                    continue;
                }

                RcVec3f A = ToRecast(Triangle.A);
                RcVec3f B = ToRecast(Triangle.B);
                RcVec3f C = ToRecast(Triangle.C);
                float[] ArrayShape = new float[] { A.X, A.Y, A.Z, B.X, B.Y, B.Z, C.X, C.Y, C.Z };
                float MinY = Math.Min(A.Y, Math.Min(B.Y, C.Y)) - NavMeshLimits.CellHeight;
                float MaxY = Math.Max(A.Y, Math.Max(B.Y, C.Y)) + NavMeshLimits.CellHeight;
                Geom.AddConvexVolume(ArrayShape, MinY, MaxY, new RcAreaModification((int)Triangle.Area));
            }

            for (int L = 0; L < Source.Links.Count; L++)
            {
                NavOffMeshLink Link = Source.Links[L];
                int Area = LinkAreaBase + (int)Link.Kind;
                Geom.AddOffMeshConnection(ToRecast(Link.Start), ToRecast(Link.End), NavMeshLimits.AgentRadius, true, Area, FlagForArea(Area));
            }

            RcVec3f BoundsMin = Geom.GetMeshBoundsMin();
            RcVec3f BoundsMax = Geom.GetMeshBoundsMax();
            float Wide = BoundsMax.X - BoundsMin.X;
            float Deep = BoundsMax.Z - BoundsMin.Z;
            if (Wide > NavMeshLimits.CellSize * MostCells || Deep > NavMeshLimits.CellSize * MostCells)
            {
                return null;
            }

            int Border = RcConfig.CalcBorder(NavMeshLimits.AgentRadius, NavMeshLimits.CellSize);
            int SpanX = (int)Math.Ceiling((BoundsMax.X - BoundsMin.X) / NavMeshLimits.CellSize);
            int SpanZ = (int)Math.Ceiling((BoundsMax.Z - BoundsMin.Z) / NavMeshLimits.CellSize);
            int TileSize = Math.Max(16, Math.Max(SpanX, SpanZ) + Border * 2 + 4);
            RcConfig Config = new RcConfig(true, TileSize, TileSize, Border, RcPartition.WATERSHED, NavMeshLimits.CellSize, NavMeshLimits.CellHeight, NavMeshLimits.MaxWalkableSlope, NavMeshLimits.CrawlHeight, NavMeshLimits.AgentRadius, NavMeshLimits.AgentMaxClimb, 0f, 0f,
                NavMeshLimits.CellSize * 32f, MaxOutlineError, 6, 6f, 1f, true, false, true, new RcAreaModification((int)NavArea.Ground), true);

            RcBuilder Builder = new RcBuilder();
            DtNavMesh NavMesh = new DtNavMesh();
            DtNavMeshParams MeshParams = new DtNavMeshParams();
            MeshParams.orig = BoundsMin;
            MeshParams.tileWidth = TileSize * NavMeshLimits.CellSize;
            MeshParams.tileHeight = TileSize * NavMeshLimits.CellSize;
            MeshParams.maxTiles = 32;
            MeshParams.maxPolys = 8192;
            NavMesh.Init(MeshParams, 6);

            bool AddedTile = false;
            foreach (RcBuilderResult BuiltTile in Builder.BuildTiles(Geom, Config, false, true, 1, Task.Factory))
            {
                if (BuiltTile.Mesh == null)
                {
                    continue;
                }

                DtMeshData Data = BuildTile(Geom, BuiltTile, NavMeshLimits.CellSize, NavMeshLimits.CellHeight);
                if (Data == null)
                {
                    continue;
                }

                DtStatus Added = NavMesh.AddTile(Data, 0, 0, out long _);
                if (Added.Succeeded())
                {
                    AddedTile = true;
                }
            }

            if (!AddedTile)
            {
                return null;
            }

            List<NavOffMeshLink> ListLinks = new List<NavOffMeshLink>(Source.Links);
            return new ChunkNavMesh(NavMesh, ListLinks);
        }

        public List<PathSegment> Find(Vector3 Start, Vector3 Goal, TraversalCapabilities Body, RouteStyle Style, bool PreferOptionalLinks = false, float? RoadPreference = null)
        {
            // Covered and Flank need cover marks on the chunk. This mesh has none, so the short path is used.
            List<PathSegment> ListSegments = new List<PathSegment>();
            if (Body == null)
            {
                Body = new TraversalCapabilities();
            }

            DtQueryDefaultFilter Filter = new DtQueryDefaultFilter(IncludeFlags(Body), 0, AreaCosts(PreferOptionalLinks, RoadPreference));
            Filter.SetIncludeFlags(IncludeFlags(Body));
            RcVec3f Extents = new RcVec3f(SnapHorizontal, SnapVertical, SnapHorizontal);
            DtStatus StartFound = Query.FindNearestPoly(ToRecast(Start), Extents, Filter, out long StartRef, out RcVec3f StartOnMesh, out bool _);
            DtStatus GoalFound = Query.FindNearestPoly(ToRecast(Goal), Extents, Filter, out long GoalRef, out RcVec3f GoalOnMesh, out bool _);
            if (StartFound.Failed() || GoalFound.Failed() || StartRef == 0 || GoalRef == 0)
            {
                return ListSegments;
            }

            long[] ArrayPath = new long[256];
            DtStatus PathStatus = Query.FindPath(StartRef, GoalRef, StartOnMesh, GoalOnMesh, Filter, ArrayPath, out int PathCount, ArrayPath.Length);
            if (PathStatus.Failed() || PathStatus.IsPartial() || PathCount == 0)
            {
                return ListSegments;
            }

            DtStraightPath[] ArrayStraight = new DtStraightPath[256];
            DtStatus StraightStatus = Query.FindStraightPath(StartOnMesh, GoalOnMesh, ArrayPath, PathCount, ArrayStraight, out int StraightCount, ArrayStraight.Length, DtStraightPathOptions.DT_STRAIGHTPATH_ALL_CROSSINGS);
            if (StraightStatus.Failed() || StraightCount < 2)
            {
                return ListSegments;
            }

            Vector3 LinkFrom;
            Vector3 LinkTo;
            Traversal LinkKind;
            int LinkEdge = -1;
            if (TryOffMesh(ArrayPath, PathCount, out LinkFrom, out LinkTo, out LinkKind))
            {
                float Best = float.MaxValue;
                for (int S = 0; S < StraightCount - 1; S++)
                {
                    Vector3 EdgeStart = ToGame(ArrayStraight[S].pos);
                    Vector3 EdgeEnd = ToGame(ArrayStraight[S + 1].pos);
                    float Forward = Vector3.Distance(EdgeStart, LinkFrom) + Vector3.Distance(EdgeEnd, LinkTo);
                    float Backward = Vector3.Distance(EdgeStart, LinkTo) + Vector3.Distance(EdgeEnd, LinkFrom);
                    float Score;
                    if (Forward < Backward)
                    {
                        Score = Forward;
                    }
                    else
                    {
                        Score = Backward;
                    }
                    if (Score < Best)
                    {
                        Best = Score;
                        LinkEdge = S;
                    }
                }

                if (Best > NavMeshLimits.AgentRadius * 8f)
                {
                    LinkEdge = -1;
                }
            }

            List<Vector3> ListCurrent = new List<Vector3>();
            Traversal CurrentKind = Traversal.Walk;
            NavArea CurrentSurface = NavArea.Ground;
            Pose CurrentPose = Pose.Stand;
            for (int S = 0; S < StraightCount - 1; S++)
            {
                Vector3 From = ToGame(ArrayStraight[S].pos);
                Vector3 To = ToGame(ArrayStraight[S + 1].pos);
                if (IsOffMesh(ArrayStraight[S]) || S == LinkEdge)
                {
                    Traversal ChosenLink;
                    if (S == LinkEdge)
                    {
                        ChosenLink = LinkKind;
                    }
                    else
                    {
                        ChosenLink = MatchLink(From, To);
                    }
                    if (ChosenLink == Traversal.Ladder)
                    {
                        NavOffMeshLink Ladder = MatchedLink(From, To);
                        if (Ladder != null && Ladder.Kind == Traversal.Ladder)
                        {
                            Vector3 Entry = Ladder.Start;
                            Vector3 Exit = Ladder.End;
                            if (Vector3.DistanceSquared(From, Exit) < Vector3.DistanceSquared(From, Entry))
                            {
                                Entry = Ladder.End;
                                Exit = Ladder.Start;
                            }
                            Vector3 Crest = Entry;
                            Crest.Z = Exit.Z;
                            if (Entry.Z > Exit.Z)
                            {
                                Crest = Exit;
                                Crest.Z = Entry.Z;
                            }

                            // Step over the edge with both feet above the deck before crossing it.
                            AddSample(ListSegments, ref ListCurrent, ref CurrentKind, ref CurrentSurface, ref CurrentPose, Entry, ChosenLink, NavArea.Ground, Pose.Climb);
                            AddSample(ListSegments, ref ListCurrent, ref CurrentKind, ref CurrentSurface, ref CurrentPose, Crest, ChosenLink, NavArea.Ground, Pose.Climb);
                            AddSample(ListSegments, ref ListCurrent, ref CurrentKind, ref CurrentSurface, ref CurrentPose, Exit, ChosenLink, NavArea.Ground, Pose.Climb);
                            Flush(ListSegments, ListCurrent, CurrentKind, CurrentSurface, CurrentPose);
                            ListCurrent = new List<Vector3>();
                            continue;
                        }
                    }
                    AddSample(ListSegments, ref ListCurrent, ref CurrentKind, ref CurrentSurface, ref CurrentPose, From, ChosenLink, NavArea.Ground, TraversalPoses.For(ChosenLink));
                    AddSample(ListSegments, ref ListCurrent, ref CurrentKind, ref CurrentSurface, ref CurrentPose, To, ChosenLink, NavArea.Ground, TraversalPoses.For(ChosenLink));
                    continue;
                }

                float Length = Vector3.Distance(From, To);
                int Steps = (int)Math.Ceiling(Length / NavMeshLimits.CellSize);
                if (Steps < 1)
                {
                    Steps = 1;
                }

                for (int I = 0; I <= Steps; I++)
                {
                    Vector3 Point = Vector3.Lerp(From, To, I / (float)Steps);
                    // A point where the path crosses from one polygon to the next can lie a hair outside the polygon: it takes the height of the nearest point of its edge.
                    if (ArrayStraight[S].refs != 0 && Query.ClosestPointOnPoly(ArrayStraight[S].refs, ToRecast(Point), out RcVec3f SurfacePoint, out bool _).Succeeded())
                    {
                        Point.Z = SurfacePoint.Y;
                    }
                    Describe(AreaAt(ToRecast(Point), Filter), out Traversal Kind, out NavArea Surface);
                    AddSample(ListSegments, ref ListCurrent, ref CurrentKind, ref CurrentSurface, ref CurrentPose, Point, Kind, Surface, TraversalPoses.For(Kind));
                }
            }

            Flush(ListSegments, ListCurrent, CurrentKind, CurrentSurface, CurrentPose);
            return ListSegments;
        }

        private static DtMeshData BuildTile(RcSampleInputGeomProvider Geom, RcBuilderResult Result, float CellSize, float CellHeight)
        {
            RcPolyMesh PolyMesh = Result.Mesh;
            RcPolyMeshDetail DetailMesh = Result.MeshDetail;
            if (PolyMesh.flags != null)
            {
                for (int F = 0; F < PolyMesh.npolys; F++)
                {
                    PolyMesh.flags[F] = 1;
                }
            }

            DtNavMeshCreateParams Option = new DtNavMeshCreateParams();
            Option.verts = PolyMesh.verts;
            Option.vertCount = PolyMesh.nverts;
            Option.polys = PolyMesh.polys;
            Option.polyAreas = PolyMesh.areas;
            Option.polyFlags = PolyMesh.flags;
            Option.polyCount = PolyMesh.npolys;
            Option.nvp = PolyMesh.nvp;
            if (DetailMesh != null)
            {
                Option.detailMeshes = DetailMesh.meshes;
                Option.detailVerts = DetailMesh.verts;
                Option.detailVertsCount = DetailMesh.nverts;
                Option.detailTris = DetailMesh.tris;
                Option.detailTriCount = DetailMesh.ntris;
            }

            Option.walkableHeight = NavMeshLimits.CrawlHeight;
            Option.walkableRadius = NavMeshLimits.AgentRadius;
            Option.walkableClimb = NavMeshLimits.AgentMaxClimb;
            Option.bmin = PolyMesh.bmin;
            Option.bmax = PolyMesh.bmax;
            Option.cs = CellSize;
            Option.ch = CellHeight;
            Option.buildBvTree = true;
            Option.tileX = Result.TileX;
            Option.tileZ = Result.TileZ;

            List<RcOffMeshConnection> ListConnections = Geom.GetOffMeshConnections();
            Option.offMeshConCount = ListConnections.Count;
            Option.offMeshConVerts = new float[ListConnections.Count * 6];
            Option.offMeshConRad = new float[ListConnections.Count];
            Option.offMeshConDir = new int[ListConnections.Count];
            Option.offMeshConAreas = new int[ListConnections.Count];
            Option.offMeshConFlags = new int[ListConnections.Count];
            Option.offMeshConUserID = new int[ListConnections.Count];
            for (int C = 0; C < ListConnections.Count; C++)
            {
                RcOffMeshConnection Connection = ListConnections[C];
                for (int V = 0; V < 6; V++)
                {
                    Option.offMeshConVerts[C * 6 + V] = Connection.verts[V];
                }

                Option.offMeshConRad[C] = Connection.radius;
                if (Connection.bidir)
                {
                    Option.offMeshConDir[C] = 1;
                }
                else
                {
                    Option.offMeshConDir[C] = 0;
                }
                Option.offMeshConAreas[C] = Connection.area;
                Option.offMeshConFlags[C] = Connection.flags;
                Option.offMeshConUserID[C] = C;
            }

            DtMeshData Data = DtNavMeshBuilder.CreateNavMeshData(Option);
            if (Data == null)
            {
                return null;
            }

            for (int P = 0; P < Data.polys.Length; P++)
            {
                DtPoly Poly = Data.polys[P];
                int Area = Poly.GetArea();
                if (Area == RecastWalkableArea)
                {
                    Poly.SetArea((int)NavArea.Ground);
                    Area = (int)NavArea.Ground;
                }

                Poly.flags = FlagForArea(Area);
            }

            return Data;
        }

        private int AreaAt(RcVec3f Point, DtQueryDefaultFilter Filter)
        {
            DtStatus Found = Query.FindNearestPoly(Point, new RcVec3f(2f, 8f, 2f), Filter, out long PolyRef, out RcVec3f _, out bool _);
            if (Found.Failed() || PolyRef == 0)
            {
                return (int)NavArea.Ground;
            }

            DtStatus Read = NavMesh.GetTileAndPolyByRef(PolyRef, out DtMeshTile _, out DtPoly Poly);
            if (Read.Failed() || Poly == null)
            {
                return (int)NavArea.Ground;
            }

            return Poly.GetArea();
        }

        private bool TryOffMesh(long[] Path, int PathCount, out Vector3 From, out Vector3 To, out Traversal Kind)
        {
            From = Vector3.Zero;
            To = Vector3.Zero;
            Kind = Traversal.Jump;
            for (int P = 0; P < PathCount; P++)
            {
                DtStatus Read = NavMesh.GetTileAndPolyByRef(Path[P], out DtMeshTile _, out DtPoly Poly);
                if (Read.Failed() || Poly == null || Poly.GetPolyType() != DtPolyTypes.DT_POLYTYPE_OFFMESH_CONNECTION)
                {
                    continue;
                }

                Describe(Poly.GetArea(), out Kind, out NavArea _);
                if (Kind < Traversal.Jump)
                {
                    Kind = Traversal.Jump;
                }

                if (P > 0)
                {
                    RcVec3f StartPos = new RcVec3f();
                    RcVec3f EndPos = new RcVec3f();
                    DtStatus Ends = NavMesh.GetOffMeshConnectionPolyEndPoints(Path[P - 1], Path[P], ref StartPos, ref EndPos);
                    if (Ends.Succeeded())
                    {
                        From = ToGame(StartPos);
                        To = ToGame(EndPos);
                        Traversal Matched = MatchLink(From, To);
                        if (Matched != Traversal.Jump || Kind == Traversal.Jump)
                        {
                            Kind = Matched;
                        }

                        return true;
                    }
                }

                for (int L = 0; L < Links.Count; L++)
                {
                    if (Links[L].Kind == Kind || Links.Count == 1)
                    {
                        From = Links[L].Start;
                        To = Links[L].End;
                        Kind = Links[L].Kind;
                        return true;
                    }
                }
            }

            return false;
        }

        private Traversal MatchLink(Vector3 From, Vector3 To)
        {
            NavOffMeshLink Link = MatchedLink(From, To);
            if (Link != null)
            {
                return Link.Kind;
            }
            return Traversal.Jump;
        }

        private NavOffMeshLink MatchedLink(Vector3 From, Vector3 To)
        {
            float Limit = NavMeshLimits.AgentRadius * 4f;
            for (int L = 0; L < Links.Count; L++)
            {
                NavOffMeshLink Link = Links[L];
                bool Forward = Vector3.Distance(Link.Start, From) <= Limit && Vector3.Distance(Link.End, To) <= Limit;
                bool Backward = Vector3.Distance(Link.Start, To) <= Limit && Vector3.Distance(Link.End, From) <= Limit;
                if (Forward || Backward)
                {
                    return Link;
                }
            }

            return null;
        }

        private static void Describe(int AreaId, out Traversal Kind, out NavArea Surface)
        {
            if (AreaId == RecastWalkableArea)
            {
                AreaId = (int)NavArea.Ground;
            }

            if (AreaId >= LinkAreaBase)
            {
                Kind = (Traversal)(AreaId - LinkAreaBase);
                Surface = NavArea.Ground;
                return;
            }

            if (AreaId < (int)NavArea.Ground || AreaId > (int)NavArea.PavedRoad)
            {
                Kind = Traversal.Walk;
                Surface = NavArea.Ground;
                return;
            }

            Surface = (NavArea)AreaId;
            if (Surface == NavArea.Crouch)
            {
                Kind = Traversal.Crouch;
            }
            else if (Surface == NavArea.Crawl)
            {
                Kind = Traversal.Crawl;
            }
            else if (Surface == NavArea.DeepWater)
            {
                Kind = Traversal.Swim;
            }
            else
            {
                Kind = Traversal.Walk;
            }
        }

        private static float[] AreaCosts(bool PreferOptionalLinks, float? RoadPreference)
        {
            float[] ArrayCosts = new float[64];
            for (int C = 0; C < ArrayCosts.Length; C++)
            {
                ArrayCosts[C] = 1f;
            }
        
        
            if (RoadPreference.HasValue)
            {
                if (float.IsNaN(RoadPreference.Value) || float.IsInfinity(RoadPreference.Value) || RoadPreference.Value < -1f || RoadPreference.Value > 1f)
                {
                    throw new ArgumentOutOfRangeException(nameof(RoadPreference));
                }
        
                float Preference = (float)Math.Pow(2d, RoadPreference.Value);
                float Scale = Math.Max(1f, 1.3f * Preference);
                for (int C = 0; C < ArrayCosts.Length; C++)
                {
                    ArrayCosts[C] *= Scale;
                }
        
                ArrayCosts[(int)NavArea.DirtRoad] = Scale / (1.1f * Preference);
                ArrayCosts[(int)NavArea.GravelRoad] = Scale / (1.2f * Preference);
                ArrayCosts[(int)NavArea.PavedRoad] = Scale / (1.3f * Preference);
            }
        
        
            if (PreferOptionalLinks)
            {
                return ArrayCosts;
            }
        
        
            // Optional links stay available, but a ground route wins unless the link is much shorter.
            ArrayCosts[LinkAreaBase + (int)Traversal.Leap] *= 3f;
            ArrayCosts[LinkAreaBase + (int)Traversal.LeapOver] *= 3f;
            ArrayCosts[LinkAreaBase + (int)Traversal.JumpPad] *= 3f;
            ArrayCosts[LinkAreaBase + (int)Traversal.WallRun] *= 3f;
            return ArrayCosts;
        }

        private static int IncludeFlags(TraversalCapabilities Body)
        {
            int Flags = 0;
            if (Body.CanWalk || Body.CanRun || Body.CanSlide)
            {
                Flags |= FlagForArea((int)NavArea.Ground);
                Flags |= FlagForArea((int)NavArea.Slope);
                Flags |= FlagForArea((int)NavArea.ShallowWater);
            }

            if (Body.CanCrouch)
            {
                Flags |= FlagForArea((int)NavArea.Crouch);
            }

            if (Body.CanCrawl)
            {
                Flags |= FlagForArea((int)NavArea.Crawl);
            }

            if (Body.CanSwim)
            {
                Flags |= FlagForArea((int)NavArea.DeepWater);
            }

            if (Body.CanJump)
            {
                Flags |= FlagForArea(LinkAreaBase + (int)Traversal.Jump);
            }

            if (Body.CanLeap)
            {
                Flags |= FlagForArea(LinkAreaBase + (int)Traversal.Leap);
            }

            if (Body.CanLeapOver)
            {
                Flags |= FlagForArea(LinkAreaBase + (int)Traversal.LeapOver);
            }

            if (Body.CanJumpPad)
            {
                Flags |= FlagForArea(LinkAreaBase + (int)Traversal.JumpPad);
            }

            if (Body.CanLadder)
            {
                Flags |= FlagForArea(LinkAreaBase + (int)Traversal.Ladder);
            }

            if (Body.CanRope)
            {
                Flags |= FlagForArea(LinkAreaBase + (int)Traversal.Rope);
            }

            if (Body.CanWallRun)
            {
                Flags |= FlagForArea(LinkAreaBase + (int)Traversal.WallRun);
            }

            if (Body.CanWallClimb)
            {
                Flags |= FlagForArea(LinkAreaBase + (int)Traversal.WallClimb);
            }

            if (Body.CanLedgeClimb)
            {
                Flags |= FlagForArea(LinkAreaBase + (int)Traversal.LedgeClimb);
            }

            return Flags;
        }

        private static int FlagForArea(int AreaId)
        {
            if (AreaId >= (int)NavArea.DirtRoad && AreaId <= (int)NavArea.PavedRoad)
            {
                return 1 << (int)NavArea.Ground;
            }
        
            if (AreaId == RecastWalkableArea)
            {
                AreaId = (int)NavArea.Ground;
            }
        
        
            if (AreaId >= (int)NavArea.Ground && AreaId <= (int)NavArea.DeepWater)
            {
                return 1 << AreaId;
            }
        
        
            if (AreaId >= LinkAreaBase)
            {
                int LinkIndex = AreaId - LinkAreaBase - (int)Traversal.Jump;
                if (LinkIndex >= 0 && LinkIndex < 9)
                {
                    return 1 << (7 + LinkIndex);
                }
            }
        
        
            return 0;
        }

        private static void AddSample(List<PathSegment> Segments, ref List<Vector3> Current, ref Traversal CurrentKind, ref NavArea CurrentSurface, ref Pose CurrentPose, Vector3 Point, Traversal Kind,
            NavArea Surface, Pose RequiredPose)
        {
            if (Current.Count > 0 && (Kind != CurrentKind || Surface != CurrentSurface))
            {
                Current.Add(Point);
                Flush(Segments, Current, CurrentKind, CurrentSurface, CurrentPose);
                Current = new List<Vector3>();
            }

            if (Current.Count > 0 && Vector3.Distance(Current[Current.Count - 1], Point) < 0.01f)
            {
                return;
            }

            CurrentKind = Kind;
            CurrentSurface = Surface;
            CurrentPose = RequiredPose;
            Current.Add(Point);
        }

        private static void Flush(List<PathSegment> Segments, List<Vector3> Current, Traversal Kind, NavArea Surface, Pose RequiredPose)
        {
            if (Current.Count < 2)
            {
                return;
            }

            PathSegment Segment = new PathSegment();
            Segment.Polyline = Current;
            Segment.Kind = Kind;
            Segment.Surface = Surface;
            Segment.RequiredPose = RequiredPose;
            Segments.Add(Segment);
        }

        private static bool IsOffMesh(DtStraightPath Corner)
        {
            return (Corner.flags & DtStraightPathFlags.DT_STRAIGHTPATH_OFFMESH_CONNECTION) != 0;
        }

        private static void MarkTrunks(RcSampleInputGeomProvider Geom, List<TreeTrunk> Trunks)
        {
            foreach (TreeTrunk Trunk in Trunks)
            {
                Vector2[] Outline = Trunk.WalkingFootprint();
                if (Outline.Length < 3)
                {
                    continue;
                }

                BoundingBox Bounds = Trunk.Bounds();
                float[] ArrayShape = new float[Outline.Length * 3];
                for (int P = 0; P < Outline.Length; P++)
                {
                    ArrayShape[P * 3] = Outline[P].X;
                    ArrayShape[P * 3 + 1] = Bounds.Min.Y;
                    ArrayShape[P * 3 + 2] = Outline[P].Y;
                }
                Geom.AddConvexVolume(ArrayShape, Bounds.Min.Y - NavMeshLimits.CellHeight, Bounds.Max.Y + NavMeshLimits.CellHeight, new RcAreaModification(0));
            }
        }

        private static void MarkBlockers(RcSampleInputGeomProvider Geom, List<BoxVolume> Blockers, float BlockerRadius)
        {
            if (Geom == null || Blockers == null)
            {
                return;
            }

            for (int B = 0; B < Blockers.Count; B++)
            {
                BoxVolume Box = Blockers[B];
                float HalfW = Box.Width * 0.5f + BlockerRadius;
                float HalfL = Box.Length * 0.5f + BlockerRadius;
                float C = (float)Math.Cos(Box.Angle);
                float S = (float)Math.Sin(Box.Angle);
                float[] ArrayShape = new float[12];
                WriteCorner(ArrayShape, 0, Box, -HalfW, -HalfL, C, S);
                WriteCorner(ArrayShape, 3, Box, HalfW, -HalfL, C, S);
                WriteCorner(ArrayShape, 6, Box, HalfW, HalfL, C, S);
                WriteCorner(ArrayShape, 9, Box, -HalfW, HalfL, C, S);
                float Bottom = Box.Position.Z - NavMeshLimits.CellHeight;
                float Top = Box.Position.Z + Math.Max(Box.Height, NavMeshLimits.CellHeight) + NavMeshLimits.CellHeight;
                Geom.AddConvexVolume(ArrayShape, Bottom, Top, new RcAreaModification(0));
            }
        }

        private static void WriteCorner(float[] Shape, int Offset, BoxVolume Box, float Along, float Across, float C, float S)
        {
            RcVec3f Point = ToRecast(new Vector3(Box.Position.X + Along * C - Across * S, Box.Position.Y + Along * S + Across * C, Box.Position.Z));
            Shape[Offset] = Point.X;
            Shape[Offset + 1] = Point.Y;
            Shape[Offset + 2] = Point.Z;
        }

        private static void WriteVertex(float[] Vertices, int VertexIndex, Vector3 Game)
        {
            RcVec3f Recast = ToRecast(Game);
            int Offset = VertexIndex * 3;
            Vertices[Offset] = Recast.X;
            Vertices[Offset + 1] = Recast.Y;
            Vertices[Offset + 2] = Recast.Z;
        }

        private static RcVec3f ToRecast(Vector3 Game)
        {
            return new RcVec3f(Game.X, Game.Z, Game.Y);
        }

        private static Vector3 ToGame(RcVec3f Recast)
        {
            return new Vector3(Recast.X, Recast.Z, Recast.Y);
        }
    }
}
