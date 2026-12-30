using System;
using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The residents who live on past the chunks that are open around the players, so that a town seen from afar is not empty. The ground and the buildings they
    // walk among are read little by little, before they come. Those chunks are simulated and their people drawn, but not their ground.
    public sealed class DistantResidents
    {
        private const float LivingReach = 96f * PracticeMath.UnitsPerMeter;
        // Someone who walks along the limit doesn't come and go.
        private const float ReleasedReach = 104f * PracticeMath.UnitsPerMeter;
        // As far as the paths look for ground around someone.
        private const float SurroundingReach = 40f * PracticeMath.UnitsPerMeter;
        // A chunk larger than this is read in the background, a smaller one at once.
        private const float LargestChunkReadAtOnce = 16f * PracticeMath.UnitsPerMeter;
        private const int FramesBetweenSearches = 10;
        // One millisecond.
        private static readonly long ReadingTicksPerFrame = Stopwatch.Frequency / 1000;

        // The residents near enough to a player, the nearest first, with where each of them is.
        private readonly List<TownPerson> ListNearResident;
        private readonly List<Vector2> ListPlace;
        private readonly HashSet<string> SetNearId;
        // The chunks they can walk to.
        private readonly HashSet<long> SetSurroundingKey;
        private readonly List<Point> ListUnreadCell;
        // The buildings they can walk to.
        private readonly HashSet<Structure> SetSurroundingBuilding;
        private int FramesUntilSearch;

        public DistantResidents()
        {
            ListNearResident = new List<TownPerson>();
            ListPlace = new List<Vector2>();
            SetNearId = new HashSet<string>();
            SetSurroundingKey = new HashSet<long>();
            ListUnreadCell = new List<Point>();
            SetSurroundingBuilding = new HashSet<Structure>();
        }

        public void Reset()
        {
            ListNearResident.Clear();
            ListPlace.Clear();
            SetNearId.Clear();
            SetSurroundingKey.Clear();
            ListUnreadCell.Clear();
            SetSurroundingBuilding.Clear();
            FramesUntilSearch = 0;
        }

        // Call it once each frame, after the chunks around the players opened.
        public void Update(NavMapGameManager Manager, IList<Vector3> ListEye)
        {
            FramesUntilSearch--;
            if (FramesUntilSearch <= 0)
            {
                FramesUntilSearch = FramesBetweenSearches;
                FindNearResidents(ListEye);
                FindSurroundings();
                TownLife.ParkDistantResidents(Manager);
                WakeNextResident(Manager);
            }

            ReadSurroundings();
        }

        // While a world opens: everyone comes now, whatever time it takes.
        public void WakeEveryone(NavMapGameManager Manager, IList<Vector3> ListEye)
        {
            FindNearResidents(ListEye);
            FindSurroundings();
            foreach (Point UnreadCell in ListUnreadCell)
            {
                WorldStream.ChunkAt(UnreadCell.X, UnreadCell.Y, true);
            }

            ListUnreadCell.Clear();
            foreach (Structure SurroundingBuilding in SetSurroundingBuilding)
            {
                StructureFile.LoadPieces(WorldStream.Slot, WorldStream.Structures, SurroundingBuilding);
            }

            foreach (TownPerson NearResident in ListNearResident)
            {
                TownLife.WakeDistantResident(Manager, NearResident);
            }
        }

        public bool IsNear(TownPerson Resident)
        {
            return SetNearId.Contains(Resident.Id);
        }

        public bool IsSurrounding(MapInfo Chunk)
        {
            return SetSurroundingKey.Contains(WorldStream.Key(Chunk.ChunkX, Chunk.ChunkZ));
        }

        public bool IsAmongResidents(Structure Building)
        {
            return SetSurroundingBuilding.Contains(Building);
        }

        // The next large chunk to prepare in the background. Null when there is none, or when its header is still being read.
        public MapInfo GetGroundToPrepare()
        {
            if (WorldStream.Slot.ChunkSize <= LargestChunkReadAtOnce)
            {
                return null;
            }

            SkipReadCells();
            if (ListUnreadCell.Count == 0)
            {
                return null;
            }

            MapInfo UnreadChunk = WorldStream.GetDistantHeader(ListUnreadCell[0].X, ListUnreadCell[0].Y);
            if (UnreadChunk == null || IsOpen(UnreadChunk))
            {
                return null;
            }

            return UnreadChunk;
        }

        private void FindNearResidents(IList<Vector3> ListEye)
        {
            ListNearResident.Clear();
            ListPlace.Clear();
            SetNearId.Clear();
            List<float> ListDistance = new List<float>();
            foreach (TownPerson Resident in TownLife.Book.People)
            {
                if (Resident.IsDead)
                {
                    continue;
                }

                Vector2 Place = TownLife.GetPlace(Resident);
                float Distance = GetDistance(Place, ListEye);
                float Reach = LivingReach;
                if (TownLife.IsAwake(Resident))
                {
                    Reach = ReleasedReach;
                }

                if (Distance > Reach)
                {
                    continue;
                }

                int Index = ListDistance.BinarySearch(Distance);
                if (Index < 0)
                {
                    Index = ~Index;
                }

                ListDistance.Insert(Index, Distance);
                ListNearResident.Insert(Index, Resident);
                ListPlace.Insert(Index, Place);
                SetNearId.Add(Resident.Id);
            }
        }

        private static float GetDistance(Vector2 Place, IList<Vector3> ListEye)
        {
            float Nearest = float.MaxValue;
            foreach (Vector3 Eye in ListEye)
            {
                Nearest = Math.Min(Nearest, Vector2.Distance(Place, new Vector2(Eye.X, Eye.Z)));
            }

            return Nearest;
        }

        private void FindSurroundings()
        {
            SetSurroundingKey.Clear();
            ListUnreadCell.Clear();
            SetSurroundingBuilding.Clear();
            foreach (Vector2 Place in ListPlace)
            {
                SetSurroundingBuilding.UnionWith(GetBuildingsAround(Place));
                foreach (Point SurroundingCell in GetCellsAround(Place))
                {
                    if (SetSurroundingKey.Add(WorldStream.Key(SurroundingCell.X, SurroundingCell.Y)) && !IsOpen(SurroundingCell))
                    {
                        ListUnreadCell.Add(SurroundingCell);
                    }
                }
            }
        }

        private static List<Point> GetCellsAround(Vector2 Place)
        {
            float Size = WorldStream.Slot.ChunkSize;
            int LastX = Convert.ToInt32(Math.Floor((Place.X + SurroundingReach) / Size));
            int LastZ = Convert.ToInt32(Math.Floor((Place.Y + SurroundingReach) / Size));
            List<Point> ListCell = new List<Point>();
            for (int X = Convert.ToInt32(Math.Floor((Place.X - SurroundingReach) / Size)); X <= LastX; X++)
            {
                for (int Z = Convert.ToInt32(Math.Floor((Place.Y - SurroundingReach) / Size)); Z <= LastZ; Z++)
                {
                    Vector2 Nearest = new Vector2(MathHelper.Clamp(Place.X, X * Size, (X + 1) * Size), MathHelper.Clamp(Place.Y, Z * Size, (Z + 1) * Size));
                    if (WorldStream.Slot.Holds(X, Z) && Vector2.Distance(Place, Nearest) <= SurroundingReach)
                    {
                        ListCell.Add(new Point(X, Z));
                    }
                }
            }

            return ListCell;
        }

        // The buildings on a lot. The pieces of the others are there with their chunk.
        private static List<Structure> GetBuildingsAround(Vector2 Place)
        {
            List<Structure> ListOverlapping = new List<Structure>();
            WorldStream.Structures.Overlapping(Place.X - SurroundingReach, Place.Y - SurroundingReach, Place.X + SurroundingReach, Place.Y + SurroundingReach, ListOverlapping);
            List<Structure> ListBuilding = new List<Structure>();
            foreach (Structure Building in ListOverlapping)
            {
                BoundingBox Bounds = Building.Bounds;
                Vector2 Nearest = new Vector2(MathHelper.Clamp(Place.X, Bounds.Min.X, Bounds.Max.X), MathHelper.Clamp(Place.Y, Bounds.Min.Y, Bounds.Max.Y));
                if (Building.Lot != null && Vector2.Distance(Place, Nearest) <= SurroundingReach)
                {
                    ListBuilding.Add(Building);
                }
            }

            return ListBuilding;
        }

        private static bool IsOpen(Point Cell)
        {
            MapInfo Chunk;
            return WorldStream.ByCoord.TryGetValue(WorldStream.Key(Cell.X, Cell.Y), out Chunk) && IsOpen(Chunk);
        }

        // Only a ground of heights has something to read ahead.
        private static bool IsOpen(MapInfo Chunk)
        {
            return Chunk.HeaderReady && (Chunk.Kind != GroundKind.Heightmap || (Chunk.BodyReady && Chunk.Scatter != null));
        }

        private void SkipReadCells()
        {
            while (ListUnreadCell.Count > 0 && IsOpen(ListUnreadCell[0]))
            {
                ListUnreadCell.RemoveAt(0);
            }
        }

        private void ReadSurroundings()
        {
            if (WorldStream.Slot.ChunkSize > LargestChunkReadAtOnce)
            {
                return;
            }

            long Start = Stopwatch.GetTimestamp();
            SkipReadCells();
            while (ListUnreadCell.Count > 0 && Stopwatch.GetTimestamp() - Start < ReadingTicksPerFrame)
            {
                WorldStream.ChunkAt(ListUnreadCell[0].X, ListUnreadCell[0].Y, true);
                ListUnreadCell.RemoveAt(0);
                SkipReadCells();
            }
        }

        // One at a time: a character takes a few milliseconds to make.
        private void WakeNextResident(NavMapGameManager Manager)
        {
            for (int R = 0; R < ListNearResident.Count; R++)
            {
                if (!TownLife.IsAwake(ListNearResident[R]) && AreSurroundingsReady(ListPlace[R]))
                {
                    TownLife.WakeDistantResident(Manager, ListNearResident[R]);
                    return;
                }
            }
        }

        private static bool AreSurroundingsReady(Vector2 Place)
        {
            foreach (Point SurroundingCell in GetCellsAround(Place))
            {
                if (!IsOpen(SurroundingCell))
                {
                    return false;
                }
            }

            foreach (Structure Building in GetBuildingsAround(Place))
            {
                if (!Building.PiecesLoaded)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
