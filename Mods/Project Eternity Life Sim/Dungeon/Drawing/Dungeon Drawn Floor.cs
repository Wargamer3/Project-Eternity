using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One floor of a dungeon drawn by hand: the ground of each cell, the room it belongs to, and what stands on it.
    public sealed class DungeonDrawnFloor
    {
        // People climb a step to the raised ground beside it.
        public enum Grounds { Rock, Level, Raised, Step }

        // How many cells wide and long the sheet is.
        public const int Size = 64;
        // Rock stays around the floor this far from the edge of the sheet.
        public const int EdgeCells = 2;
        // The room of a hall's cells, and of the rock.
        public const int NoRoom = -1;

        static readonly Grounds[] ArrayGroundByCode = Enum.GetValues<Grounds>();
        static readonly DungeonDrawnMark.Kinds[] ArrayKindByCode = Enum.GetValues<DungeonDrawnMark.Kinds>();

        readonly Grounds[] ArrayGround;
        readonly int[] ArrayRoomId;
        // What each room is like. The halls take after the nearest room.
        public readonly List<DungeonDrawnRoom> ListRoom;
        // At most one for each cell.
        public readonly List<DungeonDrawnMark> ListMark;

        public DungeonDrawnFloor()
        {
            ArrayGround = new Grounds[Size * Size];
            ArrayRoomId = new int[Size * Size];
            Array.Fill(ArrayRoomId, NoRoom);
            ListRoom = new List<DungeonDrawnRoom>();
            ListMark = new List<DungeonDrawnMark>();
        }

        // The marks and what the rooms are like never change by themselves, so both floors share them.
        public DungeonDrawnFloor(DungeonDrawnFloor Source)
            : this()
        {
            Array.Copy(Source.ArrayGround, ArrayGround, ArrayGround.Length);
            Array.Copy(Source.ArrayRoomId, ArrayRoomId, ArrayRoomId.Length);
            ListRoom.AddRange(Source.ListRoom);
            ListMark.AddRange(Source.ListMark);
        }

        public DungeonDrawnFloor(BinaryReader Reader)
            : this()
        {
            int RoomCount = Reader.ReadInt32();
            for (int R = 0; R < RoomCount; R++)
            {
                ListRoom.Add(DungeonDrawnRoom.GetNamedRoom(Reader.ReadString()));
            }

            for (int C = 0; C < ArrayGround.Length; C++)
            {
                ArrayGround[C] = ArrayGroundByCode[Reader.ReadByte()];
                ArrayRoomId[C] = Reader.ReadInt16();
            }

            int MarkCount = Reader.ReadInt32();
            for (int M = 0; M < MarkCount; M++)
            {
                DungeonDrawnMark.Kinds Kind = ArrayKindByCode[Reader.ReadByte()];
                ListMark.Add(new DungeonDrawnMark(Kind, new Point(Reader.ReadInt32(), Reader.ReadInt32())));
            }
        }

        public void Write(BinaryWriter Writer)
        {
            Writer.Write(ListRoom.Count);
            foreach (DungeonDrawnRoom DrawnRoom in ListRoom)
            {
                Writer.Write(DrawnRoom.GetName());
            }

            for (int C = 0; C < ArrayGround.Length; C++)
            {
                Writer.Write(Convert.ToByte(ArrayGround[C]));
                Writer.Write(Convert.ToInt16(ArrayRoomId[C]));
            }

            Writer.Write(ListMark.Count);
            foreach (DungeonDrawnMark FloorMark in ListMark)
            {
                Writer.Write(Convert.ToByte(FloorMark.Kind));
                Writer.Write(FloorMark.Cell.X);
                Writer.Write(FloorMark.Cell.Y);
            }
        }

        // Whether the cell can be dug.
        public static bool IsInside(Point Cell)
        {
            return Cell.X >= EdgeCells && Cell.Y >= EdgeCells && Cell.X < Size - EdgeCells && Cell.Y < Size - EdgeCells;
        }

        public Grounds GetGround(Point Cell)
        {
            return ArrayGround[GetIndex(Cell)];
        }

        public int GetRoomId(Point Cell)
        {
            return ArrayRoomId[GetIndex(Cell)];
        }

        public void SetCell(Point Cell, Grounds Ground, int RoomId)
        {
            ArrayGround[GetIndex(Cell)] = Ground;
            ArrayRoomId[GetIndex(Cell)] = RoomId;
        }

        public int AddRoom(DungeonDrawnRoom NewRoom)
        {
            ListRoom.Add(NewRoom);
            return ListRoom.Count - 1;
        }

        // Every cell of the first room goes to the second one.
        public void MergeRooms(int RoomId, int LargerRoomId)
        {
            for (int C = 0; C < ArrayRoomId.Length; C++)
            {
                if (ArrayRoomId[C] == RoomId)
                {
                    ArrayRoomId[C] = LargerRoomId;
                }
            }
        }

        // Puts a room down with the corner of its drawing on the cell, in place of all that is there. Its place is inside the sheet.
        public void PutDown(DungeonRoomDrawing RoomDrawing, Point Corner, DungeonDrawnRoom NewRoom)
        {
            int RoomId = AddRoom(NewRoom);
            for (int Y = 0; Y < RoomDrawing.Length; Y++)
            {
                for (int X = 0; X < RoomDrawing.Width; X++)
                {
                    Point RoomCell = new Point(X, Y);
                    Point SheetCell = Corner + RoomCell;
                    if (RoomDrawing.GetGround(RoomCell) != Grounds.Rock)
                    {
                        SetCell(SheetCell, RoomDrawing.GetGround(RoomCell), RoomId);
                        RemoveMark(SheetCell);
                    }
                    else if (RoomDrawing.ListWayCell.Contains(RoomCell))
                    {
                        if (GetGround(SheetCell) == Grounds.Rock)
                        {
                            SetCell(SheetCell, Grounds.Level, NoRoom);
                        }
                    }
                    else if (RoomDrawing.IsPillar(RoomCell))
                    {
                        SetCell(SheetCell, Grounds.Rock, NoRoom);
                    }
                }
            }

            foreach (DungeonDrawnMark RoomMark in RoomDrawing.ListMark)
            {
                AddMark(new DungeonDrawnMark(RoomMark.Kind, Corner + RoomMark.Cell));
            }

            RemoveLeftovers();
        }

        // Whether something can stand on the cell.
        public bool HasStandingGround(Point Cell)
        {
            return GetGround(Cell) == Grounds.Level || GetGround(Cell) == Grounds.Raised;
        }

        public bool HasMark(DungeonDrawnMark.Kinds Kind)
        {
            foreach (DungeonDrawnMark FloorMark in ListMark)
            {
                if (FloorMark.Kind == Kind)
                {
                    return true;
                }
            }

            return false;
        }

        // Puts the mark on its cell, in place of the one that stands there. A floor has one stair each way, and a room one group of creatures.
        public void AddMark(DungeonDrawnMark NewMark)
        {
            for (int M = ListMark.Count - 1; M >= 0; M--)
            {
                bool IsSameStairs = ListMark[M].Kind == NewMark.Kind && (NewMark.Kind == DungeonDrawnMark.Kinds.StairsUp || NewMark.Kind == DungeonDrawnMark.Kinds.StairsDown);
                bool IsSameGroup = ListMark[M].Kind == NewMark.Kind && NewMark.Kind == DungeonDrawnMark.Kinds.Creatures && GetRoomId(ListMark[M].Cell) == GetRoomId(NewMark.Cell);
                if (ListMark[M].Cell == NewMark.Cell || IsSameStairs || IsSameGroup)
                {
                    ListMark.RemoveAt(M);
                }
            }

            ListMark.Add(NewMark);
        }

        // Whether there was one.
        public bool RemoveMark(Point Cell)
        {
            for (int M = 0; M < ListMark.Count; M++)
            {
                if (ListMark[M].Cell == Cell)
                {
                    ListMark.RemoveAt(M);
                    return true;
                }
            }

            return false;
        }

        // After the ground changes: the marks with nothing to stand on go, the groups of creatures past the last one drawn in a room, and the rooms without a cell.
        public void RemoveLeftovers()
        {
            HashSet<int> SetGuardedRoom = new HashSet<int>();
            for (int M = ListMark.Count - 1; M >= 0; M--)
            {
                Point MarkedCell = ListMark[M].Cell;
                if (!HasStandingGround(MarkedCell) || (ListMark[M].Kind == DungeonDrawnMark.Kinds.Creatures && !SetGuardedRoom.Add(GetRoomId(MarkedCell))))
                {
                    ListMark.RemoveAt(M);
                }
            }

            for (int R = ListRoom.Count - 1; R >= 0; R--)
            {
                if (Array.IndexOf(ArrayRoomId, R) < 0)
                {
                    RemoveRoom(R);
                }
            }
        }

        void RemoveRoom(int RoomId)
        {
            ListRoom.RemoveAt(RoomId);
            for (int C = 0; C < ArrayRoomId.Length; C++)
            {
                if (ArrayRoomId[C] > RoomId)
                {
                    ArrayRoomId[C]--;
                }
            }
        }

        static int GetIndex(Point Cell)
        {
            return Cell.Y * Size + Cell.X;
        }
    }
}
