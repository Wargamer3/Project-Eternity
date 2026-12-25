using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Who keeps the keys drawn on a floor: the creatures of the room, or else its chests, one key each.
    public sealed class DungeonDrawnKeys
    {
        readonly DungeonDrawnFloor Drawn;
        // The marks of the creatures and of the chests that keep one.
        public readonly List<DungeonDrawnMark> ListKeeper;
        // The keys with nobody left in the room to keep them.
        public readonly List<Point> ListLostKeyCell;

        public DungeonDrawnKeys(DungeonDrawnFloor Drawn)
        {
            this.Drawn = Drawn;
            ListKeeper = new List<DungeonDrawnMark>();
            ListLostKeyCell = new List<Point>();
            foreach (DungeonDrawnMark FloorMark in Drawn.ListMark)
            {
                if (FloorMark.Kind != DungeonDrawnMark.Kinds.Key)
                {
                    continue;
                }

                DungeonDrawnMark Keeper = GetKeeper(Drawn.GetRoomId(FloorMark.Cell));
                if (Keeper == null)
                {
                    ListLostKeyCell.Add(FloorMark.Cell);
                }
                else
                {
                    ListKeeper.Add(Keeper);
                }
            }
        }

        public void GiveKeys(DungeonFloor Floor)
        {
            foreach (DungeonDrawnMark KeeperMark in ListKeeper)
            {
                foreach (DungeonSpawn WaitingSpawn in Floor.Spawns)
                {
                    WaitingSpawn.HoldsKey = WaitingSpawn.HoldsKey || (WaitingSpawn.X == KeeperMark.Cell.X && WaitingSpawn.Y == KeeperMark.Cell.Y);
                }

                foreach (DungeonObject FloorChest in Floor.Objects)
                {
                    FloorChest.HoldsKey = FloorChest.HoldsKey || (FloorChest.X == KeeperMark.Cell.X && FloorChest.Y == KeeperMark.Cell.Y);
                }
            }
        }

        // Null when everyone there has one.
        DungeonDrawnMark GetKeeper(int RoomId)
        {
            DungeonDrawnMark ChestMark = null;
            foreach (DungeonDrawnMark FloorMark in Drawn.ListMark)
            {
                if (RoomId < 0 || Drawn.GetRoomId(FloorMark.Cell) != RoomId || ListKeeper.Contains(FloorMark))
                {
                    continue;
                }

                if (FloorMark.Kind == DungeonDrawnMark.Kinds.Creatures)
                {
                    return FloorMark;
                }

                if (FloorMark.Kind == DungeonDrawnMark.Kinds.Chest)
                {
                    ChestMark = FloorMark;
                }
            }

            return ChestMark;
        }
    }
}
