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
                Drawn.AddRoom(TracedRoom.Theme);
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

            foreach (DungeonSpawn WaitingSpawn in Floor.Spawns)
            {
                Drawn.AddMark(new DungeonDrawnMark(GetKind(WaitingSpawn.Kind), GetDrawnCell(WaitingSpawn.X, WaitingSpawn.Y)));
            }

            // Pillars may stand where a small room was.
            Drawn.RemoveLeftovers();
            return Drawn;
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
