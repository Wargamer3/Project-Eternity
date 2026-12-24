using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Builds a generated floor out of the kit's stones, room by room, along the outline of its rooms and halls.
    public sealed class DungeonFloorLayout
    {
        public readonly DungeonFloorPlan Plan;
        // One room layout per room of the floor, in the floor's units.
        public readonly List<DungeonRoomLayout> ListRoom;
        public readonly DungeonFurnishing Furnishing;

        public DungeonFloorLayout(DungeonFloor Floor)
        {
            Plan = new DungeonFloorPlan(Floor);
            Furnishing = new DungeonFurnishing(Plan);
            ListRoom = new List<DungeonRoomLayout>();
            for (int R = 0; R < Plan.GetGroupCount(); R++)
            {
                ListRoom.Add(new DungeonRoomLayout("Dungeon Floor " + (Floor.Index + 1) + " Room " + (R + 1)));
            }

            foreach (DungeonCell OpenCell in Floor.Cells)
            {
                if (OpenCell.Walkable())
                {
                    LayCell(OpenCell);
                }
            }

            LayRaisedGround();
            LayWalls();
            LayFurniture();
        }

        // The middle of a cell, in the floor's units.
        public static Vector2 GetCenter(DungeonCell Cell)
        {
            return new Vector2(Cell.X + 0.5f, Cell.Y + 0.5f) * DungeonKit.CellSize;
        }

        DungeonRoomLayout GetRoom(DungeonCell Cell)
        {
            return ListRoom[Plan.GetGroupIndex(Cell)];
        }

        void LayCell(DungeonCell Cell)
        {
            DungeonRoomLayout Room = GetRoom(Cell);
            Vector2 Center = GetCenter(Cell);
            int Hash = Plan.Floor.VisualHash(Cell.X, Cell.Y);
            if (Cell.Role == DungeonRole.StairDown)
            {
                LayShaft(Cell, Room);
            }
            else
            {
                Room.ListBuilding.Add(DungeonKit.CreatePaving(Center, Plan.GetLevel(Cell), Hash % 4));
            }

            Room.ListBuilding.Add(DungeonKit.CreateCeiling(Center, Plan.GetCeiling(Cell), Hash / 4 % 4));
            if (Plan.IsStep(Cell))
            {
                Vector2 Climb = DungeonSides.GetOutward(Plan.GetClimbSide(Cell)).ToVector2();
                Room.ListBuilding.Add(DungeonKit.CreateSteps(Center, Climb, Plan.GetLevel(Cell)));
            }
            else if (Cell.Role == DungeonRole.Door)
            {
                LayDoorways(Cell, Room);
            }
        }

        // An arch stands where a hall one cell wide enters a room, in line with the room's wall.
        void LayDoorways(DungeonCell DoorCell, DungeonRoomLayout Room)
        {
            Point Cell = new Point(DoorCell.X, DoorCell.Y);
            foreach (DungeonSides.Sides Side in Enum.GetValues<DungeonSides.Sides>())
            {
                if (Plan.IsOpen(Cell, Side) && Plan.GetNeighbor(Cell, Side).RoomId >= 0)
                {
                    Vector2 IntoRoom = DungeonSides.GetOutward(Side).ToVector2();
                    Room.ListBuilding.Add(DungeonKit.CreateDoorway(GetCenter(DoorCell) + IntoRoom * DungeonKit.CellSize * 0.5f, IntoRoom, Plan.GetLevel(DoorCell)));
                }
            }
        }

        // The hole the stairs go down in, open toward the side they are taken from and walled in on the others.
        void LayShaft(DungeonCell StairCell, DungeonRoomLayout Room)
        {
            Vector2 UseDirection = Furnishing.GetUseDirection(StairCell).ToVector2();
            float Level = Plan.GetLevel(StairCell);
            foreach (DungeonSides.Sides Side in Enum.GetValues<DungeonSides.Sides>())
            {
                Vector2 Outward = DungeonSides.GetOutward(Side).ToVector2();
                Vector2 Edge = GetCenter(StairCell) + Outward * DungeonKit.CellSize * 0.5f;
                if (Outward == -UseDirection)
                {
                    Room.ListBuilding.Add(DungeonKit.CreateShaftLintel(Edge, -Outward, Level));
                }
                else
                {
                    Room.ListBuilding.Add(DungeonKit.CreateShaftWall(Edge, -Outward, Level));
                }

                if (Outward != UseDirection && Plan.IsOpen(new Point(StairCell.X, StairCell.Y), Side))
                {
                    Room.ListBuilding.Add(DungeonKit.CreateParapet(Edge, -Outward, Level));
                }
            }
        }

        // One block of rock under each row of raised cells.
        void LayRaisedGround()
        {
            for (int Y = 0; Y < Plan.Floor.Height; Y++)
            {
                int FirstX = 0;
                while (FirstX < Plan.Floor.Width)
                {
                    DungeonCell First = Plan.Floor.At(FirstX, Y);
                    if (!First.Walkable() || Plan.GetLevel(First) == 0f)
                    {
                        FirstX++;
                        continue;
                    }

                    int EndX = FirstX + 1;
                    while (EndX < Plan.Floor.Width && IsSameGround(First, Plan.Floor.At(EndX, Y)))
                    {
                        EndX++;
                    }

                    Vector2 NearCorner = new Vector2(FirstX, Y) * DungeonKit.CellSize;
                    NearCorner += new Vector2(GetRockInset(First, DungeonSides.Sides.West), GetRockInset(First, DungeonSides.Sides.North));
                    Vector2 FarCorner = new Vector2(EndX, Y + 1) * DungeonKit.CellSize;
                    FarCorner -= new Vector2(GetRockInset(Plan.Floor.At(EndX - 1, Y), DungeonSides.Sides.East), GetRockInset(First, DungeonSides.Sides.South));
                    Vector2 Size = FarCorner - NearCorner;
                    GetRoom(First).ListBuilding.Add(DungeonKit.CreateRaisedGround((NearCorner + FarCorner) * 0.5f, Size.X, Size.Y, Plan.GetLevel(First)));
                    FirstX = EndX;
                }
            }
        }

        bool IsSameGround(DungeonCell First, DungeonCell Next)
        {
            if (!Next.Walkable() || Plan.GetLevel(Next) != Plan.GetLevel(First) || Plan.GetGroupIndex(Next) != Plan.GetGroupIndex(First))
            {
                return false;
            }

            return Plan.EndsAtLedge(Next, DungeonSides.Sides.North) == Plan.EndsAtLedge(First, DungeonSides.Sides.North)
                && Plan.EndsAtLedge(Next, DungeonSides.Sides.South) == Plan.EndsAtLedge(First, DungeonSides.Sides.South);
        }

        float GetRockInset(DungeonCell RaisedCell, DungeonSides.Sides Side)
        {
            if (Plan.EndsAtLedge(RaisedCell, Side))
            {
                return DungeonKit.RockInset;
            }

            return 0f;
        }

        void LayWalls()
        {
            DungeonWallLayer Layer = new DungeonWallLayer(Plan.Floor);
            List<DungeonTorchLayout> ListTorchLayout = new List<DungeonTorchLayout>();
            foreach (DungeonRoomLayout LitRoom in ListRoom)
            {
                ListTorchLayout.Add(new DungeonTorchLayout(Plan, LitRoom));
            }

            foreach (DungeonWallRun WallRun in new DungeonOutline(Plan, Plan.GetWallSides()).GetRuns())
            {
                Layer.LayWall(WallRun, ListRoom[WallRun.GroupIndex]);
                ListTorchLayout[WallRun.GroupIndex].HangTorches(WallRun);
            }

            foreach (DungeonWallRun VaultRun in new DungeonOutline(Plan, Plan.GetVaultSides()).GetRuns())
            {
                Layer.LayWall(VaultRun, ListRoom[VaultRun.GroupIndex]);
            }

            foreach (DungeonWallRun LedgeRun in new DungeonOutline(Plan, Plan.GetLedgeSides()).GetRuns())
            {
                Layer.LayLedge(LedgeRun, ListRoom[LedgeRun.GroupIndex]);
            }
        }

        void LayFurniture()
        {
            GetRoom(Plan.Floor.At(Plan.Floor.UpX, Plan.Floor.UpY)).ListFurniture.Add(Furnishing.StairsUp);
            if (Furnishing.StairsDown != null)
            {
                GetRoom(Plan.Floor.At(Plan.Floor.DownX, Plan.Floor.DownY)).ListFurniture.Add(Furnishing.StairsDown);
            }

            foreach (KeyValuePair<FurnitureItem, DungeonObject> ChestLoot in Furnishing.DicLootByChest)
            {
                GetRoom(Plan.Floor.At(ChestLoot.Value.X, ChestLoot.Value.Y)).ListFurniture.Add(ChestLoot.Key);
            }
        }
    }
}
