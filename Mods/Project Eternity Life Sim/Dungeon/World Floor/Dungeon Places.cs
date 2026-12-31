using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The dungeon floors standing in the world now, and the groups in them. The floors are built one beside the other past the map's east
    // edge, further than anyone sees from the map or from another floor, and taken down once nobody is left in them and their fights are over.
    public sealed class DungeonPlaces
    {
        const float EdgeDistance = 4096f;
        const float PlaceSpacing = 16384f;
        // From the map to the land of an open floor, and from one land to the next.
        const float LandDistance = 131072f;

        readonly List<DungeonPlace> ListPlace;
        readonly List<DungeonGroup> ListGroup;

        public DungeonPlaces()
        {
            ListPlace = new List<DungeonPlace>();
            ListGroup = new List<DungeonGroup>();
        }

        // Another world opens: its structures start empty.
        public void Reset()
        {
            ListPlace.Clear();
            ListGroup.Clear();
        }

        public void AddGroup(DungeonGroup Group)
        {
            ListGroup.Add(Group);
        }

        // Everyone who goes through the dungeon goes back where they came from.
        public void SendOutside(DungeonRun Run)
        {
            foreach (DungeonGroup VisitingGroup in ListGroup)
            {
                if (VisitingGroup.Run == Run && VisitingGroup.Place != null)
                {
                    VisitingGroup.GoOutside();
                }
            }
        }

        // The group the character goes through a dungeon with, or null.
        public DungeonGroup GetGroupOf(PlayerCharacter Body)
        {
            foreach (DungeonGroup VisitingGroup in ListGroup)
            {
                if (VisitingGroup.Contains(Body))
                {
                    return VisitingGroup;
                }
            }

            return null;
        }

        // Whether the two go through a dungeon together, as characters of the same group or as creatures that follow them.
        public bool AreTogether(PlayerCharacter First, PlayerCharacter Second)
        {
            DungeonGroup SharedGroup = GetGroupOf(GetMaster(First));
            return SharedGroup != null && SharedGroup.Contains(GetMaster(Second));
        }

        // Whether the character waits on one of the floors: a creature, a captive or an explorer.
        public bool IsDweller(PlayerCharacter Body)
        {
            foreach (DungeonPlace StandingPlace in ListPlace)
            {
                if (StandingPlace.Dwellers.Contains(Body))
                {
                    return true;
                }
            }

            return false;
        }

        public List<PlayerCharacter> GetDwellers()
        {
            List<PlayerCharacter> ListDweller = new List<PlayerCharacter>();
            foreach (DungeonPlace StandingPlace in ListPlace)
            {
                ListDweller.AddRange(StandingPlace.Dwellers.GetBodies());
            }

            return ListDweller;
        }

        // Whether the two are creatures that guard the same room of a dungeon.
        public bool GuardTogether(PlayerCharacter First, PlayerCharacter Second)
        {
            foreach (DungeonPlace StandingPlace in ListPlace)
            {
                if (StandingPlace.Dwellers.GuardTogether(First, Second))
                {
                    return true;
                }
            }

            return false;
        }

        // The creatures of the nearest room of its floor that hear someone from this far, in units. Empty outside a dungeon, and when nobody does.
        public List<PlayerCharacter> GetListeners(PlayerCharacter NoiseMaker, float Distance)
        {
            DungeonPlace NoisePlace = GetPlaceOf(NoiseMaker);
            if (NoisePlace == null)
            {
                return new List<PlayerCharacter>();
            }

            return NoisePlace.Dwellers.GetListeners(NoisePlace, ArenaGround.GetWorldPosition(NoiseMaker), Distance);
        }

        // Where in the world the creature can run away to in its dungeon, away from its foes. False when it is cornered, or outside a dungeon.
        public bool FindRefuge(PlayerCharacter Runaway, List<PlayerCharacter> ListFoe, out Vector3 Refuge)
        {
            Refuge = Vector3.Zero;
            DungeonPlace RunawayPlace = GetPlaceOf(Runaway);
            if (RunawayPlace == null)
            {
                return false;
            }

            DungeonCell RefugeCell = RunawayPlace.GetRefuge(ArenaGround.GetWorldPosition(Runaway), GetWorldPoints(ListFoe));
            if (RefugeCell == null)
            {
                return false;
            }

            Refuge = RunawayPlace.GetWorldPoint(RefugeCell);
            return true;
        }

        static List<Vector3> GetWorldPoints(List<PlayerCharacter> ListBody)
        {
            List<Vector3> ListPoint = new List<Vector3>();
            foreach (PlayerCharacter Body in ListBody)
            {
                ListPoint.Add(ArenaGround.GetWorldPosition(Body));
            }

            return ListPoint;
        }

        // The character a creature belongs to, or the character itself.
        static PlayerCharacter GetMaster(PlayerCharacter Body)
        {
            if (Body.Combat.Owner != null)
            {
                return Body.Combat.Owner;
            }

            return Body;
        }

        public void Update(double ElapsedSeconds)
        {
            for (int G = ListGroup.Count - 1; G >= 0; G--)
            {
                if (ListGroup[G].Place != null)
                {
                    ListGroup[G].Update(ElapsedSeconds);
                }

                if (ListGroup[G].Place == null)
                {
                    ListGroup.RemoveAt(G);
                }
            }

            for (int P = ListPlace.Count - 1; P >= 0; P--)
            {
                if (!IsVisited(ListPlace[P]) && !ListPlace[P].Dwellers.IsFighting())
                {
                    ListPlace[P].Demolish();
                    ListPlace.RemoveAt(P);
                    continue;
                }

                ListPlace[P].Dwellers.Update(ElapsedSeconds);
            }
        }

        // The floor as it stands in the world, built if nobody is there yet.
        public DungeonPlace GetPlaceFor(NavMapGameManager Manager, DungeonFloor Floor)
        {
            foreach (DungeonPlace StandingPlace in ListPlace)
            {
                if (StandingPlace.Floor == Floor)
                {
                    return StandingPlace;
                }
            }

            DungeonPlace BuiltPlace = Build(Floor);
            BuiltPlace.Dwellers.Enter(Manager, BuiltPlace);
            return BuiltPlace;
        }

        public DungeonPlace Build(DungeonFloor Floor)
        {
            LandShape Land = Floor.GetLand();
            DungeonPlace BuiltPlace;
            if (Land == null)
            {
                BuiltPlace = new DungeonPlace(Floor, GetFreeOrigin());
            }
            else
            {
                Vector2 Corner = GetFreeCorner();
                BuiltPlace = new DungeonPlace(Floor, OpenLandscape.GetFloorOrigin(Floor, Corner), new OpenLandscape(Floor, Land, Corner, WorldStream.Slot.ChunkSize));
            }

            // The place comes first: the chunks its rooms load take their ground from it.
            ListPlace.Add(BuiltPlace);
            BuiltPlace.Build();
            return BuiltPlace;
        }

        // The dungeon at a point of the world, or null.
        public DungeonPlace GetPlaceAt(Vector2 WorldPoint)
        {
            foreach (DungeonPlace BuiltPlace in ListPlace)
            {
                if (BuiltPlace.Contains(WorldPoint))
                {
                    return BuiltPlace;
                }
            }

            return null;
        }

        // How high the land of an open floor lies under a point of the chunk, from the samples it is drawn with. 0 everywhere else.
        public float GetLandHeight(MapInfo Chunk, Vector3 Point)
        {
            if (Chunk == null || Chunk.Landscape == null)
            {
                return 0f;
            }

            float Height;
            if (Chunk.Heights != null && Chunk.Heights.Sample(Point.X, Point.Y, out Height, out _, out _))
            {
                return Height;
            }

            Vector3 WorldPoint = ArenaGround.GetWorldPosition(Chunk, Point);
            DungeonPlace PointPlace = GetPlaceAt(new Vector2(WorldPoint.X, WorldPoint.Y));
            if (PointPlace == null || PointPlace.Landscape == null)
            {
                return 0f;
            }

            return PointPlace.Landscape.GetChunkHeight(new Vector2(WorldPoint.X, WorldPoint.Y));
        }

        // The dungeon at a point of the world when it is closed by rock, or null.
        public DungeonPlace GetHallsAt(Vector2 WorldPoint)
        {
            DungeonPlace PointPlace = GetPlaceAt(WorldPoint);
            if (PointPlace != null && PointPlace.Landscape != null)
            {
                return null;
            }

            return PointPlace;
        }

        // The dungeon the character stands in when it is closed by rock, or null.
        public DungeonPlace GetHallsOf(PlayerCharacter Visitor)
        {
            DungeonPlace VisitedPlace = GetPlaceOf(Visitor);
            if (VisitedPlace != null && VisitedPlace.Landscape != null)
            {
                return null;
            }

            return VisitedPlace;
        }

        // The dungeon the character stands in, or null.
        public DungeonPlace GetPlaceOf(PlayerCharacter Visitor)
        {
            float WorldX;
            float WorldZ;
            if (!RideGuide.WorldOf(Visitor, out WorldX, out WorldZ))
            {
                return null;
            }

            return GetPlaceAt(new Vector2(WorldX, WorldZ));
        }

        // Whether the rock of a dungeon hides the point from the viewer. The point is in the coordinates of its chunk.
        public bool IsHidden(PlayerCharacter Viewer, MapInfo PointChunk, Vector3 Point)
        {
            DungeonPlace ViewerPlace = GetPlaceOf(Viewer);
            return ViewerPlace != null && !ViewerPlace.IsInSight(ArenaGround.GetWorldPosition(Viewer), ArenaGround.GetWorldPosition(PointChunk, Point));
        }

        // Whether something stands in a dungeon where someone would go. The point is in the coordinates of its chunk.
        public bool IsFurnished(MapInfo PointChunk, Vector3 Point)
        {
            Vector3 WorldPoint = ArenaGround.GetWorldPosition(PointChunk, Point);
            DungeonPlace PointPlace = GetPlaceAt(new Vector2(WorldPoint.X, WorldPoint.Y));
            return PointPlace != null && PointPlace.IsFurnished(new Vector2(WorldPoint.X, WorldPoint.Y));
        }

        // Whether a dungeon stands between the eye of a camera and what it watches, both in the frame of the world's cameras.
        public bool IsCutOff(Vector3 Eye, Vector3 Watched)
        {
            DungeonPlace SeenPlace = GetPlaceAt(new Vector2(Eye.X, Eye.Z));
            return SeenPlace != null && SeenPlace.IsCutOff(new Vector3(Eye.X, Eye.Z, Eye.Y), new Vector3(Watched.X, Watched.Z, Watched.Y));
        }

        // The way of a character of a dungeon to a point of the same floor, in the coordinates of its own chunk. Empty anywhere else.
        public List<PathSegment> GetWay(PlayerCharacter Walker, MapInfo GoalChunk, Vector3 Goal)
        {
            List<PathSegment> ListSegment = new List<PathSegment>();
            DungeonPlace WalkedPlace = GetPlaceOf(Walker);
            if (WalkedPlace == null)
            {
                return ListSegment;
            }

            MapInfo Here = Walker.SharedMapContex.CurrentMapInfo;
            List<Vector3> ListPoint = WalkedPlace.GetWay(ArenaGround.GetWorldPosition(Walker), ArenaGround.GetWorldPosition(GoalChunk, Goal));
            if (ListPoint.Count == 0)
            {
                return ListSegment;
            }

            PathSegment Way = new PathSegment();
            foreach (Vector3 WorldPoint in ListPoint)
            {
                Way.Polyline.Add(ArenaGround.GetLocalPosition(Walker, WorldPoint));
            }

            ListSegment.Add(Way);
            return ListSegment;
        }

        // The dungeon that reaches into the chunk, or the dark or the land around it. Null when there is none.
        public DungeonPlace GetPlaceOn(int ChunkX, int ChunkZ, float ChunkSize)
        {
            foreach (DungeonPlace BuiltPlace in ListPlace)
            {
                if (BuiltPlace.Touches(ChunkX, ChunkZ, ChunkSize))
                {
                    return BuiltPlace;
                }
            }

            return null;
        }

        // The weapons left on the floor go with the group that leaves it: each to the one who let go of it, or else to the leader.
        public void PickUpWeapons(DungeonPlace LeftPlace, PlayerCharacter Leader)
        {
            foreach (MapInfo FloorChunk in WorldStream.ByCoord.Values)
            {
                if (FloorChunk.ListDroppedWeapon.Count == 0 || !LeftPlace.Touches(FloorChunk.ChunkX, FloorChunk.ChunkZ, WorldStream.Slot.ChunkSize))
                {
                    continue;
                }

                foreach (DroppedWeapon LeftWeapon in new List<DroppedWeapon>(FloorChunk.ListDroppedWeapon))
                {
                    PlayerCharacter Bearer = Leader;
                    if (LeftWeapon.LastHolder != null && GetGroupOf(LeftWeapon.LastHolder) != null)
                    {
                        Bearer = LeftWeapon.LastHolder;
                    }

                    if (Bearer.Inventory.CanCarryAdditionalWeapon(LeftWeapon.Weapon))
                    {
                        FloorChunk.RemoveDroppedWeapon(LeftWeapon.Weapon);
                        Bearer.Combat.Hold(LeftWeapon.Weapon);
                    }
                }
            }
        }

        // The other rooms of the dungeon the structure is a room of. Light crosses from one to the other, so they are baked together.
        public List<Structure> GetOtherRooms(Structure Room)
        {
            List<Structure> ListOtherRoom = new List<Structure>();
            foreach (DungeonPlace BuiltPlace in ListPlace)
            {
                if (BuiltPlace.ListRoom.Contains(Room))
                {
                    ListOtherRoom.AddRange(BuiltPlace.ListRoom);
                    ListOtherRoom.Remove(Room);
                }
            }

            return ListOtherRoom;
        }

        bool IsVisited(DungeonPlace StandingPlace)
        {
            foreach (DungeonGroup VisitingGroup in ListGroup)
            {
                if (VisitingGroup.Place == StandingPlace)
                {
                    return true;
                }
            }

            return false;
        }

        Vector2 GetFreeOrigin()
        {
            WorldSlot Slot = WorldStream.Slot;
            // A whole chunk is left out as well: the map's own edge shares no ground with a dungeon, whatever the size of the chunks.
            Vector2 FreeOrigin = new Vector2((Slot.ChunkMaxX + 2) * Slot.ChunkSize + EdgeDistance, Slot.ChunkMinZ * Slot.ChunkSize);
            while (GetPlaceAt(FreeOrigin) != null)
            {
                FreeOrigin.X += PlaceSpacing;
            }

            return FreeOrigin;
        }

        // The first corner of the next open floor's land, far enough for nobody to see it from the map or from another land.
        Vector2 GetFreeCorner()
        {
            WorldSlot Slot = WorldStream.Slot;
            // On a whole chunk and on a whole tile of the forests.
            float Grid = MathF.Max(Slot.ChunkSize, ForestCanopy.TileSize);
            float FirstX = MathF.Ceiling(((Slot.ChunkMaxX + 1) * Slot.ChunkSize + LandDistance) / Grid) * Grid;
            Vector2 FreeCorner = new Vector2(FirstX, MathF.Floor(Slot.ChunkMinZ * Slot.ChunkSize / Grid) * Grid);
            while (GetPlaceAt(FreeCorner + new Vector2(OpenLandscape.Size * 0.5f)) != null)
            {
                FreeCorner.X += LandDistance;
            }

            return FreeCorner;
        }
    }
}
