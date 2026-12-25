using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Copies a floor the game made onto a sheet, to go on drawing from it.
    public sealed class DungeonTracing
    {
        readonly DungeonFloor Floor;
        // The platforms are those that stand on the floor: some that the game dug would have closed a hall.
        readonly DungeonFloorPlan Plan;
        readonly DungeonDrawnFloor Drawn;
        // The floor goes in the middle of the sheet.
        readonly Point Shift;

        public DungeonTracing(DungeonFloor Floor)
        {
            this.Floor = Floor;
            Plan = new DungeonFloorPlan(Floor);
            Drawn = new DungeonDrawnFloor();
            Shift = new Point((DungeonDrawnFloor.Size - Floor.Width) / 2, (DungeonDrawnFloor.Size - Floor.Height) / 2);
        }

        // Every floor of the dungeon.
        public static DungeonDrawing Trace(DungeonRun Run)
        {
            DungeonDrawing Drawing = new DungeonDrawing();
            for (int F = 0; F < Run.FloorCount; F++)
            {
                Drawing.ListFloor.Add(new DungeonTracing(Run.Visit(F)).Trace());
            }

            return Drawing;
        }

        public DungeonDrawnFloor Trace()
        {
            foreach (DungeonRoom TracedRoom in Floor.RoomDetails)
            {
                Drawn.AddRoom(new DungeonDrawnRoom(TracedRoom.Theme, TracedRoom.Kind));
            }

            foreach (DungeonCell FloorCell in Floor.Cells)
            {
                if (FloorCell.Walkable())
                {
                    Drawn.SetCell(GetDrawnCell(FloorCell.X, FloorCell.Y), GetGround(FloorCell), FloorCell.RoomId);
                }
            }

            Drawn.AddMark(new DungeonDrawnMark(DungeonDrawnMark.Kinds.StairsUp, GetDrawnCell(Floor.UpX, Floor.UpY)));
            if (Floor.DownX >= 0)
            {
                Drawn.AddMark(new DungeonDrawnMark(DungeonDrawnMark.Kinds.StairsDown, GetDrawnCell(Floor.DownX, Floor.DownY)));
            }

            foreach (DungeonObject FloorChest in Floor.Objects)
            {
                Drawn.AddMark(new DungeonDrawnMark(DungeonDrawnMark.Kinds.Chest, GetDrawnCell(FloorChest.X, FloorChest.Y)));
            }

            foreach (DungeonFountain FloorFountain in Floor.ListFountain)
            {
                Drawn.AddMark(new DungeonDrawnMark(DungeonDrawnMark.Kinds.Fountain, GetDrawnCell(FloorFountain.X, FloorFountain.Y)));
            }

            foreach (DungeonSpawn WaitingSpawn in Floor.Spawns)
            {
                Drawn.AddMark(new DungeonDrawnMark(GetKind(WaitingSpawn.Kind), GetDrawnCell(WaitingSpawn.X, WaitingSpawn.Y)));
            }

            AddGates();
            AddKeys();
            // Pillars may stand where a small room was.
            Drawn.RemoveLeftovers();
            return Drawn;
        }

        void AddGates()
        {
            foreach (DungeonLock FloorLock in Floor.ListLock)
            {
                foreach (DungeonGate LockedGate in FloorLock.ListGate)
                {
                    Point MiddleCell = LockedGate.GetCells()[LockedGate.CellCount / 2];
                    Drawn.AddMark(new DungeonDrawnMark(DungeonDrawnMark.Kinds.Gate, GetDrawnCell(MiddleCell.X, MiddleCell.Y)));
                }
            }
        }

        // Beside what keeps them.
        void AddKeys()
        {
            foreach (DungeonObject FloorChest in Floor.Objects)
            {
                if (FloorChest.HoldsKey)
                {
                    AddKey(GetDrawnCell(FloorChest.X, FloorChest.Y));
                }
            }

            foreach (DungeonSpawn WaitingSpawn in Floor.Spawns)
            {
                if (WaitingSpawn.HoldsKey)
                {
                    AddKey(GetDrawnCell(WaitingSpawn.X, WaitingSpawn.Y));
                }
            }
        }

        // On the nearest cell of the same room without a mark.
        void AddKey(Point KeeperCell)
        {
            HashSet<Point> SetMarkedCell = new HashSet<Point>();
            foreach (DungeonDrawnMark FloorMark in Drawn.ListMark)
            {
                SetMarkedCell.Add(FloorMark.Cell);
            }

            float NearestDistance = float.MaxValue;
            Point NearestCell = KeeperCell;
            for (int Y = 0; Y < DungeonDrawnFloor.Size; Y++)
            {
                for (int X = 0; X < DungeonDrawnFloor.Size; X++)
                {
                    Point Cell = new Point(X, Y);
                    bool IsFree = Drawn.GetRoomId(Cell) == Drawn.GetRoomId(KeeperCell) && Drawn.HasStandingGround(Cell) && !SetMarkedCell.Contains(Cell);
                    float Distance = Vector2.Distance(Cell.ToVector2(), KeeperCell.ToVector2());
                    if (IsFree && Distance < NearestDistance)
                    {
                        NearestDistance = Distance;
                        NearestCell = Cell;
                    }
                }
            }

            Drawn.AddMark(new DungeonDrawnMark(DungeonDrawnMark.Kinds.Key, NearestCell));
        }

        Point GetDrawnCell(int X, int Y)
        {
            return new Point(X, Y) + Shift;
        }

        DungeonDrawnFloor.Grounds GetGround(DungeonCell FloorCell)
        {
            if (Plan.IsStep(FloorCell))
            {
                return DungeonDrawnFloor.Grounds.Step;
            }

            // The corners between two flights rise with them, once they are built.
            if (FloorCell.Height > 0 && Plan.GetLevel(FloorCell) > 0f)
            {
                return DungeonDrawnFloor.Grounds.Raised;
            }

            return DungeonDrawnFloor.Grounds.Level;
        }

        static DungeonDrawnMark.Kinds GetKind(DungeonPersonKind Kind)
        {
            switch (Kind)
            {
                case DungeonPersonKind.Monster:
                    return DungeonDrawnMark.Kinds.Creatures;

                case DungeonPersonKind.Captive:
                    return DungeonDrawnMark.Kinds.Captive;

                default:
                    return DungeonDrawnMark.Kinds.Wanderer;
            }
        }
    }
}
