using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Builds a floor out of the masonry of its rooms' themes, room by room, along the walls of its rooms and halls.
    public sealed class DungeonFloorLayout
    {
        public readonly DungeonFloorPlan Plan;
        // One room layout per room of the floor, in the floor's units.
        public readonly List<DungeonRoomLayout> ListRoom;
        public readonly DungeonFurnishing Furnishing;
        // Where the lamps hang, on the front of their walls.
        readonly List<Vector2> ListLampPoint;

        public DungeonFloorLayout(DungeonFloor Floor)
        {
            Plan = new DungeonFloorPlan(Floor);
            Furnishing = new DungeonFurnishing(Plan);
            ListRoom = new List<DungeonRoomLayout>();
            ListLampPoint = new List<Vector2>();
            for (int R = 0; R < Plan.GetGroupCount(); R++)
            {
                ListRoom.Add(new DungeonRoomLayout("Dungeon Floor " + (Floor.Index + 1) + " Room " + (R + 1)));
            }

            if (Floor.GetLand() == null)
            {
                LayHalls();
            }
            else
            {
                LayRuins();
            }

            LayFurniture();
        }

        // Under the open sky, the land closes the floor. Walls only stand around some of its places.
        void LayRuins()
        {
            for (int R = 0; R < Plan.Floor.Rooms.Count; R++)
            {
                new RuinLayout(Plan, R, ListRoom[R]).LayWalls();
                Shipwreck Ship = Shipwreck.FindIn(Plan.Floor, R);
                if (Ship != null)
                {
                    Ship.Lay(ListRoom[R]);
                }

                HighHall Hall = HighHall.FindIn(Plan.Floor, R);
                if (Hall != null)
                {
                    Hall.Lay(ListRoom[R]);
                }
            }
        }

        // What closes the rooms and the halls.
        void LayHalls()
        {
            foreach (DungeonCell OpenCell in Plan.Floor.Cells)
            {
                if (OpenCell.Walkable())
                {
                    LayCell(OpenCell);
                }
            }

            foreach (DungeonOpening Opening in Plan.Ground.ListOpening)
            {
                LayOpening(Opening);
            }

            foreach (Point PillarCell in Plan.Ground.ListPillar)
            {
                LayPillar(PillarCell);
            }

            LayRaisedGround();
            LayWalls();
        }

        // The middle of a cell, in the floor's units.
        public static Vector2 GetCenter(DungeonCell Cell)
        {
            return DungeonKit.GetCenter(new Point(Cell.X, Cell.Y));
        }

        DungeonRoomLayout GetRoom(DungeonCell Cell)
        {
            return ListRoom[Plan.GetGroupIndex(Cell)];
        }

        DungeonMasonry GetMasonry(DungeonCell Cell)
        {
            return Plan.GetTheme(Cell).Masonry;
        }

        void LayCell(DungeonCell Cell)
        {
            DungeonRoomLayout Room = GetRoom(Cell);
            DungeonMasonry Masonry = GetMasonry(Cell);
            Point Place = new Point(Cell.X, Cell.Y);
            int Hash = Plan.Floor.VisualHash(Cell.X, Cell.Y);
            if (Cell.Role == DungeonRole.StairDown)
            {
                LayShaft(Cell, Room);
            }
            else if (!Plan.IsStep(Cell))
            {
                Room.ListBuilding.Add(Masonry.CreateGround(Place, Plan.GetLevel(Cell), Hash));
            }

            Room.ListBuilding.Add(Masonry.CreateCeiling(Place, Plan.GetCeiling(Cell), Hash));
            if (Plan.IsStep(Cell))
            {
                // Without ground below: people would look for a way under a wide flight.
                Vector2 Climb = DungeonSides.GetOutward(Plan.GetClimbSide(Cell)).ToVector2();
                Room.ListBuilding.Add(Masonry.CreateSteps(GetCenter(Cell), Climb, Plan.GetLevel(Cell)));
                Room.ListBuilding.Add(DungeonKit.CreateStepRock(GetCenter(Cell), Climb, Plan.GetLevel(Cell)));
            }
            else if (Cell.Role == DungeonRole.Door)
            {
                LayDoorways(Cell, Room);
            }
        }

        // The ground and the ceilings of the rock before the walls. What reaches past the walls is behind them.
        void LayOpening(DungeonOpening Opening)
        {
            DungeonRoomLayout Room = GetRoom(Opening.NearCell);
            DungeonMasonry Masonry = GetMasonry(Opening.NearCell);
            int Hash = Plan.Floor.VisualHash(Opening.Cell.X, Opening.Cell.Y);
            Room.ListBuilding.Add(Masonry.CreateGround(Opening.Cell, Plan.GetLevel(Opening.NearCell), Hash));
            foreach (float Ceiling in Opening.ListCeiling)
            {
                Room.ListBuilding.Add(Masonry.CreateCeiling(Opening.Cell, Ceiling, Hash));
            }
        }

        void LayPillar(Point PillarCell)
        {
            DungeonCell NearCell = Plan.Ground.GetGroundCell(PillarCell);
            DungeonRoomLayout Room = GetRoom(NearCell);
            DungeonMasonry Masonry = GetMasonry(NearCell);
            int Hash = Plan.Floor.VisualHash(PillarCell.X, PillarCell.Y);
            Room.ListBuilding.Add(Masonry.CreateGround(PillarCell, Plan.GetLevel(NearCell), Hash));
            Room.ListBuilding.Add(Masonry.CreateCeiling(PillarCell, Plan.GetCeiling(NearCell), Hash));
            Masonry.LayPillar(DungeonKit.GetCenter(PillarCell), Plan.GetCeiling(NearCell), Hash, Room.ListBuilding);
        }

        // Where a hall one cell wide enters a room, in line with the room's wall and like it.
        void LayDoorways(DungeonCell DoorCell, DungeonRoomLayout Room)
        {
            Point Cell = new Point(DoorCell.X, DoorCell.Y);
            foreach (DungeonSides.Sides Side in Enum.GetValues<DungeonSides.Sides>())
            {
                if (Plan.IsOpen(Cell, Side) && LeadsIntoDoorwayRoom(Plan.GetNeighbor(Cell, Side)))
                {
                    Vector2 IntoRoom = DungeonSides.GetOutward(Side).ToVector2();
                    Vector2 Doorstep = GetCenter(DoorCell) + IntoRoom * DungeonKit.CellSize * 0.5f;
                    GetMasonry(Plan.GetNeighbor(Cell, Side)).LayDoorway(Doorstep, IntoRoom, Plan.GetLevel(DoorCell), Room.ListBuilding);
                }
            }
        }

        bool LeadsIntoDoorwayRoom(DungeonCell RoomCell)
        {
            return RoomCell.RoomId >= 0 && Plan.GetTheme(RoomCell).Architect.HasDoorways;
        }

        // The hole the stairs go down in, open toward the side they are taken from and walled in on the others.
        void LayShaft(DungeonCell StairCell, DungeonRoomLayout Room)
        {
            DungeonMasonry Masonry = GetMasonry(StairCell);
            Vector2 UseDirection = Furnishing.GetUseDirection(StairCell).ToVector2();
            float Level = Plan.GetLevel(StairCell);
            foreach (DungeonSides.Sides Side in Enum.GetValues<DungeonSides.Sides>())
            {
                Vector2 Outward = DungeonSides.GetOutward(Side).ToVector2();
                Vector2 Edge = GetCenter(StairCell) + Outward * DungeonKit.CellSize * 0.5f;
                if (Outward == -UseDirection)
                {
                    Room.ListBuilding.Add(Masonry.CreateShaftLintel(Edge, -Outward, Level));
                }
                else
                {
                    Room.ListBuilding.Add(Masonry.CreateShaftWall(Edge, -Outward, Level));
                }

                if (Outward != UseDirection && Plan.IsOpen(new Point(StairCell.X, StairCell.Y), Side))
                {
                    Room.ListBuilding.Add(Masonry.CreateParapet(Edge, -Outward, Level));
                }
            }
        }

        // One block of rock under each row of raised cells, but none in the shaft the stairs go down in.
        void LayRaisedGround()
        {
            DungeonRaisedGround RaisedGround = new DungeonRaisedGround(Plan);
            for (int Y = 0; Y < Plan.Floor.Height; Y++)
            {
                int FirstX = 0;
                while (FirstX < Plan.Floor.Width)
                {
                    DungeonCell First = Plan.Floor.At(FirstX, Y);
                    if (!First.Walkable() || Plan.GetLevel(First) == 0f || First.Role == DungeonRole.StairDown)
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
                    DungeonRoomLayout Room = ListRoom[RaisedGround.GetGroupIndex(First)];
                    Room.ListBuilding.Add(DungeonKit.CreateRaisedGround((NearCorner + FarCorner) * 0.5f, Size.X, Size.Y, Plan.GetLevel(First)));
                    FirstX = EndX;
                }
            }
        }

        bool IsSameGround(DungeonCell First, DungeonCell Next)
        {
            if (!Next.Walkable() || Next.Role == DungeonRole.StairDown || Plan.GetLevel(Next) != Plan.GetLevel(First) || Plan.GetGroupIndex(Next) != Plan.GetGroupIndex(First))
            {
                return false;
            }

            return EndsBehindStones(Next, DungeonSides.Sides.North) == EndsBehindStones(First, DungeonSides.Sides.North)
                && EndsBehindStones(Next, DungeonSides.Sides.South) == EndsBehindStones(First, DungeonSides.Sides.South);
        }

        // The stones of a ledge, or those of the shaft the stairs go down in.
        bool EndsBehindStones(DungeonCell RaisedCell, DungeonSides.Sides Side)
        {
            Point Cell = new Point(RaisedCell.X, RaisedCell.Y);
            return Plan.EndsAtLedge(RaisedCell, Side) || (Plan.IsOpen(Cell, Side) && Plan.GetNeighbor(Cell, Side).Role == DungeonRole.StairDown);
        }

        float GetRockInset(DungeonCell RaisedCell, DungeonSides.Sides Side)
        {
            if (EndsBehindStones(RaisedCell, Side))
            {
                return DungeonKit.RockInset;
            }

            return 0f;
        }

        void LayWalls()
        {
            List<DungeonLampLayout> ListLampLayout = new List<DungeonLampLayout>();
            for (int R = 0; R < ListRoom.Count; R++)
            {
                List<DungeonLamp> ListLamp = Plan.GetTheme(R).ListLamp;
                DungeonLamp Lamp = ListLamp[Plan.Floor.VisualHash(R, 0) % ListLamp.Count];
                ListLampLayout.Add(new DungeonLampLayout(Plan, ListRoom[R], Lamp, ListLampPoint, new DungeonRoomFacing(Plan, R), Plan.Floor.GetRoomKind(R).HasFacedOrnament()));
            }

            foreach (DungeonWallRun WallRun in Plan.Ground.GetWallRuns())
            {
                Plan.GetTheme(WallRun.GroupIndex).Masonry.LayWall(WallRun, Plan.Floor, ListRoom[WallRun.GroupIndex].ListBuilding);
                ListLampLayout[WallRun.GroupIndex].HangLamps(WallRun);
            }

            DungeonSight Sight = new DungeonSight(Plan);
            foreach (DungeonLampLayout LampLayout in ListLampLayout)
            {
                LampLayout.HangLampsOnShortWalls();
                LampLayout.HangLeastLamp();
                LampLayout.HangLampsInTheDark(Sight);
                LampLayout.HangLampsByGates(Sight);
            }

            foreach (DungeonJuttingCorner RockCorner in Plan.Ground.GetJuttingCorners())
            {
                Plan.GetTheme(RockCorner.GroupIndex).Masonry.LayCorner(RockCorner, ListRoom[RockCorner.GroupIndex].ListBuilding);
            }

            foreach (DungeonWallRun MouthRun in new DungeonOutline(Plan, Plan.GetMouthSides()).GetRuns())
            {
                Plan.GetTheme(MouthRun.GroupIndex).Masonry.LayMouth(Plan.Ground.GetWidened(MouthRun), Plan.Floor, ListRoom[MouthRun.GroupIndex].ListBuilding);
            }

            foreach (DungeonWallRun ThresholdRun in new DungeonOutline(Plan, Plan.GetThresholdSides()).GetRuns())
            {
                Plan.GetTheme(ThresholdRun.GroupIndex).Masonry.LayMouth(Plan.Ground.GetWidened(ThresholdRun), Plan.Floor, ListRoom[ThresholdRun.GroupIndex].ListBuilding);
            }

            foreach (DungeonWallRun LedgeRun in new DungeonOutline(Plan, Plan.GetLedgeSides()).GetRuns())
            {
                Plan.GetTheme(LedgeRun.GroupIndex).Masonry.LayLedge(LedgeRun, ListRoom[LedgeRun.GroupIndex].ListBuilding);
            }
        }

        void LayFurniture()
        {
            GetRoom(Plan.Floor.At(Plan.Floor.UpX, Plan.Floor.UpY)).ListFurniture.Add(Furnishing.StairsUp);
            if (Furnishing.StairsDown != null)
            {
                GetRoom(Plan.Floor.At(Plan.Floor.DownX, Plan.Floor.DownY)).ListFurniture.Add(Furnishing.StairsDown);
            }

            DungeonClearance Clearance = new DungeonClearance(Plan, Furnishing);
            DungeonCenterpieceLayout CenterpieceLayout = new DungeonCenterpieceLayout(Plan, Clearance);
            for (int C = 0; C < CenterpieceLayout.ListCenterpiece.Count; C++)
            {
                GetRoom(CenterpieceLayout.ListCenterpieceCell[C]).ListFurniture.Add(CenterpieceLayout.ListCenterpiece[C]);
            }

            DungeonOrnamentLayout OrnamentLayout = new DungeonOrnamentLayout(Plan, Clearance, ListLampPoint);
            for (int O = 0; O < OrnamentLayout.ListOrnament.Count; O++)
            {
                GetRoom(OrnamentLayout.ListOrnamentCell[O]).ListFurniture.Add(OrnamentLayout.ListOrnament[O]);
            }

            LandShape Land = Plan.Floor.GetLand();
            if (Land != null && Land.HasCoast)
            {
                ShoreLayout Shore = new ShoreLayout(Plan, Clearance);
                for (int P = 0; P < Shore.ListPiece.Count; P++)
                {
                    ListRoom[Shore.ListPieceRoomId[P]].ListFurniture.Add(Shore.ListPiece[P]);
                }
            }

            if (Land != null && Land.HasIslands)
            {
                RimLayout Rims = new RimLayout(Plan, Clearance);
                for (int P = 0; P < Rims.ListPiece.Count; P++)
                {
                    ListRoom[Rims.ListPieceRoomId[P]].ListFurniture.Add(Rims.ListPiece[P]);
                }
            }

            foreach (KeyValuePair<FurnitureItem, DungeonObject> ChestLoot in Furnishing.DicLootByChest)
            {
                GetRoom(Plan.Floor.At(ChestLoot.Value.X, ChestLoot.Value.Y)).ListFurniture.Add(ChestLoot.Key);
            }

            foreach (KeyValuePair<FurnitureItem, DungeonFountain> StandingFountain in Furnishing.DicFountainByFurniture)
            {
                GetRoom(Plan.Floor.At(StandingFountain.Value.X, StandingFountain.Value.Y)).ListFurniture.Add(StandingFountain.Key);
            }

            foreach (FurnitureItem Gate in Furnishing.DicLockByGate.Keys)
            {
                GetRoom(Plan.Ground.GetCell(new Vector2(Gate.Position.X, Gate.Position.Y))).ListFurniture.Add(Gate);
            }
        }
    }
}
