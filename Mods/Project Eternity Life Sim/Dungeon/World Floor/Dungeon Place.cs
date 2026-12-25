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

        // What was opened and who was freed stays with it once the place is taken down.
        public readonly DungeonFloor Floor;
        // The world position of the floor's first cell corner.
        public readonly Vector2 Origin;
        public readonly List<Structure> ListRoom;
        public readonly DungeonDwellers Dwellers;
        readonly DungeonFloorLayout Layout;
        readonly DungeonRoute Route;
        readonly DungeonSight Sight;
        readonly Vector2 Size;

        public DungeonPlace(DungeonFloor Floor, Vector2 Origin)
        {
            this.Floor = Floor;
            this.Origin = Origin;
            ListRoom = new List<Structure>();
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

        // Whether nothing of the floor hides two points of the world from each other.
        public bool IsInSight(Vector3 Viewer, Vector3 Seen)
        {
            return Sight.IsOpen(GetFloorPoint(Viewer), GetFloorPoint(Seen));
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
            string Note = DungeonObjects.TakeLoot(Layout.Furnishing.DicLootByChest[Chest], Home, Opener);
            if (!IsChestClosed(Chest))
            {
                DungeonKit.OpenChest(Chest);
            }

            return Note;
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
