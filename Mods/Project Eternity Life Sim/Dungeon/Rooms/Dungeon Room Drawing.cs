using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The shape of a room drawn by hand, with the rock right around it: its ground, where halls come in, and who and what waits there.
    public sealed class DungeonRoomDrawing
    {
        // How many cells of rock go around the room.
        const int RockCells = 1;

        static readonly Point[] ArraySide = new Point[] { new Point(0, -1), new Point(1, 0), new Point(0, 1), new Point(-1, 0) };
        static readonly DungeonDrawnFloor.Grounds[] ArrayGroundByCode = Enum.GetValues<DungeonDrawnFloor.Grounds>();
        static readonly DungeonDrawnMark.Kinds[] ArrayMarkByCode = Enum.GetValues<DungeonDrawnMark.Kinds>();

        // With the rock around the room.
        public readonly int Width;
        public readonly int Length;
        readonly DungeonDrawnFloor.Grounds[] ArrayGround;
        // Whether the cell is rock that leads out of the room, unlike that of a pillar.
        readonly bool[] ArrayOutside;
        // The cells of the rock around the room that halls come through. They come through any when none is drawn.
        public readonly List<Point> ListWayCell;
        public readonly List<DungeonDrawnMark> ListMark;

        DungeonRoomDrawing(int Width, int Length)
        {
            this.Width = Width;
            this.Length = Length;
            ArrayGround = new DungeonDrawnFloor.Grounds[Width * Length];
            ArrayOutside = new bool[Width * Length];
            ListWayCell = new List<Point>();
            ListMark = new List<DungeonDrawnMark>();
        }

        // Cuts a room out of a sheet. Bounds are those of its ground.
        DungeonRoomDrawing(DungeonDrawnFloor Drawn, int RoomId, Rectangle Bounds)
            : this(Bounds.Width + RockCells * 2, Bounds.Height + RockCells * 2)
        {
            Point Corner = Bounds.Location - new Point(RockCells);
            for (int Y = 0; Y < Length; Y++)
            {
                for (int X = 0; X < Width; X++)
                {
                    Point Cell = new Point(X, Y);
                    if (Drawn.GetRoomId(Corner + Cell) == RoomId)
                    {
                        ArrayGround[GetIndex(Cell)] = Drawn.GetGround(Corner + Cell);
                    }
                    else if (Drawn.GetGround(Corner + Cell) != DungeonDrawnFloor.Grounds.Rock && IsBesideRoom(Drawn, RoomId, Corner + Cell))
                    {
                        ListWayCell.Add(Cell);
                    }
                }
            }

            foreach (DungeonDrawnMark FloorMark in Drawn.ListMark)
            {
                if (IsKept(FloorMark.Kind) && Drawn.GetRoomId(FloorMark.Cell) == RoomId)
                {
                    ListMark.Add(new DungeonDrawnMark(FloorMark.Kind, FloorMark.Cell - Corner));
                }
            }

            FindOutside();
        }

        public DungeonRoomDrawing(BinaryReader BR)
            : this(BR.ReadInt32(), BR.ReadInt32())
        {
            for (int C = 0; C < ArrayGround.Length; C++)
            {
                ArrayGround[C] = ArrayGroundByCode[BR.ReadByte()];
            }

            int ListWayCellCount = BR.ReadInt32();
            for (int C = 0; C < ListWayCellCount; C++)
            {
                ListWayCell.Add(new Point(BR.ReadInt32(), BR.ReadInt32()));
            }

            int ListMarkCount = BR.ReadInt32();
            for (int M = 0; M < ListMarkCount; M++)
            {
                DungeonDrawnMark.Kinds MarkKind = ArrayMarkByCode[BR.ReadByte()];
                ListMark.Add(new DungeonDrawnMark(MarkKind, new Point(BR.ReadInt32(), BR.ReadInt32())));
            }

            FindOutside();
        }

        // Stairs, gates and their keys belong to a floor.
        static bool IsKept(DungeonDrawnMark.Kinds Kind)
        {
            switch (Kind)
            {
                case DungeonDrawnMark.Kinds.StairsUp:
                case DungeonDrawnMark.Kinds.StairsDown:
                case DungeonDrawnMark.Kinds.Gate:
                case DungeonDrawnMark.Kinds.Key:
                    return false;

                default:
                    return true;
            }
        }

        // The room of the sheet the way it is drawn there.
        public static DungeonRoomDrawing CutOut(DungeonDrawnFloor Drawn, int RoomId)
        {
            Rectangle Bounds = Rectangle.Empty;
            for (int Y = 0; Y < DungeonDrawnFloor.Size; Y++)
            {
                for (int X = 0; X < DungeonDrawnFloor.Size; X++)
                {
                    if (Drawn.GetRoomId(new Point(X, Y)) != RoomId)
                    {
                        continue;
                    }

                    if (Bounds.IsEmpty)
                    {
                        Bounds = new Rectangle(X, Y, 1, 1);
                    }
                    else
                    {
                        Bounds = Rectangle.Union(Bounds, new Rectangle(X, Y, 1, 1));
                    }
                }
            }

            return new DungeonRoomDrawing(Drawn, RoomId, Bounds);
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(Width);
            BW.Write(Length);
            foreach (DungeonDrawnFloor.Grounds CellGround in ArrayGround)
            {
                BW.Write(Convert.ToByte(CellGround));
            }

            BW.Write(ListWayCell.Count);
            foreach (Point WayCell in ListWayCell)
            {
                BW.Write(WayCell.X);
                BW.Write(WayCell.Y);
            }

            BW.Write(ListMark.Count);
            foreach (DungeonDrawnMark RoomMark in ListMark)
            {
                BW.Write(Convert.ToByte(RoomMark.Kind));
                BW.Write(RoomMark.Cell.X);
                BW.Write(RoomMark.Cell.Y);
            }
        }

        // The same room seen in a mirror or not, then turned by quarter turns.
        public DungeonRoomDrawing GetTurned(int QuarterTurns, bool IsMirrored)
        {
            int TurnedWidth = Width;
            int TurnedLength = Length;
            if (QuarterTurns % 2 == 1)
            {
                TurnedWidth = Length;
                TurnedLength = Width;
            }

            DungeonRoomDrawing Turned = new DungeonRoomDrawing(TurnedWidth, TurnedLength);
            for (int Y = 0; Y < Length; Y++)
            {
                for (int X = 0; X < Width; X++)
                {
                    Point Cell = new Point(X, Y);
                    Turned.ArrayGround[Turned.GetIndex(GetTurnedCell(Cell, QuarterTurns, IsMirrored))] = ArrayGround[GetIndex(Cell)];
                }
            }

            foreach (Point WayCell in ListWayCell)
            {
                Turned.ListWayCell.Add(GetTurnedCell(WayCell, QuarterTurns, IsMirrored));
            }

            foreach (DungeonDrawnMark RoomMark in ListMark)
            {
                Turned.ListMark.Add(new DungeonDrawnMark(RoomMark.Kind, GetTurnedCell(RoomMark.Cell, QuarterTurns, IsMirrored)));
            }

            Turned.FindOutside();
            return Turned;
        }

        Point GetTurnedCell(Point Cell, int QuarterTurns, bool IsMirrored)
        {
            Point TurnedCell = Cell;
            if (IsMirrored)
            {
                TurnedCell.X = Width - 1 - Cell.X;
            }

            int LengthNow = Length;
            int WidthNow = Width;
            for (int T = 0; T < QuarterTurns; T++)
            {
                TurnedCell = new Point(LengthNow - 1 - TurnedCell.Y, TurnedCell.X);
                int NextLength = WidthNow;
                WidthNow = LengthNow;
                LengthNow = NextLength;
            }

            return TurnedCell;
        }

        public DungeonDrawnFloor.Grounds GetGround(Point Cell)
        {
            return ArrayGround[GetIndex(Cell)];
        }

        public bool HasMark(DungeonDrawnMark.Kinds MarkKind)
        {
            foreach (DungeonDrawnMark RoomMark in ListMark)
            {
                if (RoomMark.Kind == MarkKind)
                {
                    return true;
                }
            }

            return false;
        }

        // Whether the cell is the room's, or rock that has to stay around it.
        public bool IsKept(Point Cell)
        {
            if (!IsInside(Cell))
            {
                return false;
            }

            if (!ArrayOutside[GetIndex(Cell)])
            {
                return true;
            }

            for (int Y = Cell.Y - 1; Y <= Cell.Y + 1; Y++)
            {
                for (int X = Cell.X - 1; X <= Cell.X + 1; X++)
                {
                    if (IsGround(new Point(X, Y)))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // Whether the cell is rock with the room all around it.
        public bool IsPillar(Point Cell)
        {
            return !IsGround(Cell) && !ArrayOutside[GetIndex(Cell)];
        }

        // Every way in, each this many cells wide where there is room for it. Those that are drawn are as wide as they are drawn.
        public List<DungeonWayIn> GetWaysIn(int CellCount)
        {
            List<DungeonWayIn> ListWayIn = new List<DungeonWayIn>();
            foreach (Point Side in ArraySide)
            {
                foreach (List<Point> ListRowCell in GetWayRows(Side))
                {
                    int WayCells = Math.Min(CellCount, ListRowCell.Count);
                    if (ListWayCell.Count > 0)
                    {
                        WayCells = ListRowCell.Count;
                    }

                    for (int C = 0; C + WayCells <= ListRowCell.Count; C++)
                    {
                        ListWayIn.Add(new DungeonWayIn(ListRowCell.GetRange(C, WayCells), Side));
                    }
                }
            }

            return ListWayIn;
        }

        // The cells that halls can come through on that side of the room, by rows of cells side by side.
        List<List<Point>> GetWayRows(Point Side)
        {
            List<List<Point>> ListRow = new List<List<Point>>();
            Point Along = new Point(Math.Abs(Side.Y), Math.Abs(Side.X));
            for (int Y = 0; Y < Length; Y++)
            {
                for (int X = 0; X < Width; X++)
                {
                    Point Cell = new Point(X, Y);
                    if (!IsWayCell(Cell, Side) || IsWayCell(Cell - Along, Side))
                    {
                        continue;
                    }

                    List<Point> ListRowCell = new List<Point>();
                    while (IsWayCell(Cell, Side))
                    {
                        ListRowCell.Add(Cell);
                        Cell += Along;
                    }

                    ListRow.Add(ListRowCell);
                }
            }

            return ListRow;
        }

        // Whether people can walk from level ground of the room through the cell to the open.
        bool IsWayCell(Point Cell, Point Side)
        {
            if (!IsInside(Cell) || !ArrayOutside[GetIndex(Cell)] || (ListWayCell.Count > 0 && !ListWayCell.Contains(Cell)))
            {
                return false;
            }

            Point RoomCell = Cell - Side;
            return IsInside(RoomCell) && GetGround(RoomCell) == DungeonDrawnFloor.Grounds.Level && !IsKept(Cell + Side);
        }

        bool IsInside(Point Cell)
        {
            return Cell.X >= 0 && Cell.Y >= 0 && Cell.X < Width && Cell.Y < Length;
        }

        bool IsGround(Point Cell)
        {
            return IsInside(Cell) && GetGround(Cell) != DungeonDrawnFloor.Grounds.Rock;
        }

        static bool IsBesideRoom(DungeonDrawnFloor Drawn, int RoomId, Point Cell)
        {
            foreach (Point Side in ArraySide)
            {
                if (DungeonDrawnFloor.IsInside(Cell + Side) && Drawn.GetRoomId(Cell + Side) == RoomId)
                {
                    return true;
                }
            }

            return false;
        }

        // Follows the rock from the corner of the drawing, all around the room.
        void FindOutside()
        {
            Queue<Point> ListReached = new Queue<Point>();
            ListReached.Enqueue(Point.Zero);
            ArrayOutside[0] = true;
            while (ListReached.Count > 0)
            {
                Point Reached = ListReached.Dequeue();
                foreach (Point Side in ArraySide)
                {
                    Point NextCell = Reached + Side;
                    if (IsInside(NextCell) && !ArrayOutside[GetIndex(NextCell)] && !IsGround(NextCell))
                    {
                        ArrayOutside[GetIndex(NextCell)] = true;
                        ListReached.Enqueue(NextCell);
                    }
                }
            }
        }

        int GetIndex(Point Cell)
        {
            return Cell.Y * Width + Cell.X;
        }
    }
}
