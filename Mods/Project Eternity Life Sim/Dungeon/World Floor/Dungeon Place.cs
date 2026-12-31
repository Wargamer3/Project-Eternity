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
        // How near people take a stair from.
        const float StairsReach = 2.5f * PracticeMath.UnitsPerMeter;
        // Where one that runs away is safe: this far at least from where it leaves.
        const float RefugeDistance = 14f * PracticeMath.UnitsPerMeter;
        // Each way takes a moment to find: one that runs away thinks of this many rooms.
        const int RefugeCount = 3;
        // A way that leads this close to a foe is no way out, past its first few meters.
        const float FoeRoom = 3f * PracticeMath.UnitsPerMeter;
        const float RunUp = 4f * PracticeMath.UnitsPerMeter;
        // How near people notice a gate.
        const float GateNoticeDistance = 4f * PracticeMath.UnitsPerMeter;

        // What was opened and who was freed stays with it once the place is taken down.
        public readonly DungeonFloor Floor;
        // The world position of the floor's first cell corner.
        public readonly Vector2 Origin;
        public readonly List<Structure> ListRoom;
        public readonly DungeonDwellers Dwellers;
        // The land around an open floor. Null for one closed by rock.
        public readonly OpenLandscape Landscape;
        readonly DungeonFloorLayout Layout;
        // Null where nobody can fall.
        readonly SkyFall Fall;
        // How high each of the open gates that are on their way up goes.
        readonly Dictionary<FurnitureItem, float> DicOpenHeightByGate;
        // OpenLock changes it.
        DungeonRoute Route;
        readonly DungeonSight Sight;
        readonly Vector2 Size;

        public DungeonPlace(DungeonFloor Floor, Vector2 Origin)
            : this(Floor, Origin, null)
        {
        }

        public DungeonPlace(DungeonFloor Floor, Vector2 Origin, OpenLandscape Landscape)
        {
            this.Floor = Floor;
            this.Origin = Origin;
            this.Landscape = Landscape;
            ListRoom = new List<Structure>();
            DicOpenHeightByGate = new Dictionary<FurnitureItem, float>();
            Dwellers = new DungeonDwellers(Floor);
            Layout = new DungeonFloorLayout(Floor);
            Route = new DungeonRoute(Layout.Plan, Layout.Furnishing);
            Sight = new DungeonSight(Layout.Plan);
            Size = new Vector2(Floor.Width, Floor.Height) * DungeonKit.CellSize;
            if (Landscape != null && Landscape.Sky != null)
            {
                Fall = new SkyFall(Landscape.Sky, Origin);
                new BridgeLayout(Landscape.Sky, Floor).AddTo(Layout.ListRoom);
            }
        }

        // The travelers and the creatures of the floor who fall off it.
        public void CatchFallen(NavMapGameManager Manager, List<PlayerCharacter> ListTraveler)
        {
            if (Fall != null)
            {
                List<PlayerCharacter> ListBody = new List<PlayerCharacter>(ListTraveler);
                ListBody.AddRange(Dwellers.GetBodies());
                Fall.Update(Manager, ListBody);
            }
        }

        // Whether the point stands in the dungeon, or in the dark or on the land around it.
        public bool Contains(Vector2 WorldPoint)
        {
            return IsNear(WorldPoint, WorldPoint);
        }

        public bool Touches(int ChunkX, int ChunkZ, float ChunkSize)
        {
            Vector2 ChunkCorner = new Vector2(ChunkX, ChunkZ) * ChunkSize;
            return IsNear(ChunkCorner, ChunkCorner + new Vector2(ChunkSize));
        }

        // Gives the chunk its share of the floor's ground.
        public void LayGround(MapInfo Info, WorldSlot Slot)
        {
            if (Landscape != null)
            {
                Landscape.LayGround(Info);
                return;
            }

            Info.Heights = HeightField.Create(Slot.ChunkSize, Slot.Spacing, GroundLevel);
        }

        // Puts up the rooms, each around its own middle so its light stays precise far from the map.
        public void Build()
        {
            if (Landscape != null)
            {
                Landscape.Show();
            }

            for (int R = 0; R < Layout.ListRoom.Count; R++)
            {
                DungeonRoomLayout RoomLayout = Layout.ListRoom[R];
                Vector2 Middle = Floor.Rooms[R].Center.ToVector2() * DungeonKit.CellSize;
                Vector2 RoomOrigin = Origin + Middle;
                DungeonSounds.GiveSounds(RoomLayout.ListFurniture);
                foreach (FurnitureItem RoomFurniture in RoomLayout.ListFurniture)
                {
                    RoomFurniture.Position += new Vector3(0f, 0f, GetGroundHeight(new Vector2(RoomFurniture.Position.X, RoomFurniture.Position.Y)));
                }

                foreach (BuildingItem RoomStone in RoomLayout.ListBuilding)
                {
                    RoomStone.Position += new Vector3(0f, 0f, GetGroundHeight(new Vector2(RoomStone.Position.X, RoomStone.Position.Y)));
                }

                RoomLayout.Shift(new Vector3(-Middle, 0f));
                ListRoom.Add(WorldStream.Structures.AddUnsaved(RoomOrigin.X, RoomOrigin.Y, RoomLayout.ListBuilding, RoomLayout.ListFurniture, RoomLayout.Name));
            }
        }

        public void Demolish()
        {
            Dwellers.Leave();
            if (Landscape != null)
            {
                Landscape.Release();
            }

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

        // Whether the point of the world is right in front of a stair.
        public bool HasStairsNear(Vector3 WorldPoint)
        {
            return IsAtStair(WorldPoint, Floor.At(Floor.UpX, Floor.UpY)) || IsAtStair(WorldPoint, Floor.At(Floor.DownX, Floor.DownY));
        }

        // Where the stair near the point leads.
        public DungeonStairs.Destinations GetStairsNear(Vector3 WorldPoint)
        {
            if (IsAtStair(WorldPoint, Floor.At(Floor.DownX, Floor.DownY)))
            {
                return DungeonStairs.Destinations.FloorBelow;
            }

            if (Floor.EntryLeaves)
            {
                return DungeonStairs.Destinations.Outside;
            }

            return DungeonStairs.Destinations.FloorAbove;
        }

        // The last floor has no stair down: its cell is null.
        bool IsAtStair(Vector3 WorldPoint, DungeonCell StairCell)
        {
            return StairCell != null && Vector3.Distance(GetWorldPoint(Layout.Furnishing.GetUseCell(StairCell)), WorldPoint) <= StairsReach;
        }

        // The middle of the closest room the runaway gets to by a way that doesn't lead past one of its foes. Null when there is none: it is cornered.
        public DungeonCell GetRefuge(Vector3 RunawayPoint, List<Vector3> ListFoePoint)
        {
            List<DungeonCell> ListRoomCell = GetRoomCells(RunawayPoint);
            for (int R = 0; R < ListRoomCell.Count && R < RefugeCount; R++)
            {
                List<Vector3> ListWay = GetWay(RunawayPoint, GetWorldPoint(ListRoomCell[R]));
                if (ListWay.Count > 0 && !LeadsPast(ListWay, ListFoePoint))
                {
                    return ListRoomCell[R];
                }
            }

            return null;
        }

        // The middle of each room far enough from the runaway, the closest first.
        List<DungeonCell> GetRoomCells(Vector3 RunawayPoint)
        {
            List<DungeonCell> ListRoomCell = new List<DungeonCell>();
            foreach (Rectangle RoomArea in Floor.Rooms)
            {
                DungeonCell MiddleCell = Floor.At(RoomArea.Center.X, RoomArea.Center.Y);
                if (MiddleCell == null || !MiddleCell.Walkable() || Layout.Furnishing.SetFurnishedCell.Contains(MiddleCell))
                {
                    continue;
                }

                if (Vector3.Distance(GetWorldPoint(MiddleCell), RunawayPoint) >= RefugeDistance)
                {
                    ListRoomCell.Add(MiddleCell);
                }
            }

            ListRoomCell.Sort(delegate (DungeonCell FirstCell, DungeonCell SecondCell)
            {
                return Vector3.Distance(GetWorldPoint(FirstCell), RunawayPoint).CompareTo(Vector3.Distance(GetWorldPoint(SecondCell), RunawayPoint));
            });
            return ListRoomCell;
        }

        static bool IsNearOneOf(List<Vector3> ListFoePoint, Vector3 WayPoint)
        {
            foreach (Vector3 FoePoint in ListFoePoint)
            {
                if (Vector3.Distance(WayPoint, FoePoint) < FoeRoom)
                {
                    return true;
                }
            }

            return false;
        }

        // It starts next to its foes: what counts is how close the way comes to one of them once the runaway is off.
        static bool LeadsPast(List<Vector3> ListWay, List<Vector3> ListFoePoint)
        {
            const float Step = .5f * PracticeMath.UnitsPerMeter;
            float WalkedLength = 0f;
            for (int W = 1; W < ListWay.Count; W++)
            {
                float StretchLength = Vector3.Distance(ListWay[W - 1], ListWay[W]);
                for (float Length = 0f; Length < StretchLength; Length += Step)
                {
                    if (WalkedLength + Length >= RunUp && IsNearOneOf(ListFoePoint, Vector3.Lerp(ListWay[W - 1], ListWay[W], Length / StretchLength)))
                    {
                        return true;
                    }
                }

                WalkedLength += StretchLength;
            }

            return false;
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

        // How much rock stands between two points of the world, in units.
        public float GetRockBetween(Vector3 FirstPoint, Vector3 SecondPoint)
        {
            if (Landscape != null)
            {
                return 0f;
            }

            return Sight.GetRockBetween(GetFloorPoint(FirstPoint), GetFloorPoint(SecondPoint));
        }

        // What the room or the hall around a point of the world is like. Null in the rock.
        public DungeonTheme GetThemeAt(Vector3 WorldPoint)
        {
            Vector3 FloorPoint = GetFloorPoint(WorldPoint);
            DungeonCell Cell = Layout.Plan.Ground.GetCell(new Vector2(FloorPoint.X, FloorPoint.Y));
            if (Cell == null || !Cell.Walkable())
            {
                return null;
            }

            return Layout.Plan.GetTheme(Cell);
        }

        // Every place people can stand at this far from a point of the world.
        public List<Vector3> GetPointsAround(Vector3 WorldPoint, float NearestDistance, float FarthestDistance)
        {
            List<Vector3> ListPoint = new List<Vector3>();
            foreach (DungeonCell FloorCell in Floor.Cells)
            {
                if (!FloorCell.Walkable())
                {
                    continue;
                }

                Vector3 CellPoint = GetWorldPoint(FloorCell);
                float Distance = Vector3.Distance(CellPoint, WorldPoint);
                if (Distance >= NearestDistance && Distance <= FarthestDistance)
                {
                    ListPoint.Add(CellPoint);
                }
            }

            return ListPoint;
        }

        // Whether a wall, a ceiling or the rock stands between two points of the world, the eye of a camera and what it watches.
        public bool IsCutOff(Vector3 Eye, Vector3 Watched)
        {
            return Landscape == null && Sight.IsCutOff(GetFloorPoint(Eye), GetFloorPoint(Watched));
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
                DungeonSounds.Show(DungeonSounds.ChestOpening, GetWorldPoint(Floor.At(Loot.X, Loot.Y)));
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
            foreach (DungeonGate OpenedGate in GateLock.ListGate)
            {
                DungeonSounds.Show(DungeonSounds.GateRising, GetWorldPoint(new Vector3(OpenedGate.GetMiddle(), 0f)));
            }

            foreach (KeyValuePair<FurnitureItem, DungeonLock> HungGate in Layout.Furnishing.DicLockByGate)
            {
                if (HungGate.Value == GateLock)
                {
                    DicOpenHeightByGate.Add(HungGate.Key, HungGate.Key.Position.Z + DungeonKit.GateLift);
                }
            }

            Route = new DungeonRoute(Layout.Plan, Layout.Furnishing);
        }

        public void Update(double ElapsedSeconds)
        {
            float Climb = GateSpeed * Convert.ToSingle(ElapsedSeconds);
            foreach (FurnitureItem RisingGate in new List<FurnitureItem>(DicOpenHeightByGate.Keys))
            {
                float OpenHeight = DicOpenHeightByGate[RisingGate];
                RisingGate.Position = new Vector3(RisingGate.Position.X, RisingGate.Position.Y, MathF.Min(RisingGate.Position.Z + Climb, OpenHeight));
                if (RisingGate.Position.Z == OpenHeight)
                {
                    RisingGate.Moved();
                    DicOpenHeightByGate.Remove(RisingGate);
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
            return FloorPoint + new Vector3(Origin, GetGroundHeight(new Vector2(FloorPoint.X, FloorPoint.Y)));
        }

        Vector3 GetFloorPoint(Vector3 WorldPoint)
        {
            Vector2 GroundPoint = new Vector2(WorldPoint.X, WorldPoint.Y) - Origin;
            return new Vector3(GroundPoint, WorldPoint.Z - GetGroundHeight(GroundPoint));
        }

        // How far from the edge of the water a point of the world is, in meters: under 0 in the sea. Only on a floor with a coast.
        public float GetInland(Vector3 WorldPoint)
        {
            Vector2 FloorPoint = new Vector2(WorldPoint.X, WorldPoint.Y) - Origin;
            return Landscape.Ground.GetInland(FloorPoint.X, FloorPoint.Y);
        }

        // At a point of the floor, without its raised rooms.
        float GetGroundHeight(Vector2 FloorPoint)
        {
            if (Landscape == null)
            {
                return GroundLevel;
            }

            return Landscape.Ground.GetHeight(FloorPoint.X, FloorPoint.Y);
        }

        bool IsNear(Vector2 Min, Vector2 Max)
        {
            if (Landscape != null)
            {
                return Landscape.IsNear(Min, Max);
            }

            return Max.X >= Origin.X - Surroundings && Max.Y >= Origin.Y - Surroundings && Min.X <= Origin.X + Size.X + Surroundings && Min.Y <= Origin.Y + Size.Y + Surroundings;
        }
    }
}
