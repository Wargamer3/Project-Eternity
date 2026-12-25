using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Makes the floor people walk through out of a drawn one. The same drawing always gives the same floor.
    public sealed class DungeonDrawnBuilder
    {
        readonly DungeonDrawnFloor Drawn;
        readonly int FloorIndex;
        readonly int Key;

        // Seed is the dungeon's.
        public DungeonDrawnBuilder(DungeonDrawnFloor Drawn, int FloorIndex, int Seed)
        {
            this.Drawn = Drawn;
            this.FloorIndex = FloorIndex;
            Key = unchecked(Seed * 73856093 ^ FloorIndex * 19349663);
        }

        // With those who wait there for the first group that comes.
        public DungeonFloor Build(int Wing)
        {
            DungeonFloor Floor = BuildGround();
            for (int M = 0; M < Drawn.ListMark.Count; M++)
            {
                AddOccupant(Floor, Drawn.ListMark[M], M, Wing);
            }

            new DungeonDrawnKeys(Drawn).GiveKeys(Floor);

            for (int R = 0; R < Floor.RoomDetails.Count; R++)
            {
                Floor.RoomDetails[R].Purpose = GetPurpose(R);
                Floor.RoomDetails[R].Kind = Drawn.ListRoom[R].Kind;
            }

            Floor.ChooseRoomKinds();

            return Floor;
        }

        // What the marks drawn in a room tell of it, those who live there first. A room without any stays plain, like the one people arrive in.
        DungeonPurpose GetPurpose(int RoomId)
        {
            if (HasMark(RoomId, DungeonDrawnMark.Kinds.StairsUp))
            {
                return DungeonPurpose.Entrance;
            }

            if (HasMark(RoomId, DungeonDrawnMark.Kinds.Creatures))
            {
                return DungeonPurpose.Guard;
            }

            if (HasMark(RoomId, DungeonDrawnMark.Kinds.Captive))
            {
                return DungeonPurpose.Rescue;
            }

            if (HasMark(RoomId, DungeonDrawnMark.Kinds.Chest))
            {
                return DungeonPurpose.Treasure;
            }

            if (HasMark(RoomId, DungeonDrawnMark.Kinds.Wanderer))
            {
                return DungeonPurpose.Rest;
            }

            return DungeonPurpose.Entrance;
        }

        bool HasMark(int RoomId, DungeonDrawnMark.Kinds Kind)
        {
            foreach (DungeonDrawnMark FloorMark in Drawn.ListMark)
            {
                if (FloorMark.Kind == Kind && Drawn.GetRoomId(FloorMark.Cell) == RoomId)
                {
                    return true;
                }
            }

            return false;
        }

        // With its stairs, its chests, its fountains and its gates, but nobody in it.
        public DungeonFloor BuildGround()
        {
            DungeonFloor Floor = DungeonGenerator.CreateRock(FloorIndex, DungeonDrawnFloor.Size, DungeonDrawnFloor.Size, Key);
            Floor.EntryLeaves = FloorIndex == 0;
            Floor.Populated = true;
            foreach (DungeonCell FloorCell in Floor.Cells)
            {
                DigCell(FloorCell);
            }

            AddRooms(Floor);
            Random Dice = new Random(Key);
            foreach (DungeonDrawnMark FloorMark in Drawn.ListMark)
            {
                AddFurniture(Floor, FloorMark, Dice);
            }

            DungeonGenerator.RaiseWalls(Floor);
            DungeonGenerator.OpenDoorways(Floor);
            new DungeonDrawnGates(Drawn, Floor).Hang();
            return Floor;
        }

        void DigCell(DungeonCell FloorCell)
        {
            Point Cell = new Point(FloorCell.X, FloorCell.Y);
            FloorCell.RoomId = Drawn.GetRoomId(Cell);
            switch (Drawn.GetGround(Cell))
            {
                case DungeonDrawnFloor.Grounds.Rock:
                    return;

                case DungeonDrawnFloor.Grounds.Step:
                    FloorCell.Role = DungeonRole.Step;
                    break;

                case DungeonDrawnFloor.Grounds.Raised:
                    FloorCell.Role = DungeonRole.Floor;
                    FloorCell.Height = 1;
                    break;

                default:
                    FloorCell.Role = DungeonRole.Floor;
                    break;
            }

            // People need to get through the halls.
            FloorCell.Reserved = FloorCell.RoomId < 0;
        }

        void AddRooms(DungeonFloor Floor)
        {
            foreach (DungeonDrawnRoom DrawnRoom in Drawn.ListRoom)
            {
                DungeonRoom Room = new DungeonRoom();
                Room.Theme = DrawnRoom.Theme;
                Floor.RoomDetails.Add(Room);
            }

            foreach (DungeonCell FloorCell in Floor.Cells)
            {
                if (FloorCell.RoomId < 0)
                {
                    continue;
                }

                DungeonRoom Room = Floor.RoomDetails[FloorCell.RoomId];
                Rectangle CellBounds = new Rectangle(FloorCell.X, FloorCell.Y, 1, 1);
                if (Room.Bounds.IsEmpty)
                {
                    Room.Bounds = CellBounds;
                }
                else
                {
                    Room.Bounds = Rectangle.Union(Room.Bounds, CellBounds);
                }
            }

            foreach (DungeonRoom DugRoom in Floor.RoomDetails)
            {
                Floor.Rooms.Add(DugRoom.Bounds);
            }
        }

        // Digs the stairs, or stands the chest or the fountain of the mark. Nothing for the others.
        public static void AddFurniture(DungeonFloor Floor, DungeonDrawnMark FloorMark, Random Dice)
        {
            DungeonCell MarkedCell = Floor.At(FloorMark.Cell.X, FloorMark.Cell.Y);
            switch (FloorMark.Kind)
            {
                case DungeonDrawnMark.Kinds.StairsUp:
                    MarkedCell.Role = DungeonRole.StairUp;
                    Floor.EntryX = MarkedCell.X;
                    Floor.EntryY = MarkedCell.Y;
                    Floor.UpX = MarkedCell.X;
                    Floor.UpY = MarkedCell.Y;
                    break;

                case DungeonDrawnMark.Kinds.StairsDown:
                    MarkedCell.Role = DungeonRole.StairDown;
                    MarkedCell.Reserved = true;
                    Floor.DownX = MarkedCell.X;
                    Floor.DownY = MarkedCell.Y;
                    break;

                case DungeonDrawnMark.Kinds.Chest:
                    Floor.Objects.Add(DungeonDress.CreateChest(Floor, MarkedCell, Dice));
                    break;

                case DungeonDrawnMark.Kinds.Fountain:
                    Floor.ListFountain.Add(new DungeonFountain(MarkedCell.X, MarkedCell.Y));
                    break;
            }
        }

        // Whoever waits at the mark. Nobody for stairs or a chest.
        public static void AddOccupant(DungeonFloor Floor, DungeonDrawnMark FloorMark, int MarkIndex, int Wing)
        {
            DungeonCell MarkedCell = Floor.At(FloorMark.Cell.X, FloorMark.Cell.Y);
            switch (FloorMark.Kind)
            {
                case DungeonDrawnMark.Kinds.Creatures:
                    Floor.Spawns.Add(DungeonDress.CreateSpawn(Floor, MarkedCell, DungeonPersonKind.Monster, "Guard " + MarkIndex, 0, Wing));
                    break;

                case DungeonDrawnMark.Kinds.Captive:
                    Floor.Spawns.Add(DungeonDress.CreateSpawn(Floor, MarkedCell, DungeonPersonKind.Captive, "Captive " + MarkIndex, MarkIndex, Wing));
                    break;

                case DungeonDrawnMark.Kinds.Wanderer:
                    Floor.Spawns.Add(DungeonDress.CreateSpawn(Floor, MarkedCell, DungeonPersonKind.Explorer, "Wanderer " + MarkIndex, MarkIndex, Wing));
                    break;
            }
        }
    }
}
