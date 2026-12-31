using System;
using System.Collections.Generic;
using DotRecast.Core.Numerics;
using DotRecast.Detour;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The mesh everyone finds their way on. The ground around the players and the people who are awake is cut in tiles, each baked in the background when someone comes near, and
    /// again only when something changes on it. What a route needs before the background has come to it is baked at once.
    /// </summary>
    public sealed class SharedPathMesh
    {
        // A little farther than the pieces of the buildings are kept.
        private const float CoveredReach = 40f * PracticeMath.UnitsPerMeter;
        private const float ReleasedReach = 48f * PracticeMath.UnitsPerMeter;
        private const int FramesBetweenScans = 10;
        private const int FramesBetweenReleases = 60;
        private const int PlacesPerFrame = 2;
        private const int CheckedGroundsPerFrame = 4;
        private const int BuildingsReadPerFrame = 2;
        private const int BatchTileCount = 8;
        private const int MostTiles = 4096;
        private const int MostPolygonsPerTile = 4096;
        private const int MostCorners = 6;
        private const int MostVariants = 256;

        public readonly PathWorld World;
        private readonly Dictionary<MapInfo, PathChunkGround> DicGroundByChunk;
        private readonly Dictionary<Structure, PathStructure> DicStructureByBuilding;
        private readonly Dictionary<long, PathTile> DicTileByKey;
        // Chunks that came near someone and whose ground is not known yet, the nearest first.
        private readonly List<MapInfo> ListNewChunk;
        // Chunks whose ground is known but has changed since.
        private readonly List<MapInfo> ListChangedChunk;
        // Buildings that have changed since they were read, or were never read. One that is still changing, as a wall being dragged, is read once it stops.
        private readonly Dictionary<Structure, int> DicRevisionByChangingBuilding;
        private readonly List<PathChunkGround> ListCheckedGround;
        // The tiles someone stood on when every tile around was made, and when every tile around was baked. Forgotten when the known ground or the tiles change.
        private readonly HashSet<long> SetSurroundedKey;
        private readonly HashSet<long> SetReadyKey;
        // The tiles as the last routes needed them, the latest last, and those that are in the mesh now in place of the ones everyone shares.
        private readonly List<PathTileVariant> ListVariant;
        private readonly List<PathTileVariant> ListShownVariant;
        // The tiles that lose ground for the route in the mesh now, but are still there as everyone shares them.
        private readonly List<PathTile> ListWaitingTile;
        // Null when the mesh shows only what everyone shares.
        private PathChangedGround ShownGround;
        private DtNavMesh Tiles;
        private ChunkNavMesh Mesh;
        private PathTileBatch Batch;
        // The first search makes the runtime compile all of it, which would hold the game for several pictures. It is done once in the background, on ground of its own.
        private bool HasRehearsed;
        // Nobody waits for the ground where the mesh follows no one.
        private bool FollowsPeople;
        private int FramesUntilScan;
        private int FramesUntilRelease;
        private int NextCheckedGround;

        public SharedPathMesh(PathWorld World)
        {
            this.World = World;
            DicGroundByChunk = new Dictionary<MapInfo, PathChunkGround>();
            DicStructureByBuilding = new Dictionary<Structure, PathStructure>();
            DicTileByKey = new Dictionary<long, PathTile>();
            ListNewChunk = new List<MapInfo>();
            ListChangedChunk = new List<MapInfo>();
            DicRevisionByChangingBuilding = new Dictionary<Structure, int>();
            ListCheckedGround = new List<PathChunkGround>();
            SetSurroundedKey = new HashSet<long>();
            SetReadyKey = new HashSet<long>();
            ListVariant = new List<PathTileVariant>();
            ListShownVariant = new List<PathTileVariant>();
            ListWaitingTile = new List<PathTile>();
            Reset();
        }

        public void Reset()
        {
            DicGroundByChunk.Clear();
            DicStructureByBuilding.Clear();
            DicTileByKey.Clear();
            ListNewChunk.Clear();
            ListChangedChunk.Clear();
            DicRevisionByChangingBuilding.Clear();
            ListCheckedGround.Clear();
            SetSurroundedKey.Clear();
            SetReadyKey.Clear();
            ListVariant.Clear();
            ListShownVariant.Clear();
            ListWaitingTile.Clear();
            ShownGround = null;
            Batch = null;
            FollowsPeople = false;
            FramesUntilScan = 0;
            FramesUntilRelease = FramesBetweenReleases;
            NextCheckedGround = 0;
            DtNavMeshParams Size = new DtNavMeshParams();
            Size.orig = new RcVec3f(0f, 0f, 0f);
            Size.tileWidth = PathTile.Side;
            Size.tileHeight = PathTile.Side;
            Size.maxTiles = MostTiles;
            Size.maxPolys = MostPolygonsPerTile;
            Tiles = new DtNavMesh();
            Tiles.Init(Size, MostCorners);
            Mesh = new ChunkNavMesh(Tiles, new List<NavOffMeshLink>());
        }

        /// <summary>
        /// Follows the players and the people who are awake, and what changes around them. ListPlace holds where they are in the world, with the height in Y, the players first.
        /// </summary>
        public void Update(StructureWorld Buildings, IList<Vector3> ListPlace)
        {
            FollowsPeople = ListPlace.Count > 0;
            TakeBakedTiles();
            FramesUntilScan--;
            if (FramesUntilScan <= 0)
            {
                FramesUntilScan = FramesBetweenScans;
                ForgetFarGround(ListPlace);
                FindNewChunks(ListPlace);
            }

            FramesUntilRelease--;
            if (FramesUntilRelease <= 0)
            {
                FramesUntilRelease = FramesBetweenReleases;
                RemoveFarTiles(ListPlace);
            }

            CheckGrounds();
            CheckBuildings(Buildings);
            ReadNextGround();
            SurroundPlaces(ListPlace);

            if (Batch == null)
            {
                StartBatch(ListPlace);
            }
        }

        // Whether the ground around someone is still being made ready, as when the world opens. It takes a second or two.
        public bool IsPreparing(PlayerCharacter Person)
        {
            MapInfo Chunk = Person.SharedMapContex.CurrentMapInfo;
            if (!FollowsPeople || !PathWorld.HasLand(Chunk))
            {
                return false;
            }

            if (!DicGroundByChunk.ContainsKey(Chunk))
            {
                return true;
            }

            int PlaceX = PathTile.GetIndex(Person.Position.X + Chunk.MapMapContainer.OffsetX);
            int PlaceY = PathTile.GetIndex(Person.Position.Y + Chunk.MapMapContainer.OffsetY);
            long Key = PathTile.GetKey(PlaceX, PlaceY);
            if (SetReadyKey.Contains(Key))
            {
                return false;
            }

            // Not the farthest ones, which come and go as someone walks.
            int Reach = PathTile.GetIndex(CoveredReach) - 2;
            for (int X = PlaceX - Reach; X <= PlaceX + Reach; X++)
            {
                for (int Y = PlaceY - Reach; Y <= PlaceY + Reach; Y++)
                {
                    PathTile Tile;
                    if (IsWithinReach(X - PlaceX, Y - PlaceY, Reach) && DicTileByKey.TryGetValue(PathTile.GetKey(X, Y), out Tile) && !Tile.WasEverBaked())
                    {
                        return true;
                    }
                }
            }

            if (!SetSurroundedKey.Contains(Key))
            {
                return true;
            }

            SetReadyKey.Add(Key);
            return false;
        }

        // Makes ready at once what a route needs around its start and its goal and that the background has not come to yet: where a door just moved, or where nobody was.
        public void MakeReady(MapInfo Home, PathSearchArea Area)
        {
            Vector2 Reach = new Vector2(PathTile.Side + PathTileSource.GetReach());
            ReadChanges(Home.Structures, new Vector2(Area.MinX, Area.MinY) - Reach, new Vector2(Area.MaxX, Area.MaxY) + Reach);
            List<PathTile> ListLateTile = GetLateTiles(Area);
            if (ListLateTile.Count == 0)
            {
                return;
            }

            HideChanges();
            List<PathChunkGround> ListGround = new List<PathChunkGround>(DicGroundByChunk.Values);
            List<PathStructure> ListStructure = new List<PathStructure>(DicStructureByBuilding.Values);
            bool HasChangedLinks = false;
            foreach (PathTile LateTile in ListLateTile)
            {
                PathTileSource Source = new PathTileSource(LateTile);
                Source.Bake(ListGround, ListStructure);
                HasChangedLinks = HasChangedLinks || LateTile.ListLink.Count > 0 || Source.GetLinks().Count > 0;
                TakeBakedTile(LateTile, Source);
            }

            if (HasChangedLinks)
            {
                CollectLinks();
            }
        }

        // Reads what was never read there, or has changed since. Buildings can be null.
        private void ReadChanges(StructureWorld Buildings, Vector2 Lowest, Vector2 Highest)
        {
            ForgetGoneBuildings();
            ForgetGoneGrounds(Lowest, Highest);
            if (Buildings != null)
            {
                List<Structure> ListBuilding = new List<Structure>();
                Buildings.Overlapping(Lowest.X, Lowest.Y, Highest.X, Highest.Y, ListBuilding);
                foreach (Structure Building in ListBuilding)
                {
                    if (HasToBeRead(Building))
                    {
                        ReadBuilding(Building);
                    }
                }
            }

            foreach (MapInfo Chunk in World.GetChunks())
            {
                if (!PathWorld.HasLand(Chunk) || !LiesUnder(StructureWorld.OriginOf(Chunk), PathWorld.GetSpan(Chunk), Lowest, Highest))
                {
                    continue;
                }

                PathChunkGround KnownGround;
                if (!DicGroundByChunk.TryGetValue(Chunk, out KnownGround) || ListChangedChunk.Contains(Chunk) || KnownGround.HasChanged())
                {
                    ListChangedChunk.Remove(Chunk);
                    ListNewChunk.Remove(Chunk);
                    ReadGround(Chunk);
                }
            }
        }

        // The ground of the chunks that are no longer loaded.
        private void ForgetGoneGrounds(Vector2 Lowest, Vector2 Highest)
        {
            List<PathChunkGround> ListGoneGround = new List<PathChunkGround>();
            foreach (PathChunkGround KnownGround in DicGroundByChunk.Values)
            {
                if (LiesUnder(new Vector2(KnownGround.Shift.X, KnownGround.Shift.Y), KnownGround.Span, Lowest, Highest) && !World.GetChunks().Contains(KnownGround.Chunk))
                {
                    ListGoneGround.Add(KnownGround);
                }
            }

            foreach (PathChunkGround GoneGround in ListGoneGround)
            {
                DicGroundByChunk.Remove(GoneGround.Chunk);
                ListChangedChunk.Remove(GoneGround.Chunk);
                NoteWholeGround(GoneGround);
            }

            if (ListGoneGround.Count > 0)
            {
                RemoveBareTiles();
                ListCheckedGround.Clear();
                ListCheckedGround.AddRange(DicGroundByChunk.Values);
            }
        }

        private static bool LiesUnder(Vector2 Origin, Vector2 Span, Vector2 Lowest, Vector2 Highest)
        {
            return Origin.X <= Highest.X && Origin.Y <= Highest.Y && Origin.X + Span.X >= Lowest.X && Origin.Y + Span.Y >= Lowest.Y;
        }

        private List<PathTile> GetLateTiles(PathSearchArea Area)
        {
            List<PathTile> ListLateTile = new List<PathTile>();
            int LastX = PathTile.GetIndex(Area.MaxX);
            int LastY = PathTile.GetIndex(Area.MaxY);
            for (int X = PathTile.GetIndex(Area.MinX); X <= LastX; X++)
            {
                for (int Y = PathTile.GetIndex(Area.MinY); Y <= LastY; Y++)
                {
                    PathTile Tile;
                    if (!DicTileByKey.TryGetValue(PathTile.GetKey(X, Y), out Tile) && IsKnownGround(X, Y))
                    {
                        if (DicTileByKey.Count >= MostTiles)
                        {
                            RemoveTilesOutside(Area);
                        }

                        Tile = new PathTile(X, Y);
                        DicTileByKey.Add(PathTile.GetKey(X, Y), Tile);
                    }

                    if (Tile != null && !Tile.IsCurrent())
                    {
                        ListLateTile.Add(Tile);
                    }
                }
            }

            return ListLateTile;
        }

        private void RemoveTilesOutside(PathSearchArea Area)
        {
            List<long> ListOutsideKey = new List<long>();
            foreach (KeyValuePair<long, PathTile> KnownTile in DicTileByKey)
            {
                if (!Area.Touches(KnownTile.Value.GetLowest(), KnownTile.Value.GetHighest()))
                {
                    ListOutsideKey.Add(KnownTile.Key);
                }
            }

            RemoveTiles(ListOutsideKey);
        }

        public List<PathSegment> Find(MapInfo Home, Vector3 Start, Vector3 Goal, PathSearchArea Area, TraversalCapabilities Body, RouteStyle Style, bool PreferOptionalLinks, float? RoadPreference)
        {
            Vector3 Shift = new Vector3(StructureWorld.OriginOf(Home), 0f);
            List<PathSegment> ListSegment = Mesh.Find(Start + Shift, Goal + Shift, Body, Style, PreferOptionalLinks, RoadPreference, Area);
            foreach (PathSegment FoundSegment in ListSegment)
            {
                for (int P = 0; P < FoundSegment.Polyline.Count; P++)
                {
                    FoundSegment.Polyline[P] -= Shift;
                }
            }

            return ListSegment;
        }

        // Gives the point the height of the walkable ground it is over. False when it is over none. Both are in the frame of the chunk.
        public bool PutOnGround(MapInfo Home, ref Vector3 Point)
        {
            Vector3 Shift = new Vector3(StructureWorld.OriginOf(Home), 0f);
            Vector3 WorldPoint = Point + Shift;
            if (!Mesh.PutOnGround(ref WorldPoint))
            {
                return false;
            }

            Point = WorldPoint - Shift;
            return true;
        }

        private void TakeBakedTiles()
        {
            if (Batch == null || !Batch.IsReady())
            {
                return;
            }

            HideChanges();
            bool HasChangedLinks = false;
            foreach (PathTileSource Source in Batch.GetBaked())
            {
                PathTile Tile;
                // The players can have left it behind while it was baking, and a route can have needed it sooner.
                if (!DicTileByKey.TryGetValue(PathTile.GetKey(Source.Tile.X, Source.Tile.Y), out Tile) || Tile != Source.Tile || Tile.WasBakedSince(Source.Change))
                {
                    continue;
                }

                HasChangedLinks = HasChangedLinks || Tile.ListLink.Count > 0 || Source.GetLinks().Count > 0;
                TakeBakedTile(Tile, Source);
            }

            Batch = null;
            if (HasChangedLinks)
            {
                CollectLinks();
            }
        }

        private void TakeBakedTile(PathTile Tile, PathTileSource Source)
        {
            Tile.Baked = Source.Baked;
            ShowInMesh(Tile, Tile.Baked);
            Tile.ListLink.Clear();
            Tile.ListLink.AddRange(Source.GetLinks());
            Tile.NoteBaked(Source.Change);
        }

        private void CollectLinks()
        {
            List<NavOffMeshLink> ListLink = new List<NavOffMeshLink>();
            foreach (PathTile Tile in DicTileByKey.Values)
            {
                ListLink.AddRange(Tile.ListLink);
            }

            Mesh = new ChunkNavMesh(Tiles, ListLink);
        }

        // Puts what one route changes on the ground in the mesh. It stays there until a route needs something else: a fighter looks at many places in a row.
        // The tiles that only lose ground wait for a route to go over them, see ShowChangesUnder.
        public void ShowChanges(PathOwnChanges Changes, PathSearchArea Area)
        {
            List<PathTileVariant> ListNeededVariant = new List<PathTileVariant>();
            ShownGround = new PathChangedGround(Changes, DicGroundByChunk.Values, DicStructureByBuilding.Values);
            ListWaitingTile.Clear();
            foreach (KeyValuePair<long, List<PathShape>> TileDifference in ShownGround.DicDifferenceByTile)
            {
                PathTile Tile;
                if (!DicTileByKey.TryGetValue(TileDifference.Key, out Tile) || !Area.Touches(Tile.GetLowest(), Tile.GetHighest()))
                {
                    continue;
                }

                PathTileVariant KnownVariant = GetKnownVariant(Tile, TileDifference.Value);
                if (KnownVariant != null)
                {
                    ListNeededVariant.Add(KnownVariant);
                }
                else if (PathChangedGround.OnlyLosesGround(TileDifference.Value))
                {
                    ListWaitingTile.Add(Tile);
                }
                else
                {
                    ListNeededVariant.Add(CreateVariant(Tile, TileDifference.Value));
                }
            }

            for (int V = ListShownVariant.Count - 1; V >= 0; V--)
            {
                PathTileVariant ShownVariant = ListShownVariant[V];
                if (!ListNeededVariant.Contains(ShownVariant))
                {
                    ShowInMesh(ShownVariant.Tile, ShownVariant.Tile.Baked);
                    ListShownVariant.RemoveAt(V);
                }
            }

            foreach (PathTileVariant NeededVariant in ListNeededVariant)
            {
                if (!ListShownVariant.Contains(NeededVariant))
                {
                    ShowInMesh(NeededVariant.Tile, NeededVariant.Baked);
                    ListShownVariant.Add(NeededVariant);
                }
            }

            Mesh.ShowOwnLinks(Changes.ListLink);
        }

        // Shows the waiting tiles this route goes over. False for none: no way is shorter with less ground, so the route is the one to take.
        public bool ShowChangesUnder(MapInfo Home, List<PathSegment> ListSegment)
        {
            Vector2 Shift = StructureWorld.OriginOf(Home);
            bool HasShownOne = false;
            for (int T = ListWaitingTile.Count - 1; T >= 0; T--)
            {
                PathTile WaitingTile = ListWaitingTile[T];
                if (WaitingTile.IsUnder(ListSegment, Shift))
                {
                    ListWaitingTile.RemoveAt(T);
                    PathTileVariant NewVariant = CreateVariant(WaitingTile, ShownGround.DicDifferenceByTile[PathTile.GetKey(WaitingTile.X, WaitingTile.Y)]);
                    ShowInMesh(WaitingTile, NewVariant.Baked);
                    ListShownVariant.Add(NewVariant);
                    HasShownOne = true;
                }
            }

            return HasShownOne;
        }

        // Puts back the tiles everyone shares.
        public void HideChanges()
        {
            ShownGround = null;
            ListWaitingTile.Clear();
            foreach (PathTileVariant ShownVariant in ListShownVariant)
            {
                ShowInMesh(ShownVariant.Tile, ShownVariant.Tile.Baked);
            }

            ListShownVariant.Clear();
            Mesh.ShowOwnLinks(new List<NavOffMeshLink>());
        }

        // Null when no route needed the tile this way lately.
        private PathTileVariant GetKnownVariant(PathTile Tile, List<PathShape> ListDifference)
        {
            for (int V = ListVariant.Count - 1; V >= 0; V--)
            {
                PathTileVariant KnownVariant = ListVariant[V];
                if (KnownVariant.Shows(Tile, ListDifference))
                {
                    ListVariant.RemoveAt(V);
                    ListVariant.Add(KnownVariant);
                    return KnownVariant;
                }
            }

            return null;
        }

        private PathTileVariant CreateVariant(PathTile Tile, List<PathShape> ListDifference)
        {
            PathTileSource Source = new PathTileSource(Tile, ShownGround.Changes);
            Source.Bake(ShownGround.ListGround, ShownGround.ListStructure);
            PathTileVariant NewVariant = new PathTileVariant(Tile, ListDifference, Source.Baked);
            if (ListVariant.Count >= MostVariants)
            {
                ListVariant.RemoveAt(0);
            }

            ListVariant.Add(NewVariant);
            return NewVariant;
        }

        private void ShowInMesh(PathTile Tile, DtMeshData Baked)
        {
            RemoveFromMesh(Tile);
            if (Baked != null)
            {
                Tiles.AddTile(Baked, 0, 0, out Tile.MeshRef);
            }
        }

        private void RemoveFromMesh(PathTile Tile)
        {
            if (Tile.MeshRef != 0)
            {
                Tiles.RemoveTile(Tile.MeshRef);
                Tile.MeshRef = 0;
            }
        }

        // Makes the tiles around those who walked onto another tile, or whose surroundings changed.
        private void SurroundPlaces(IList<Vector3> ListPlace)
        {
            int SurroundedCount = 0;
            foreach (Vector3 Place in ListPlace)
            {
                int PlaceX = PathTile.GetIndex(Place.X);
                int PlaceY = PathTile.GetIndex(Place.Z);
                if (SetSurroundedKey.Add(PathTile.GetKey(PlaceX, PlaceY)))
                {
                    MakeTilesAround(PlaceX, PlaceY);
                    SurroundedCount++;
                    if (SurroundedCount >= PlacesPerFrame)
                    {
                        return;
                    }
                }
            }
        }

        private void MakeTilesAround(int PlaceX, int PlaceY)
        {
            int Reach = PathTile.GetIndex(CoveredReach);
            for (int X = PlaceX - Reach; X <= PlaceX + Reach; X++)
            {
                for (int Y = PlaceY - Reach; Y <= PlaceY + Reach; Y++)
                {
                    long Key = PathTile.GetKey(X, Y);
                    if (IsWithinReach(X - PlaceX, Y - PlaceY, Reach) && DicTileByKey.Count < MostTiles && !DicTileByKey.ContainsKey(Key) && IsKnownGround(X, Y))
                    {
                        DicTileByKey.Add(Key, new PathTile(X, Y));
                    }
                }
            }
        }

        private static bool IsWithinReach(int TilesAcross, int TilesAlong, int Reach)
        {
            return TilesAcross * TilesAcross + TilesAlong * TilesAlong <= Reach * Reach;
        }

        private bool IsKnownGround(int TileX, int TileY)
        {
            MapInfo ChunkUnder = World.GetChunkAt((TileX + .5f) * PathTile.Side, (TileY + .5f) * PathTile.Side);
            return ChunkUnder != null && DicGroundByChunk.ContainsKey(ChunkUnder);
        }

        private void RemoveFarTiles(IList<Vector3> ListPlace)
        {
            List<long> ListFarKey = new List<long>();
            foreach (KeyValuePair<long, PathTile> KnownTile in DicTileByKey)
            {
                if (GetDistance(KnownTile.Value, ListPlace) > ReleasedReach)
                {
                    ListFarKey.Add(KnownTile.Key);
                }
            }

            RemoveTiles(ListFarKey);
        }

        private void RemoveTiles(List<long> ListKey)
        {
            if (ListKey.Count > 0)
            {
                HideChanges();
            }

            foreach (long RemovedKey in ListKey)
            {
                RemoveFromMesh(DicTileByKey[RemovedKey]);
                DicTileByKey.Remove(RemovedKey);
            }

            if (ListKey.Count > 0)
            {
                SetSurroundedKey.Clear();
                SetReadyKey.Clear();
            }
        }

        private void FindNewChunks(IList<Vector3> ListPlace)
        {
            ListNewChunk.Clear();
            List<float> ListDistance = new List<float>();
            foreach (MapInfo LoadedChunk in World.GetChunks())
            {
                if (!PathWorld.HasLand(LoadedChunk) || DicGroundByChunk.ContainsKey(LoadedChunk))
                {
                    continue;
                }

                float Distance = NavMapGameManager.ChunkDistance(LoadedChunk, ListPlace);
                if (Distance > CoveredReach)
                {
                    continue;
                }

                int Place = ListDistance.BinarySearch(Distance);
                if (Place < 0)
                {
                    Place = ~Place;
                }

                ListDistance.Insert(Place, Distance);
                ListNewChunk.Insert(Place, LoadedChunk);
            }
        }

        private void ForgetFarGround(IList<Vector3> ListPlace)
        {
            List<PathChunkGround> ListFarGround = new List<PathChunkGround>();
            foreach (PathChunkGround KnownGround in DicGroundByChunk.Values)
            {
                if (!PathWorld.HasLand(KnownGround.Chunk) || NavMapGameManager.ChunkDistance(KnownGround.Chunk, ListPlace) > ReleasedReach)
                {
                    ListFarGround.Add(KnownGround);
                }
            }

            foreach (PathChunkGround FarGround in ListFarGround)
            {
                // The tiles it shares with ground that stays near still show it as it is.
                DicGroundByChunk.Remove(FarGround.Chunk);
                ListChangedChunk.Remove(FarGround.Chunk);
            }

            if (ListFarGround.Count > 0)
            {
                RemoveBareTiles();
                ForgetFarBuildings();
            }

            ListCheckedGround.Clear();
            ListCheckedGround.AddRange(DicGroundByChunk.Values);
        }

        // The buildings whose pieces were let go and that no known ground lies under any more.
        private void ForgetFarBuildings()
        {
            List<Structure> ListFarBuilding = new List<Structure>();
            foreach (PathStructure KnownStructure in DicStructureByBuilding.Values)
            {
                if (!KnownStructure.Building.PiecesLoaded && GetGroundsUnder(KnownStructure.Bounds).Count == 0)
                {
                    ListFarBuilding.Add(KnownStructure.Building);
                }
            }

            foreach (Structure FarBuilding in ListFarBuilding)
            {
                DicStructureByBuilding.Remove(FarBuilding);
            }
        }

        // The tiles no known ground lies on any more.
        private void RemoveBareTiles()
        {
            List<long> ListBareKey = new List<long>();
            foreach (KeyValuePair<long, PathTile> KnownTile in DicTileByKey)
            {
                bool IsBare = true;
                foreach (PathChunkGround KnownGround in DicGroundByChunk.Values)
                {
                    if (LiesOn(KnownTile.Value, KnownGround))
                    {
                        IsBare = false;
                        break;
                    }
                }

                if (IsBare)
                {
                    ListBareKey.Add(KnownTile.Key);
                }
            }

            RemoveTiles(ListBareKey);
        }

        private static bool LiesOn(PathTile Tile, PathChunkGround ChunkGround)
        {
            float MinX = Tile.X * PathTile.Side;
            float MinY = Tile.Y * PathTile.Side;
            return MinX < ChunkGround.Shift.X + ChunkGround.Span.X && MinX + PathTile.Side > ChunkGround.Shift.X && MinY < ChunkGround.Shift.Y + ChunkGround.Span.Y
                && MinY + PathTile.Side > ChunkGround.Shift.Y;
        }

        // A few chunks each frame, one after the other: their ground, their trees and the pieces that belong to no building don't tell when they change.
        private void CheckGrounds()
        {
            for (int G = 0; G < CheckedGroundsPerFrame && ListCheckedGround.Count > 0; G++)
            {
                NextCheckedGround = (NextCheckedGround + 1) % ListCheckedGround.Count;
                PathChunkGround CheckedGround = ListCheckedGround[NextCheckedGround];
                PathChunkGround KnownGround;
                if (PathWorld.HasLand(CheckedGround.Chunk) && DicGroundByChunk.TryGetValue(CheckedGround.Chunk, out KnownGround) && KnownGround.HasChanged())
                {
                    QueueChangedChunk(KnownGround.Chunk);
                }
            }
        }

        private void QueueChangedChunk(MapInfo Chunk)
        {
            if (!ListChangedChunk.Contains(Chunk))
            {
                ListChangedChunk.Add(Chunk);
            }
        }

        // One chunk each frame, the changes before the new ones.
        private void ReadNextGround()
        {
            if (ListChangedChunk.Count > 0)
            {
                MapInfo ChangedChunk = ListChangedChunk[0];
                ListChangedChunk.RemoveAt(0);
                ReadGround(ChangedChunk);
            }
            else if (ListNewChunk.Count > 0)
            {
                MapInfo NewChunk = ListNewChunk[0];
                ListNewChunk.RemoveAt(0);
                ReadGround(NewChunk);
            }
        }

        private void ReadGround(MapInfo Chunk)
        {
            if (!PathWorld.HasLand(Chunk))
            {
                return;
            }

            PathChunkGround KnownGround;
            bool IsKnown = DicGroundByChunk.TryGetValue(Chunk, out KnownGround);
            PathChunkGround NewGround = new PathChunkGround(Chunk, KnownGround);
            DicGroundByChunk[Chunk] = NewGround;
            if (!IsKnown)
            {
                // There is new ground to make tiles on.
                SetSurroundedKey.Clear();
                NoteWholeGround(NewGround);
                return;
            }

            List<PathShape> ListEarlierShape = new List<PathShape>();
            KnownGround.AddShapesApartFrom(NewGround, ListEarlierShape);
            List<PathShape> ListLaterShape = new List<PathShape>();
            NewGround.AddShapesApartFrom(KnownGround, ListLaterShape);
            NoteChanges(ListEarlierShape, ListLaterShape);
        }

        // Every tile the ground is a part of has changed: it was not there before, or it is gone.
        private void NoteWholeGround(PathChunkGround WholeGround)
        {
            Vector2 Lowest;
            Vector2 Highest;
            WholeGround.GetWholeArea(out Lowest, out Highest);
            NoteChange(Lowest, Highest);
        }

        private void NoteChanges(List<PathShape> ListEarlierShape, List<PathShape> ListLaterShape)
        {
            foreach (PathShape ChangedShape in PathShape.GetDifferences(ListEarlierShape, ListLaterShape))
            {
                NoteChange(ChangedShape.Lowest, ChangedShape.Highest);
            }
        }

        private void NoteChange(Vector2 Lowest, Vector2 Highest)
        {
            float Reach = PathTileSource.GetReach();
            int LastX = PathTile.GetIndex(Highest.X + Reach);
            int LastY = PathTile.GetIndex(Highest.Y + Reach);
            for (int X = PathTile.GetIndex(Lowest.X - Reach); X <= LastX; X++)
            {
                for (int Y = PathTile.GetIndex(Lowest.Y - Reach); Y <= LastY; Y++)
                {
                    PathTile Tile;
                    if (DicTileByKey.TryGetValue(PathTile.GetKey(X, Y), out Tile))
                    {
                        Tile.NoteChange();
                    }
                }
            }
        }

        private void CheckBuildings(StructureWorld Buildings)
        {
            ForgetGoneBuildings();
            int ReadCount = 0;
            foreach (Structure Building in Buildings.Structures)
            {
                PathStructure KnownStructure;
                bool IsKnown = DicStructureByBuilding.TryGetValue(Building, out KnownStructure);
                if (IsKnown && !Building.PiecesLoaded)
                {
                    KnownStructure.NoteUnloaded();
                }

                if (!HasToBeRead(Building))
                {
                    DicRevisionByChangingBuilding.Remove(Building);
                    continue;
                }

                int Revision = Building.Revision * 31 + Building.Count;
                int LastRevision;
                if (!DicRevisionByChangingBuilding.TryGetValue(Building, out LastRevision) || LastRevision != Revision)
                {
                    DicRevisionByChangingBuilding[Building] = Revision;
                }
                else if (ReadCount < BuildingsReadPerFrame)
                {
                    ReadCount++;
                    ReadBuilding(Building);
                }
            }
        }

        private bool HasToBeRead(Structure Building)
        {
            PathStructure KnownStructure;
            if (DicStructureByBuilding.TryGetValue(Building, out KnownStructure))
            {
                return KnownStructure.HasChanged();
            }

            return Building.Count > 0;
        }

        private void ForgetGoneBuildings()
        {
            List<Structure> ListGone = new List<Structure>();
            foreach (Structure Building in DicStructureByBuilding.Keys)
            {
                if (!Building.Alive)
                {
                    ListGone.Add(Building);
                }
            }

            foreach (Structure Building in DicRevisionByChangingBuilding.Keys)
            {
                if (!Building.Alive && !ListGone.Contains(Building))
                {
                    ListGone.Add(Building);
                }
            }

            foreach (Structure GoneBuilding in ListGone)
            {
                PathStructure KnownStructure;
                if (DicStructureByBuilding.TryGetValue(GoneBuilding, out KnownStructure))
                {
                    List<PathShape> ListGoneShape = new List<PathShape>();
                    KnownStructure.AddShapesTo(ListGoneShape);
                    NoteChanges(ListGoneShape, new List<PathShape>());
                    QueueGroundsUnder(KnownStructure.Bounds);
                }

                DicStructureByBuilding.Remove(GoneBuilding);
                DicRevisionByChangingBuilding.Remove(GoneBuilding);
            }
        }

        private void ReadBuilding(Structure Building)
        {
            List<PathShape> ListEarlierShape = new List<PathShape>();
            PathStructure KnownStructure;
            if (DicStructureByBuilding.TryGetValue(Building, out KnownStructure))
            {
                KnownStructure.AddShapesTo(ListEarlierShape);
            }

            PathStructure NewStructure = new PathStructure(Building);
            DicStructureByBuilding[Building] = NewStructure;
            DicRevisionByChangingBuilding.Remove(Building);
            List<PathShape> ListLaterShape = new List<PathShape>();
            NewStructure.AddShapesTo(ListLaterShape);
            NoteChanges(ListEarlierShape, ListLaterShape);
            if (KnownStructure == null)
            {
                QueueGroundsUnder(NewStructure.Bounds);
            }
            else if (!NewStructure.HasGroundOf(KnownStructure))
            {
                QueueGroundsUnder(KnownStructure.Bounds);
                QueueGroundsUnder(NewStructure.Bounds);
            }
        }

        // The floors, the stairs and the roads of a building are a part of the ground of the chunks under it.
        private void QueueGroundsUnder(BoundingBox Bounds)
        {
            foreach (PathChunkGround GroundUnder in GetGroundsUnder(Bounds))
            {
                QueueChangedChunk(GroundUnder.Chunk);
            }
        }

        private List<PathChunkGround> GetGroundsUnder(BoundingBox Bounds)
        {
            List<PathChunkGround> ListGroundUnder = new List<PathChunkGround>();
            foreach (PathChunkGround KnownGround in DicGroundByChunk.Values)
            {
                if (Bounds.Max.X >= KnownGround.Shift.X && Bounds.Min.X <= KnownGround.Shift.X + KnownGround.Span.X && Bounds.Max.Y >= KnownGround.Shift.Y
                    && Bounds.Min.Y <= KnownGround.Shift.Y + KnownGround.Span.Y)
                {
                    ListGroundUnder.Add(KnownGround);
                }
            }

            return ListGroundUnder;
        }

        private void StartBatch(IList<Vector3> ListPlace)
        {
            List<PathTile> ListNearest = new List<PathTile>();
            List<float> ListDistance = new List<float>();
            foreach (PathTile Tile in DicTileByKey.Values)
            {
                if (Tile.IsCurrent() || TouchesChunks(Tile, ListChangedChunk) || TouchesChunks(Tile, ListNewChunk))
                {
                    continue;
                }

                float Distance = GetDistance(Tile, ListPlace);
                int Place = ListDistance.BinarySearch(Distance);
                if (Place < 0)
                {
                    Place = ~Place;
                }

                if (Place < BatchTileCount)
                {
                    ListDistance.Insert(Place, Distance);
                    ListNearest.Insert(Place, Tile);
                }
            }

            if (ListNearest.Count == 0)
            {
                return;
            }

            List<PathTileSource> ListSource = new List<PathTileSource>();
            for (int T = 0; T < ListNearest.Count && T < BatchTileCount; T++)
            {
                ListSource.Add(new PathTileSource(ListNearest[T]));
            }

            Batch = new PathTileBatch(ListSource, new List<PathChunkGround>(DicGroundByChunk.Values), new List<PathStructure>(DicStructureByBuilding.Values), !HasRehearsed);
            HasRehearsed = true;
        }

        private static bool TouchesChunks(PathTile Tile, List<MapInfo> ListChunk)
        {
            foreach (MapInfo WaitingChunk in ListChunk)
            {
                float MinX = WaitingChunk.MapMapContainer.OffsetX;
                float MinY = WaitingChunk.MapMapContainer.OffsetY;
                Vector2 Center = Tile.GetCenter();
                float Reach = PathTile.Side * .5f + PathTileSource.GetReach();
                if (Center.X + Reach >= MinX && Center.X - Reach <= MinX + WaitingChunk.MapMapContainer.SpanX && Center.Y + Reach >= MinY
                    && Center.Y - Reach <= MinY + WaitingChunk.MapMapContainer.SpanY)
                {
                    return true;
                }
            }

            return false;
        }

        private static float GetDistance(PathTile Tile, IList<Vector3> ListPlace)
        {
            Vector2 Center = Tile.GetCenter();
            float Nearest = float.MaxValue;
            foreach (Vector3 Place in ListPlace)
            {
                Nearest = Math.Min(Nearest, Vector2.Distance(Center, new Vector2(Place.X, Place.Z)));
            }

            return Nearest;
        }
    }
}
