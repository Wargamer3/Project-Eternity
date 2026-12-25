using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A dungeon floor standing in the world, past the edge of the map, on flat ground of its own.
    public sealed class DungeonPlace
    {
        // The ground of every dungeon: above the sea, and low enough for its raised rooms to count as the ground floor.
        public const float GroundLevel = PracticeMath.UnitsPerMeter;
        // The flat ground and the dark go on this far around the floor.
        const float Surroundings = 8f * PracticeMath.UnitsPerMeter;
        // How fast a gate goes up, in units per second.
        const float GateSpeed = 1.4f * PracticeMath.UnitsPerMeter;
        // How near people notice a gate.
        const float GateNoticeDistance = 4f * PracticeMath.UnitsPerMeter;

        // What was opened and who was freed stays with it once the place is taken down.
        public readonly DungeonFloor Floor;
        // The world position of the floor's first cell corner.
        public readonly Vector2 Origin;
        public readonly List<Structure> ListRoom;
        public readonly DungeonDwellers Dwellers;
        readonly DungeonFloorLayout Layout;
        // The open gates on their way up.
        readonly List<FurnitureItem> ListRisingGate;
        // OpenLock changes it.
        DungeonRoute Route;
        readonly DungeonSight Sight;
        readonly Vector2 Size;

        public DungeonPlace(DungeonFloor Floor, Vector2 Origin)
        {
            this.Floor = Floor;
            this.Origin = Origin;
            ListRoom = new List<Structure>();
            ListRisingGate = new List<FurnitureItem>();
            Dwellers = new DungeonDwellers(Floor);
            Layout = new DungeonFloorLayout(Floor);
            Route = new DungeonRoute(Layout.Plan, Layout.Furnishing);
            Sight = new DungeonSight(Layout.Plan);
            Size = new Vector2(Floor.Width, Floor.Height) * DungeonKit.CellSize;
        }

        // Whether the point stands in the dungeon or in the dark around it.
        public bool Contains(Vector2 WorldPoint)
        {
            return IsNear(WorldPoint, WorldPoint);
        }

        public bool Touches(int ChunkX, int ChunkZ, float ChunkSize)
        {
            Vector2 ChunkCorner = new Vector2(ChunkX, ChunkZ) * ChunkSize;
            return IsNear(ChunkCorner, ChunkCorner + new Vector2(ChunkSize));
        }

        // Puts up the rooms, each around its own middle so its light stays precise far from the map.
        public void Build()
        {
            for (int R = 0; R < Layout.ListRoom.Count; R++)
            {
                DungeonRoomLayout RoomLayout = Layout.ListRoom[R];
                Vector2 Middle = Floor.Rooms[R].Center.ToVector2() * DungeonKit.CellSize;
                Vector2 RoomOrigin = Origin + Middle;
                RoomLayout.Shift(new Vector3(-Middle, GroundLevel));
                ListRoom.Add(WorldStream.Structures.AddUnsaved(RoomOrigin.X, RoomOrigin.Y, RoomLayout.ListBuilding, RoomLayout.ListFurniture, RoomLayout.Name));
            }
        }

        public void Demolish()
        {
            Dwellers.Leave();
            foreach (Structure BuiltRoom in ListRoom)
            {
                foreach (FurnitureItem RoomFurniture in BuiltRoom.Furniture)
                {
                    FurnitureUse.ReleaseAll(RoomFurniture);
                }

                WorldStream.Structures.RemoveEmptyStructure(BuiltRoom);
            }

            ListRoom.Clear();
        }

        // Where people stand on the cell, in the world, its height last.
        public Vector3 GetWorldPoint(DungeonCell Cell)
        {
            return GetWorldPoint(new Vector3(DungeonFloorLayout.GetCenter(Cell), Layout.Plan.GetLevel(Cell)));
        }

        // Where a group arrives by the stairs of the cell, one point each, the nearest first.
        public List<Vector3> GetArrivalPoints(DungeonCell StairCell, int Count)
        {
            List<Vector3> ListPoint = new List<Vector3>();
            foreach (DungeonCell ArrivalCell in Route.GetStandingCells(Layout.Furnishing.GetUseCell(StairCell), Count))
            {
                ListPoint.Add(GetWorldPoint(ArrivalCell));
            }

            return ListPoint;
        }

        // The points to walk through from one point of the world to another, both on this floor. Empty when no way leads there.
        public List<Vector3> GetWay(Vector3 Start, Vector3 Goal)
        {
            List<Vector3> ListPoint = new List<Vector3>();
            foreach (Vector3 FloorPoint in Route.Find(GetFloorPoint(Start), GetFloorPoint(Goal)))
            {
                ListPoint.Add(GetWorldPoint(FloorPoint));
            }

            return ListPoint;
        }

        // Whether nothing of the floor hides two points of the world from each other. Nobody minds those behind a closed gate.
        public bool IsInSight(Vector3 Viewer, Vector3 Seen)
        {
            Vector3 ViewerPoint = GetFloorPoint(Viewer);
            Vector3 SeenPoint = GetFloorPoint(Seen);
            return !Floor.IsBarred(new Vector2(ViewerPoint.X, ViewerPoint.Y), new Vector2(SeenPoint.X, SeenPoint.Y)) && Sight.IsOpen(ViewerPoint, SeenPoint);
        }

        // Whether a wall, a ceiling or the rock stands between two points of the world, the eye of a camera and what it watches.
        public bool IsCutOff(Vector3 Eye, Vector3 Watched)
        {
            return Sight.IsCutOff(GetFloorPoint(Eye), GetFloorPoint(Watched));
        }

        // Whether a stair, a chest or what fills a room stands on the ground at a point of the world.
        public bool IsFurnished(Vector2 WorldPoint)
        {
            DungeonCell GroundCell = Layout.Plan.Ground.GetCell(WorldPoint - Origin);
            return GroundCell != null && Layout.Furnishing.SetFurnishedCell.Contains(GroundCell);
        }

        public bool IsChestClosed(FurnitureItem Chest)
        {
            return !Layout.Furnishing.DicLootByChest[Chest].Opened;
        }

        // Lifts the lid and gives what the chest holds to the household and to the one who opens it. Returns what to tell the player.
        public string OpenChest(FurnitureItem Chest, HouseholdState Home, PlayerCharacter Opener)
        {
            DungeonObject Loot = Layout.Furnishing.DicLootByChest[Chest];
            string Note = DungeonObjects.TakeLoot(Loot, Home, Opener);
            if (!IsChestClosed(Chest))
            {
                DungeonKit.OpenChest(Chest);
                if (Loot.HoldsKey)
                {
                    Floor.KeyCount++;
                    Note += " And an iron key: it opens a gate of this floor.";
                }
            }

            return Note;
        }

        public bool HasWater(FurnitureItem Fountain)
        {
            return !Layout.Furnishing.DicFountainByFurniture[Fountain].IsDry;
        }

        public void EmptyFountain(FurnitureItem Fountain, double WorldHour)
        {
            Layout.Furnishing.DicFountainByFurniture[Fountain].RunDry(WorldHour);
            DungeonKit.ShowWater(Fountain, true);
            Fountain.Moved();
        }

        // The water comes back to those that had the time to fill.
        public void FillFountains(double WorldHour)
        {
            foreach (KeyValuePair<FurnitureItem, DungeonFountain> StandingFountain in Layout.Furnishing.DicFountainByFurniture)
            {
                if (StandingFountain.Value.IsDry && StandingFountain.Value.HasFilled(WorldHour))
                {
                    StandingFountain.Value.IsDry = false;
                    DungeonKit.ShowWater(StandingFountain.Key, false);
                    StandingFountain.Key.Moved();
                }
            }
        }

        public DungeonLock GetLock(FurnitureItem Gate)
        {
            return Layout.Furnishing.DicLockByGate[Gate];
        }

        // All the gates of the lock go up.
        public void OpenLock(DungeonLock GateLock)
        {
            GateLock.IsOpen = true;
            foreach (KeyValuePair<FurnitureItem, DungeonLock> HungGate in Layout.Furnishing.DicLockByGate)
            {
                if (HungGate.Value == GateLock)
                {
                    ListRisingGate.Add(HungGate.Key);
                }
            }

            Route = new DungeonRoute(Layout.Plan, Layout.Furnishing);
        }

        public void Update(double ElapsedSeconds)
        {
            const float OpenHeight = GroundLevel + DungeonKit.GateLift;
            float Climb = GateSpeed * Convert.ToSingle(ElapsedSeconds);
            for (int G = ListRisingGate.Count - 1; G >= 0; G--)
            {
                FurnitureItem RisingGate = ListRisingGate[G];
                RisingGate.Position = new Vector3(RisingGate.Position.X, RisingGate.Position.Y, MathF.Min(RisingGate.Position.Z + Climb, OpenHeight));
                if (RisingGate.Position.Z == OpenHeight)
                {
                    RisingGate.Moved();
                    ListRisingGate.RemoveAt(G);
                }
            }
        }

        // The lock of a closed gate near the point of the world, or null.
        public DungeonLock GetClosedLockNear(Vector3 WorldPoint)
        {
            Vector3 FloorPoint = GetFloorPoint(WorldPoint);
            foreach (DungeonLock FloorLock in Floor.ListLock)
            {
                foreach (DungeonGate LockedGate in FloorLock.ListGate)
                {
                    if (!FloorLock.IsOpen && Vector2.Distance(LockedGate.GetMiddle(), new Vector2(FloorPoint.X, FloorPoint.Y)) <= GateNoticeDistance)
                    {
                        return FloorLock;
                    }
                }
            }

            return null;
        }

        // What there is to say of a closed gate: who or what holds a key on this floor.
        public string DescribeKeys()
        {
            if (Floor.KeyCount > 0)
            {
                return "An iron gate bars the way. The key you found opens it.";
            }

            foreach (DungeonSpawn WaitingSpawn in Floor.Spawns)
            {
                if (WaitingSpawn.HoldsKey && !WaitingSpawn.Paid)
                {
                    return "An iron gate bars the way. One of the creatures of this floor has a key.";
                }
            }

            foreach (DungeonObject FloorChest in Floor.Objects)
            {
                if (FloorChest.HoldsKey && !FloorChest.Opened)
                {
                    return "An iron gate bars the way. There is a key in a chest of this floor.";
                }
            }

            return "An iron gate bars the way.";
        }

        Vector3 GetWorldPoint(Vector3 FloorPoint)
        {
            return FloorPoint + new Vector3(Origin, GroundLevel);
        }

        Vector3 GetFloorPoint(Vector3 WorldPoint)
        {
            return WorldPoint - new Vector3(Origin, GroundLevel);
        }

        bool IsNear(Vector2 Min, Vector2 Max)
        {
            return Max.X >= Origin.X - Surroundings && Max.Y >= Origin.Y - Surroundings && Min.X <= Origin.X + Size.X + Surroundings && Min.Y <= Origin.Y + Size.Y + Surroundings;
        }
    }
}
