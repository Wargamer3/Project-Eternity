using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using DotRecast.Core.Numerics;
using DotRecast.Detour;
using DotRecast.Recast;
using DotRecast.Recast.Geom;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class LocalPathQuery
    {
        const float NearSolids = 16f;
        const float AcrossReach = 48f;
        // The way round inside a building wider than this can be too far to be worth the ground between.
        const float WidestHouse = 20f * PracticeMath.UnitsPerMeter;
        const int MeshCacheCapacity = 8;
        static readonly object MeshCacheLock;
        static readonly List<CachedMesh> MeshCache;
        // The last ground apart from the world a route was looked for on, or null.
        static SharedPathMesh ApartPaths;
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

        // Cuts, ExtraLinks and ExtraSurfaces are what the route changes on the ground for itself alone, and Ignore the piece that doesn't stop it. All can be null.
        public static List<PathSegment> Find(MapInfo Chunk, Vector3 Start, Vector3 Goal, TraversalCapabilities Body, RouteStyle Style, bool PreferOptionalLinks = false, IList<NavCut> Cuts = null,
            IList<NavOffMeshLink> ExtraLinks = null, PlacedPiece Ignore = null, float RoadPreference = 0f, FurnitureItem OpeningDoor = null, IList<NavTriangle> ExtraSurfaces = null)
        {
            if (Chunk != null && Chunk.Kind == GroundKind.Grid && Chunk.MapMapContainer != null && Chunk.MapMapContainer.ActiveMap is LifeSimMap Grid)
            {
                return Find(Grid, Start, Goal, Body, Style, PreferOptionalLinks, Cuts, ExtraLinks, null, null, Ignore, RoadPreference, OpeningDoor, ExtraSurfaces);
            }

            if (!PathWorld.HasLand(Chunk))
            {
                return new List<PathSegment>();
            }

            if (Vector3.Distance(Start, Goal) > LongRoute.LongestLeg)
            {
                return LongRoute.Find(new WideTrail(Chunk, Goal, Body, Style, PreferOptionalLinks, RoadPreference, Cuts, ExtraLinks, ExtraSurfaces, Ignore), Start);
            }

            return FindShort(Chunk, Start, Goal, Body, Style, PreferOptionalLinks, Cuts, ExtraLinks, Ignore, RoadPreference, OpeningDoor, ExtraSurfaces);
        }

        // A route short enough to look at every place it can go.
        public static List<PathSegment> FindShort(MapInfo Chunk, Vector3 Start, Vector3 Goal, TraversalCapabilities Body, RouteStyle Style, bool PreferOptionalLinks, IList<NavCut> Cuts,
            IList<NavOffMeshLink> ExtraLinks, PlacedPiece Ignore, float RoadPreference, FurnitureItem OpeningDoor, IList<NavTriangle> ExtraSurfaces)
        {
            FurnitureItem OmittedObstacle = null;
            if (Body != null)
            {
                OmittedObstacle = Body.OmittedObstacle;
            }

            List<NavCut> ListCut = GetCutsAround(Start, Cuts);
            float MinX;
            float MinY;
            float MaxX;
            float MaxY;
            GetSearchArea(Chunk, Start, Goal, ListCut, out MinX, out MinY, out MaxX, out MaxY);
            PathSearchArea Area = new PathSearchArea(Chunk, MinX, MinY, MaxX, MaxY);
            SharedPathMesh Paths = GetMesh(Chunk);
            Paths.MakeReady(Chunk, Area);
            List<RoadTravel.RoadPatch> ListRoad = null;
            if (RoadTravel.IsNearby(Chunk, Start))
            {
                ListRoad = CollectRoads(Chunk, MinX, MinY, MaxX, MaxY);
            }

            PathOwnChanges Changes = new PathOwnChanges(Chunk, ListCut, ExtraLinks, ExtraSurfaces, Ignore, OmittedObstacle, OpeningDoor);
            if (Changes.IsEmpty())
            {
                Paths.HideChanges();
            }
            else
            {
                Paths.ShowChanges(Changes, Area);
            }

            List<PathSegment> ListSegment = FindShared(Paths, Chunk, Start, Goal, Area, Body, Style, PreferOptionalLinks, RoadPreference, ListRoad);
            while (Paths.ShowChangesUnder(Chunk, ListSegment))
            {
                ListSegment = FindShared(Paths, Chunk, Start, Goal, Area, Body, Style, PreferOptionalLinks, RoadPreference, ListRoad);
            }

            return ListSegment;
        }

        // The mesh of the world, or that of the ground apart from it the chunk is.
        public static SharedPathMesh GetMesh(MapInfo Chunk)
        {
            if (ChunkCross.Maps != null && ChunkCross.Maps.Contains(Chunk))
            {
                return WorldStream.Paths;
            }

            if (ApartPaths == null || ApartPaths.World.ApartChunk != Chunk)
            {
                ApartPaths = new SharedPathMesh(new PathWorld(Chunk));
            }

            return ApartPaths;
        }

        public static void ForgetApartGround()
        {
            ApartPaths = null;
        }

        // The route on the shared mesh, with the roads to choose from when the walker starts near one, or null.
        static List<PathSegment> FindShared(SharedPathMesh Paths, MapInfo Chunk, Vector3 Start, Vector3 Goal, PathSearchArea Area, TraversalCapabilities Body, RouteStyle Style, bool PreferOptionalLinks,
            float RoadPreference, List<RoadTravel.RoadPatch> Roads)
        {
            if (Roads == null)
            {
                return Paths.Find(Chunk, Start, Goal, Area, Body, Style, PreferOptionalLinks, null);
            }

            List<PathSegment> ListDirect = Paths.Find(Chunk, Start, Goal, Area, Body, Style, PreferOptionalLinks, RoadPreference);
            return RoadTravel.Choose(ListDirect, Start, Goal, RoadPreference, Roads, (From, To) => Paths.Find(Chunk, From, To, Area, Body, Style, PreferOptionalLinks, RoadPreference));
        }

        // The cuts but for the circles the walker stands in: those stay open, for it to leave.
        static List<NavCut> GetCutsAround(Vector3 WalkerPosition, IList<NavCut> Cuts)
        {
            List<NavCut> ListCut = new List<NavCut>();
            if (Cuts == null)
            {
                return ListCut;
            }

            foreach (NavCut GroundCut in Cuts)
            {
                bool IsCircle = GroundCut.BarredArea == null && !GroundCut.IsUnderCeiling;
                if (!IsCircle || !GroundCut.IsInCircle(WalkerPosition))
                {
                    ListCut.Add(GroundCut);
                }
            }

            return ListCut;
        }

        // The ground a route is looked for in, around its start and its goal, in the space of the chunk.
        static void GetSearchArea(MapInfo Chunk, Vector3 Start, Vector3 Goal, IList<NavCut> Cuts, out float MinX, out float MinY, out float MaxX, out float MaxY)
        {
            MinX = Math.Min(Start.X, Goal.X) - AcrossReach;
            MinY = Math.Min(Start.Y, Goal.Y) - AcrossReach;
            MaxX = Math.Max(Start.X, Goal.X) + AcrossReach;
            MaxY = Math.Max(Start.Y, Goal.Y) + AcrossReach;
            IncludeHouse(Chunk, Start, ref MinX, ref MinY, ref MaxX, ref MaxY);
            IncludeHouse(Chunk, Goal, ref MinX, ref MinY, ref MaxX, ref MaxY);
            if (Cuts != null)
            {
                foreach (NavCut GroundCut in Cuts)
                {
                    IncludeWayAround(GroundCut.BarredArea, ref MinX, ref MinY, ref MaxX, ref MaxY);
                }
            }
        }

        // Grows the ground a route is looked for in past a barred area that reaches into it. Null for a cut one walks around in a step.
        static void IncludeWayAround(SpellDamageArea BarredArea, ref float MinX, ref float MinY, ref float MaxX, ref float MaxY)
        {
            if (BarredArea == null)
            {
                return;
            }

            float Reach = BarredArea.Size + BarredArea.HalfWidth;
            Vector3 Middle = BarredArea.Origin;
            if (Middle.X + Reach < MinX || Middle.X - Reach > MaxX || Middle.Y + Reach < MinY || Middle.Y - Reach > MaxY)
            {
                return;
            }

            MinX = Math.Min(MinX, Middle.X - Reach - AcrossReach);
            MinY = Math.Min(MinY, Middle.Y - Reach - AcrossReach);
            MaxX = Math.Max(MaxX, Middle.X + Reach + AcrossReach);
            MaxY = Math.Max(MaxY, Middle.Y + Reach + AcrossReach);
        }

        // The roads of the area, those of the other chunks too when it goes past the edge of this one.
        static List<RoadTravel.RoadPatch> CollectRoads(MapInfo Chunk, float MinX, float MinY, float MaxX, float MaxY)
        {
            List<RoadTravel.RoadPatch> ListRoad = RoadTravel.Collect(Chunk, MinX, MinY, MaxX, MaxY);
            bool Across = ChunkCross.Outside(Chunk, MinX, MinY) || ChunkCross.Outside(Chunk, MaxX, MaxY);
            if (!Across)
            {
                return ListRoad;
            }

            foreach (MapInfo ActiveChunk in GetMesh(Chunk).World.GetChunks())
            {
                if (ActiveChunk == null || ActiveChunk == Chunk)
                {
                    continue;
                }

                Vector2 Shift = StructureWorld.Between(ActiveChunk, Chunk);
                if (Shift.X > MaxX || Shift.Y > MaxY || Shift.X + ActiveChunk.MapMapContainer.SpanX < MinX || Shift.Y + ActiveChunk.MapMapContainer.SpanY < MinY)
                {
                    continue;
                }

                // The roads that belong to a building of the same world are already there: every chunk knows all of them.
                if (ActiveChunk.Structures == Chunk.Structures)
                {
                    RoadTravel.AddRoads(ActiveChunk.LooseBuildings, new Vector3(Shift, 0f), ListRoad);
                }
                else
                {
                    foreach (RoadTravel.RoadPatch ActivePatch in RoadTravel.Collect(ActiveChunk, MinX - Shift.X, MinY - Shift.Y, MaxX - Shift.X, MaxY - Shift.Y))
                    {
                        RoadTravel.RoadPatch Patch = ActivePatch;
                        Patch.Box.Position += new Vector3(Shift, 0f);
                        ListRoad.Add(Patch);
                    }
                }
            }

            return ListRoad;
        }

        // Grows the ground a route is looked for in to the whole house around this point, with room to walk around it and to the foot of a ladder against its wall.
        static void IncludeHouse(MapInfo Chunk, Vector3 Point, ref float MinX, ref float MinY, ref float MaxX, ref float MaxY)
        {
            if (Chunk.Structures == null)
            {
                return;
            }

            Vector2 Origin = StructureWorld.OriginOf(Chunk);
            Vector2 Place = Origin + new Vector2(Point.X, Point.Y);
            List<Structure> ListHouse = new List<Structure>();
            Chunk.Structures.Overlapping(Place.X, Place.Y, Place.X, Place.Y, ListHouse);
            foreach (Structure House in ListHouse)
            {
                BoundingBox Bounds = House.Bounds;
                if (Math.Max(Bounds.Max.X - Bounds.Min.X, Bounds.Max.Y - Bounds.Min.Y) > WidestHouse)
                {
                    continue;
                }

                MinX = Math.Min(MinX, Bounds.Min.X - Origin.X - AcrossReach);
                MinY = Math.Min(MinY, Bounds.Min.Y - Origin.Y - AcrossReach);
                MaxX = Math.Max(MaxX, Bounds.Max.X - Origin.X + AcrossReach);
                MaxY = Math.Max(MaxY, Bounds.Max.Y - Origin.Y + AcrossReach);
            }
        }

        // What the path search walks over in a chunk, for the editor's walk overlay: the ground triangles with their road and water kinds,
        // the climb links, and the blockers and trunks within the window, all chunk-local.
        public static NavSourceGeometry GetWalkSource(MapInfo Chunk, float MinX, float MinY, float MaxX, float MaxY)
        {
            NavSourceGeometry Source = new PathChunkGround(Chunk).Ground;
            StructureWorld.StructureSolidsWithin(Chunk, MinX, MinY, MaxX, MaxY, Source.Blockers);
            return Source;
        }

        // What can be walked on in the chunk, with its trees and the pieces that belong to no building, for the shared mesh.
        // ListLandTriangle is the land alone, as CreateLand gives it. It is left as it is.
        public static NavSourceGeometry CreateChunkGround(MapInfo Chunk, List<NavTriangle> ListLandTriangle)
        {
            NavSourceGeometry Source = new NavSourceGeometry();
            Source.Triangles.AddRange(ListLandTriangle);
            if (HasLand(Chunk))
            {
                AddGroundConnectedSurfaces(Chunk, Source);
            }

            RoadTravel.Mark(Chunk, Source);
            StructureWorld.Solids(Chunk.LooseFurniture, Chunk.LooseBuildings, Vector2.Zero, Source.Blockers);
            ForestScatter.Collect(Chunk, Source.Blockers, Source.Trunks);
            return Source;
        }

        static NavSourceGeometry FromHeights(MapInfo Chunk)
        {
            NavSourceGeometry Geometry = new NavSourceGeometry();
            if (!HasLand(Chunk))
            {
                return Geometry;
            }

            AddLand(Chunk, RoadTravel.FordBeds(Chunk), Geometry);
            AddGroundConnectedSurfaces(Chunk, Geometry);
            return Geometry;
        }

        // What can be walked on in the chunk before anything stands there: its slopes, without what lies under the water but for the beds of the fords.
        public static List<NavTriangle> CreateLand(MapInfo Chunk, List<BoxVolume> ListFordBeds)
        {
            NavSourceGeometry Land = new NavSourceGeometry();
            if (HasLand(Chunk))
            {
                AddLand(Chunk, ListFordBeds, Land);
            }

            return Land.Triangles;
        }

        static bool HasLand(MapInfo Chunk)
        {
            if (Chunk == null)
            {
                return false;
            }

            HeightField Field = Chunk.Heights;
            return Field != null && Field.Heights != null && Field.Spacing > 0.01f && Field.SamplesX >= 2 && Field.SamplesZ >= 2;
        }

        static void AddLand(MapInfo Chunk, List<BoxVolume> ListFordBeds, NavSourceGeometry Geometry)
        {
            HeightField Field = Chunk.Heights;
            if (Field.Excavation != null && Field.Excavation.ListCuts.Count > 0)
            {
                for (int P = 0; P < Field.PhysicsIndices.Length; P += 3)
                {
                    Vector3 A = Field.PhysicsVertices[Field.PhysicsIndices[P]];
                    Vector3 B = Field.PhysicsVertices[Field.PhysicsIndices[P + 1]];
                    Vector3 C = Field.PhysicsVertices[Field.PhysicsIndices[P + 2]];
                    Vector3 Center = (A + B + C) / 3f;
                    if (IsFlooded(Chunk, Center.X, Center.Z, Center.Y))
                    {
                        RoadTravel.AddFordBed(Chunk, ListFordBeds, Geometry, new Vector3(A.X, A.Z, A.Y), new Vector3(B.X, B.Z, B.Y), new Vector3(C.X, C.Z, C.Y));
                        continue;
                    }
                    Geometry.Triangles.Add(new NavTriangle(new Vector3(A.X, A.Z, A.Y), new Vector3(B.X, B.Z, B.Y), new Vector3(C.X, C.Z, C.Y), NavArea.Ground));
                }
                return;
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
                    if (IsFlooded(Chunk, (X + X1) * 0.5f, (Y + Y1) * 0.5f, Mid))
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
                    if (Link != null && HoldsLadder(Chunk, Ladder, Link, Group.Shift))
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

        // A ladder counts on one chunk alone: the one its foot stands on, or its own when its building doesn't reach that far.
        static bool HoldsLadder(MapInfo Chunk, FurnitureItem Ladder, NavOffMeshLink Link, Vector3 Shift)
        {
            if (!ChunkCross.Outside(Chunk, Link.Start.X, Link.Start.Y))
            {
                return true;
            }

            Vector3 LadderPosition = Ladder.Position + Shift;
            if (ChunkCross.Outside(Chunk, LadderPosition.X, LadderPosition.Y))
            {
                return false;
            }

            Vector2 Foot = StructureWorld.OriginOf(Chunk) + new Vector2(Link.Start.X, Link.Start.Y);
            MapInfo FootChunk = ChunkCross.At(Foot.X, Foot.Y);
            if (Ladder.Structure == null || FootChunk == null)
            {
                return true;
            }

            Vector2 FootCorner = StructureWorld.OriginOf(FootChunk);
            BoundingBox Bounds = Ladder.Structure.Bounds;
            return Bounds.Max.X < FootCorner.X || Bounds.Max.Y < FootCorner.Y || Bounds.Min.X > FootCorner.X + FootChunk.MapMapContainer.SpanX
                || Bounds.Min.Y > FootCorner.Y + FootChunk.MapMapContainer.SpanY;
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

        public static bool IsFlooded(MapInfo Chunk, float X, float Y, float Ground)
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

        // Adds what the cuts leave of the ground triangle. One the edge of a circle or of a barred area passes through is split until it is as fine as the mesh, so the ground right next to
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

        // Whether the cuts take all or a part of the triangle away.
        public static bool IsCut(NavTriangle Triangle, IList<NavCut> Cuts)
        {
            return IsSplit(Triangle, Cuts) || Covered(Triangle, Cuts);
        }

        public static bool IsSplit(NavTriangle Triangle, IList<NavCut> Cuts)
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
        // As far as from the middle of a wide table to the ground beside it.
        private const float SnapOutOfPiece = 36f;
        private const float SnapVertical = 24f;
        private const float EdgeTolerance = .5f;
        // In cells. A looser outline cuts the corners of the walls, which people keep one cell away from.
        private const float MaxOutlineError = 0.6f;
        // The most polygons a route goes through.
        private const int LongestPath = 1024;

        private readonly DtNavMesh NavMesh;
        private readonly DtNavMeshQuery Query;
        private readonly List<NavOffMeshLink> Links;
        // How many of the links, the first ones, are there for one route only.
        private int OwnLinkCount;

        public ChunkNavMesh(DtNavMesh NavMesh, List<NavOffMeshLink> Links)
        {
            this.NavMesh = NavMesh;
            this.Links = Links;
            Query = new DtNavMeshQuery(NavMesh);
        }

        // The links of one route, in place of those of the last one.
        public void ShowOwnLinks(List<NavOffMeshLink> ListOwnLink)
        {
            Links.RemoveRange(0, OwnLinkCount);
            Links.InsertRange(0, ListOwnLink);
            OwnLinkCount = ListOwnLink.Count;
        }

        public static ChunkNavMesh Bake(NavSourceGeometry Source, float BlockerRadius = NavMeshLimits.AgentRadius)
        {
            if (Source == null || Source.Triangles.Count == 0)
            {
                return null;
            }

            RcSampleInputGeomProvider Geom = CreateGround(Source, BlockerRadius);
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
            RcConfig Config = CreateConfig(TileSize);

            DtNavMesh NavMesh = new DtNavMesh();
            DtNavMeshParams MeshParams = new DtNavMeshParams();
            MeshParams.orig = BoundsMin;
            MeshParams.tileWidth = TileSize * NavMeshLimits.CellSize;
            MeshParams.tileHeight = TileSize * NavMeshLimits.CellSize;
            MeshParams.maxTiles = 32;
            MeshParams.maxPolys = 8192;
            NavMesh.Init(MeshParams, 6);

            RcBuilderResult BuiltTile = WalkableMeshBuilder.Build(Geom, Config);
            DtMeshData Data = BuildTile(Geom, BuiltTile, NavMeshLimits.CellSize, NavMeshLimits.CellHeight);
            if (Data == null || !NavMesh.AddTile(Data, 0, 0, out long _).Succeeded())
            {
                return null;
            }

            List<NavOffMeshLink> ListLinks = new List<NavOffMeshLink>(Source.Links);
            return new ChunkNavMesh(NavMesh, ListLinks);
        }

        // SideCells is the width of the mesh, without its border.
        public static RcConfig CreateConfig(int SideCells)
        {
            int Border = RcConfig.CalcBorder(NavMeshLimits.AgentRadius, NavMeshLimits.CellSize);
            return new RcConfig(true, SideCells, SideCells, Border, RcPartition.WATERSHED, NavMeshLimits.CellSize, NavMeshLimits.CellHeight, NavMeshLimits.MaxWalkableSlope, NavMeshLimits.CrawlHeight, NavMeshLimits.AgentRadius, NavMeshLimits.AgentMaxClimb, 0f, 0f,
                NavMeshLimits.CellSize * 32f, MaxOutlineError, 6, 6f, 1f, true, false, true, new RcAreaModification((int)NavArea.Ground), true);
        }

        // The ground with everything that stands on it, as Recast reads it.
        public static RcSampleInputGeomProvider CreateGround(NavSourceGeometry Source, float BlockerRadius)
        {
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

            return Geom;
        }

        public List<PathSegment> Find(Vector3 Start, Vector3 Goal, TraversalCapabilities Body, RouteStyle Style, bool PreferOptionalLinks = false, float? RoadPreference = null)
        {
            return Find(Start, Goal, Body, Style, PreferOptionalLinks, RoadPreference, null);
        }

        // Gives the point the height of the walkable ground it is over. False when it is over none.
        public bool PutOnGround(ref Vector3 Point)
        {
            DtQueryDefaultFilter Filter = new DtQueryDefaultFilter(IncludeFlags(new TraversalCapabilities()), 0, AreaCosts(false, null));
            RcVec3f Extents = new RcVec3f(NavMeshLimits.CellSize, SnapVertical, NavMeshLimits.CellSize);
            long GroundRef;
            RcVec3f PointOnMesh;
            Query.FindNearestPoly(ToRecast(Point), Extents, Filter, out GroundRef, out PointOnMesh, out _);
            // A point where two tiles meet can lie a hair outside both of them.
            if (GroundRef == 0 || Vector2.Distance(new Vector2(PointOnMesh.X, PointOnMesh.Z), new Vector2(Point.X, Point.Y)) > EdgeTolerance)
            {
                return false;
            }

            Point.Z = PointOnMesh.Y;
            return true;
        }

        // The route stays in the area, when there is one.
        public List<PathSegment> Find(Vector3 Start, Vector3 Goal, TraversalCapabilities Body, RouteStyle Style, bool PreferOptionalLinks, float? RoadPreference, PathSearchArea Area)
        {
            // Covered and Flank need cover marks on the chunk. This mesh has none, so the short path is used.
            List<PathSegment> ListSegments = new List<PathSegment>();
            if (Body == null)
            {
                Body = new TraversalCapabilities();
            }

            DtQueryDefaultFilter WalkerFilter = new DtQueryDefaultFilter(IncludeFlags(Body), 0, AreaCosts(PreferOptionalLinks, RoadPreference));
            WalkerFilter.SetIncludeFlags(IncludeFlags(Body));
            IDtQueryFilter Filter = WalkerFilter;
            if (Area != null)
            {
                Filter = new PathAreaFilter(WalkerFilter, Area);
            }

            RcVec3f Extents = new RcVec3f(SnapHorizontal, SnapVertical, SnapHorizontal);
            DtStatus StartFound = Query.FindNearestPoly(ToRecast(Start), Extents, Filter, out long StartRef, out RcVec3f StartOnMesh, out bool _);
            if (StartRef == 0)
            {
                // The walker stands in a piece it was pushed into: it leaves by the nearest side.
                RcVec3f WideExtents = new RcVec3f(SnapOutOfPiece, SnapVertical, SnapOutOfPiece);
                StartFound = Query.FindNearestPoly(ToRecast(Start), WideExtents, Filter, out StartRef, out StartOnMesh, out bool _);
            }

            DtStatus GoalFound = Query.FindNearestPoly(ToRecast(Goal), Extents, Filter, out long GoalRef, out RcVec3f GoalOnMesh, out bool _);
            if (StartFound.Failed() || GoalFound.Failed() || StartRef == 0 || GoalRef == 0)
            {
                return ListSegments;
            }

            long[] ArrayPath = new long[LongestPath];
            DtStatus PathStatus = Query.FindPath(StartRef, GoalRef, StartOnMesh, GoalOnMesh, Filter, ArrayPath, out int PathCount, ArrayPath.Length);
            if (PathStatus.Failed() || PathStatus.IsPartial() || PathCount == 0)
            {
                return ListSegments;
            }

            DtStraightPath[] ArrayStraight = new DtStraightPath[LongestPath];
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

                // The route has a corner at each edge it crosses, so the ground is the same all the way to the next one.
                Describe(GetAreaBetweenCorners(ArrayStraight[S], ToRecast(From), Filter), out Traversal Kind, out NavArea Surface);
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
                    AddSample(ListSegments, ref ListCurrent, ref CurrentKind, ref CurrentSurface, ref CurrentPose, Point, Kind, Surface, TraversalPoses.For(Kind));
                }
            }

            Flush(ListSegments, ListCurrent, CurrentKind, CurrentSurface, CurrentPose);
            return ListSegments;
        }

        public static DtMeshData BuildTile(RcSampleInputGeomProvider Geom, RcBuilderResult Result, float CellSize, float CellHeight)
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

        // The area of the polygon the route enters at the corner.
        private int GetAreaBetweenCorners(DtStraightPath Corner, RcVec3f CornerPosition, IDtQueryFilter Filter)
        {
            if (Corner.refs == 0 || NavMesh.GetTileAndPolyByRef(Corner.refs, out DtMeshTile _, out DtPoly Polygon).Failed())
            {
                return AreaAt(CornerPosition, Filter);
            }

            return Polygon.GetArea();
        }

        private int AreaAt(RcVec3f Point, IDtQueryFilter Filter)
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
