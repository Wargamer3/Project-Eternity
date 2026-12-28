using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Sets the fountains of a floor the game made: none, one or two, against the walls of rooms people go through or look into.
    public sealed class DungeonFountainRooms
    {
        public const int MostFountains = 2;
        // Three floors out of four have a fountain, and one of these out of three has another. Those of several themes, where more creatures wait, always have both.
        const int DryFloorEvery = 4;
        const int SecondFountainEvery = 3;
        // How many cells it keeps away from whoever waits and from the chests.
        const int Spacing = 2;

        readonly DungeonFloor Floor;
        readonly Random Dice;

        public DungeonFountainRooms(DungeonFloor Floor, int Seed)
        {
            this.Floor = Floor;
            Dice = new Random(Seed);
        }

        // Once everyone waits and every chest stands where they do. Those of the rooms drawn by hand count too.
        public void SetFountains()
        {
            int FountainCount = GetFountainCount();
            List<int> ListRoomId = GetRooms();
            while (Floor.ListFountain.Count < FountainCount && ListRoomId.Count > 0)
            {
                int RoomId = ListRoomId[0];
                ListRoomId.RemoveAt(0);
                SetFountain(RoomId);
            }
        }

        int GetFountainCount()
        {
            if (HasSeveralThemes())
            {
                return MostFountains;
            }

            // The last floor always has one: the strongest creature of the dungeon lives there.
            if (Floor.DownX >= 0 && Dice.Next(DryFloorEvery) == 0)
            {
                return 0;
            }

            if (Dice.Next(SecondFountainEvery) == 0)
            {
                return MostFountains;
            }

            return 1;
        }

        bool HasSeveralThemes()
        {
            foreach (DungeonRoom Room in Floor.RoomDetails)
            {
                if (Room.Theme != Floor.RoomDetails[0].Theme)
                {
                    return true;
                }
            }

            return false;
        }

        // Those without stairs, without the chief of the dungeon and without a fountain, in the order they are tried: the ones where no creature waits first.
        List<int> GetRooms()
        {
            List<int> ListQuietRoomId = new List<int>();
            List<int> ListGuardedRoomId = new List<int>();
            for (int R = 0; R < Floor.RoomDetails.Count; R++)
            {
                if (!CanHaveFountain(R))
                {
                    continue;
                }

                if (HasCreatures(R))
                {
                    ListGuardedRoomId.Insert(Dice.Next(ListGuardedRoomId.Count + 1), R);
                }
                else
                {
                    ListQuietRoomId.Insert(Dice.Next(ListQuietRoomId.Count + 1), R);
                }
            }

            ListQuietRoomId.AddRange(ListGuardedRoomId);
            return ListQuietRoomId;
        }

        bool CanHaveFountain(int RoomId)
        {
            bool HasStairs = Floor.At(Floor.EntryX, Floor.EntryY).RoomId == RoomId || (Floor.DownX >= 0 && Floor.At(Floor.DownX, Floor.DownY).RoomId == RoomId);
            if (HasStairs || Floor.RoomDetails[RoomId].Purpose == DungeonPurpose.Lair)
            {
                return false;
            }

            foreach (DungeonFountain FloorFountain in Floor.ListFountain)
            {
                if (Floor.At(FloorFountain.X, FloorFountain.Y).RoomId == RoomId)
                {
                    return false;
                }
            }

            return true;
        }

        bool HasCreatures(int RoomId)
        {
            foreach (DungeonSpawn WaitingSpawn in Floor.Spawns)
            {
                if (WaitingSpawn.Kind == DungeonPersonKind.Monster && Floor.At(WaitingSpawn.X, WaitingSpawn.Y).RoomId == RoomId)
                {
                    return true;
                }
            }

            return false;
        }

        // Nothing when the room has no straight piece of wall for it, or when it would close the way.
        void SetFountain(int RoomId)
        {
            List<DungeonCell> ListWallCell = new List<DungeonCell>();
            foreach (DungeonCell RoomCell in Floor.Cells)
            {
                if (RoomCell.RoomId == RoomId && IsAlongWall(RoomCell) && IsAlone(RoomCell))
                {
                    ListWallCell.Add(RoomCell);
                }
            }

            while (ListWallCell.Count > 0)
            {
                DungeonCell FountainCell = ListWallCell[Dice.Next(ListWallCell.Count)];
                ListWallCell.Remove(FountainCell);
                DungeonFountain NewFountain = new DungeonFountain(FountainCell.X, FountainCell.Y);
                Floor.ListFountain.Add(NewFountain);
                if (DungeonObjects.Traversable(Floor))
                {
                    return;
                }

                Floor.ListFountain.Remove(NewFountain);
            }
        }

        // Whether the wall behind the cell goes on straight on both sides of it, over level ground, with nothing but the room before it.
        bool IsAlongWall(DungeonCell RoomCell)
        {
            foreach (DungeonSides.Sides Side in Enum.GetValues<DungeonSides.Sides>())
            {
                Point Outward = DungeonSides.GetOutward(Side);
                Point Along = new Point(Outward.Y, Outward.X);
                Point Cell = new Point(RoomCell.X, RoomCell.Y);
                bool IsWallStraight = Floor.IsSolid(Cell.X + Outward.X, Cell.Y + Outward.Y);
                foreach (Point NextCell in new Point[] { Cell - Along, Cell + Along })
                {
                    IsWallStraight = IsWallStraight && IsLevelGround(RoomCell, NextCell) && Floor.IsSolid(NextCell.X + Outward.X, NextCell.Y + Outward.Y);
                }

                if (IsWallStraight && IsLevelGround(RoomCell, Cell) && IsLevelGround(RoomCell, Cell - Outward))
                {
                    return true;
                }
            }

            return false;
        }

        bool IsLevelGround(DungeonCell RoomCell, Point Cell)
        {
            DungeonCell GroundCell = Floor.At(Cell.X, Cell.Y);
            bool IsSameRoom = GroundCell != null && GroundCell.RoomId == RoomCell.RoomId && GroundCell.Height == RoomCell.Height;
            return IsSameRoom && GroundCell.Role == DungeonRole.Floor && !GroundCell.Reserved;
        }

        bool IsAlone(DungeonCell RoomCell)
        {
            foreach (DungeonSpawn WaitingSpawn in Floor.Spawns)
            {
                if (Math.Abs(WaitingSpawn.X - RoomCell.X) + Math.Abs(WaitingSpawn.Y - RoomCell.Y) < Spacing)
                {
                    return false;
                }
            }

            foreach (DungeonObject FloorChest in Floor.Objects)
            {
                if (Math.Abs(FloorChest.X - RoomCell.X) + Math.Abs(FloorChest.Y - RoomCell.Y) < Spacing)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
