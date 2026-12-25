using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the player draws a floor with. A stroke shows as it is made, and changes the floor once the pen is lifted.
    public sealed class DungeonPen
    {
        public enum Tools { Room, Hall, Rock, Look, Kind, Raise, Steps, Flatten, StairsUp, StairsDown, Chest, Creatures, Captive, Wanderer, Gate, Key, Fountain, EraseMark, PutRoom, KeepRoom }

        public const int WidestLine = 8;

        // ChooseTool changes it.
        public Tools Tool;
        // What the stroke does: what the tool does, or taking away what the tool draws.
        Tools StrokeTool;
        public DungeonPenShape.Shapes Shape;
        public int Width;
        // What the rooms it draws are built like. ChooseTheme changes it.
        public DungeonTheme Theme;
        // What stands in the rooms it draws and who lives there, or the room it puts down. Null for rooms furnished for their use, or when no room is kept. ChangeKind changes it.
        public DungeonRoomKind Kind;
        // How the room it puts down is turned, in quarter turns.
        int Turns;
        // The cells under the stroke. None while the pen is lifted.
        public readonly HashSet<Point> SetStrokeCell;
        Point FirstCell;
        Point LastCell;

        public DungeonPen()
        {
            SetStrokeCell = new HashSet<Point>();
            Width = 2;
            Theme = DungeonTheme.GetThemes()[0];
        }

        public bool IsDown()
        {
            return SetStrokeCell.Count > 0;
        }

        public void ChooseTool(Tools NewTool)
        {
            Tool = NewTool;
            KeepShownKind();
        }

        public void ChooseTheme(DungeonTheme NewTheme)
        {
            Theme = NewTheme;
            KeepShownKind();
        }

        // Goes on to the next kind, or back.
        public void ChangeKind(int Step)
        {
            List<DungeonRoomKind> ListChoice = GetKinds();
            Kind = ListChoice[(ListChoice.IndexOf(Kind) + Step + ListChoice.Count) % ListChoice.Count];
        }

        // Those of the theme that the tool can give or put down.
        public List<DungeonRoomKind> GetKinds()
        {
            List<DungeonRoomKind> ListChoice = new List<DungeonRoomKind>();
            if (Tool != Tools.PutRoom)
            {
                ListChoice.Add(null);
                ListChoice.AddRange(Theme.ListRoomKind);
                return ListChoice;
            }

            foreach (DungeonRoomKind RoomKind in Theme.ListRoomKind)
            {
                if (RoomKind.Drawing != null)
                {
                    ListChoice.Add(RoomKind);
                }
            }

            return ListChoice;
        }

        void KeepShownKind()
        {
            List<DungeonRoomKind> ListChoice = GetKinds();
            if (ListChoice.Contains(Kind))
            {
                return;
            }

            Kind = null;
            if (ListChoice.Count > 0)
            {
                Kind = ListChoice[0];
            }
        }

        // The room the pen puts down, the way it is turned.
        DungeonRoomDrawing GetTurnedRoom()
        {
            return Kind.Drawing.GetTurned(Turns, false);
        }

        // Where the corner of that room goes when the pen is on the cell. It stays on the sheet.
        static Point GetRoomCorner(DungeonRoomDrawing RoomDrawing, Point Cell)
        {
            int First = DungeonDrawnFloor.EdgeCells - 1;
            int Last = DungeonDrawnFloor.Size - DungeonDrawnFloor.EdgeCells + 1;
            int X = Math.Clamp(Cell.X - RoomDrawing.Width / 2, First, Last - RoomDrawing.Width);
            int Y = Math.Clamp(Cell.Y - RoomDrawing.Length / 2, First, Last - RoomDrawing.Length);
            return new Point(X, Y);
        }

        // Whether the tool draws ground, in the shape of the pen, rather than marks.
        public static bool DrawsGround(Tools DrawingTool)
        {
            return DrawingTool <= Tools.Flatten;
        }

        // The pen comes down on the cell.
        public void Press(Point Cell)
        {
            StartStroke(Cell, Tool);
        }

        // The other end of the pen comes down on the cell.
        public void PressEraser(Point Cell)
        {
            StartStroke(Cell, GetErasingTool());
        }

        Tools GetErasingTool()
        {
            if (Tool == Tools.Raise || Tool == Tools.Steps)
            {
                return Tools.Flatten;
            }

            if (DrawsGround(Tool))
            {
                return Tools.Rock;
            }

            return Tools.EraseMark;
        }

        void StartStroke(Point Cell, Tools NewStrokeTool)
        {
            // There is nothing to put down.
            if (NewStrokeTool == Tools.PutRoom && Kind == null)
            {
                return;
            }

            StrokeTool = NewStrokeTool;
            SetStrokeCell.Clear();
            FirstCell = Cell;
            LastCell = Cell;
            CoverCells(Cell);
        }

        public void MoveTo(Point Cell)
        {
            if (Cell == LastCell)
            {
                return;
            }

            if (!DrawsGround(StrokeTool))
            {
                SetStrokeCell.Clear();
                FirstCell = Cell;
            }
            else if (Shape != DungeonPenShape.Shapes.Brush)
            {
                SetStrokeCell.Clear();
            }

            CoverCells(Cell);
            LastCell = Cell;
        }

        public void ChangeWidth(int Step)
        {
            Width = Math.Clamp(Width + Step, 1, WidestLine);
        }

        // Turns the room it puts down by a quarter turn, one way or the other.
        public void TurnRoom(int Step)
        {
            Turns = (Turns + Step + 4) % 4;
            if (IsDown())
            {
                SetStrokeCell.Clear();
                CoverCells(LastCell);
            }
        }

        // Whether the stroke points at a room to keep.
        public bool IsKeepingRoom()
        {
            return IsDown() && StrokeTool == Tools.KeepRoom;
        }

        public Point GetStrokeCell()
        {
            return LastCell;
        }

        // Forgets the stroke.
        public void Cancel()
        {
            SetStrokeCell.Clear();
        }

        // Lifts the pen and draws the stroke on the floor. Returns whether that changed anything.
        public bool Lift(DungeonDrawnFloor Drawn)
        {
            bool IsChanged;
            if (DrawsGround(StrokeTool))
            {
                IsChanged = DrawGround(Drawn);
                Drawn.RemoveLeftovers();
            }
            else if (StrokeTool == Tools.EraseMark)
            {
                IsChanged = Drawn.RemoveMark(LastCell);
            }
            else if (StrokeTool == Tools.PutRoom)
            {
                DungeonRoomDrawing TurnedRoom = GetTurnedRoom();
                Drawn.PutDown(TurnedRoom, GetRoomCorner(TurnedRoom, LastCell), new DungeonDrawnRoom(Theme, Kind));
                IsChanged = true;
            }
            else
            {
                IsChanged = DrawMark(Drawn);
            }

            SetStrokeCell.Clear();
            return IsChanged;
        }

        void CoverCells(Point Cell)
        {
            if (StrokeTool == Tools.PutRoom)
            {
                CoverRoom(Cell);
                return;
            }

            if (!DrawsGround(StrokeTool))
            {
                SetStrokeCell.Add(Cell);
                return;
            }

            Point Start = FirstCell;
            if (Shape == DungeonPenShape.Shapes.Brush)
            {
                Start = LastCell;
            }

            foreach (Point CoveredCell in DungeonPenShape.GetCells(Shape, Start, Cell, Width))
            {
                if (DungeonDrawnFloor.IsInside(CoveredCell))
                {
                    SetStrokeCell.Add(CoveredCell);
                }
            }
        }

        void CoverRoom(Point Cell)
        {
            DungeonRoomDrawing TurnedRoom = GetTurnedRoom();
            Point Corner = GetRoomCorner(TurnedRoom, Cell);
            for (int Y = 0; Y < TurnedRoom.Length; Y++)
            {
                for (int X = 0; X < TurnedRoom.Width; X++)
                {
                    if (TurnedRoom.GetGround(new Point(X, Y)) != DungeonDrawnFloor.Grounds.Rock)
                    {
                        SetStrokeCell.Add(Corner + new Point(X, Y));
                    }
                }
            }
        }

        bool DrawGround(DungeonDrawnFloor Drawn)
        {
            int RoomId = DungeonDrawnFloor.NoRoom;
            if (StrokeTool == Tools.Room)
            {
                RoomId = GetDrawnRoom(Drawn);
            }

            bool IsChanged = false;
            foreach (Point StrokeCell in SetStrokeCell)
            {
                IsChanged = DrawCell(Drawn, StrokeCell, RoomId) || IsChanged;
            }

            return IsChanged;
        }

        // The rooms of the same theme under the stroke become one, which it makes larger. A stroke that touches none starts a new room. The kind the pen gives goes to the whole room.
        int GetDrawnRoom(DungeonDrawnFloor Drawn)
        {
            int DrawnRoomId = DungeonDrawnFloor.NoRoom;
            foreach (Point StrokeCell in SetStrokeCell)
            {
                int RoomId = Drawn.GetRoomId(StrokeCell);
                if (RoomId < 0 || RoomId == DrawnRoomId || Drawn.ListRoom[RoomId].Theme != Theme)
                {
                    continue;
                }

                if (DrawnRoomId < 0)
                {
                    DrawnRoomId = RoomId;
                }
                else
                {
                    Drawn.MergeRooms(RoomId, DrawnRoomId);
                }
            }

            if (DrawnRoomId < 0)
            {
                DrawnRoomId = Drawn.AddRoom(new DungeonDrawnRoom(Theme, Kind));
            }
            else if (Kind != null)
            {
                Drawn.ListRoom[DrawnRoomId] = new DungeonDrawnRoom(Theme, Kind);
            }

            return DrawnRoomId;
        }

        bool DrawCell(DungeonDrawnFloor Drawn, Point Cell, int RoomId)
        {
            DungeonDrawnFloor.Grounds Ground = Drawn.GetGround(Cell);
            int CellRoomId = Drawn.GetRoomId(Cell);
            switch (StrokeTool)
            {
                case Tools.Room:
                    // The rooms of another theme keep their ground.
                    if (CellRoomId >= 0)
                    {
                        return false;
                    }

                    Drawn.SetCell(Cell, DungeonDrawnFloor.Grounds.Level, RoomId);
                    return true;

                case Tools.Hall:
                    if (Ground != DungeonDrawnFloor.Grounds.Rock)
                    {
                        return false;
                    }

                    Drawn.SetCell(Cell, DungeonDrawnFloor.Grounds.Level, DungeonDrawnFloor.NoRoom);
                    return true;

                case Tools.Rock:
                    Drawn.SetCell(Cell, DungeonDrawnFloor.Grounds.Rock, DungeonDrawnFloor.NoRoom);
                    return Ground != DungeonDrawnFloor.Grounds.Rock;

                case Tools.Look:
                    if (CellRoomId < 0 || Drawn.ListRoom[CellRoomId].Theme == Theme)
                    {
                        return false;
                    }

                    Drawn.ListRoom[CellRoomId] = new DungeonDrawnRoom(Theme, null);
                    return true;

                case Tools.Kind:
                    if (CellRoomId < 0 || (Drawn.ListRoom[CellRoomId].Theme == Theme && Drawn.ListRoom[CellRoomId].Kind == Kind))
                    {
                        return false;
                    }

                    Drawn.ListRoom[CellRoomId] = new DungeonDrawnRoom(Theme, Kind);
                    return true;

                case Tools.Raise:
                    return ChangeRoomGround(Drawn, Cell, DungeonDrawnFloor.Grounds.Raised);

                case Tools.Steps:
                    return ChangeRoomGround(Drawn, Cell, DungeonDrawnFloor.Grounds.Step);

                default:
                    return ChangeRoomGround(Drawn, Cell, DungeonDrawnFloor.Grounds.Level);
            }
        }

        // The halls stay level.
        static bool ChangeRoomGround(DungeonDrawnFloor Drawn, Point Cell, DungeonDrawnFloor.Grounds Ground)
        {
            int RoomId = Drawn.GetRoomId(Cell);
            if (RoomId < 0 || Drawn.GetGround(Cell) == Ground)
            {
                return false;
            }

            Drawn.SetCell(Cell, Ground, RoomId);
            return true;
        }

        bool DrawMark(DungeonDrawnFloor Drawn)
        {
            // Creatures, keys and fountains keep to the rooms, and gates to the halls.
            bool IsInHall = Drawn.GetRoomId(LastCell) < 0;
            bool IsOutOfRoom = IsInHall && (StrokeTool == Tools.Creatures || StrokeTool == Tools.Key || StrokeTool == Tools.Fountain);
            bool IsOutOfHall = !IsInHall && StrokeTool == Tools.Gate;
            if (!Drawn.HasStandingGround(LastCell) || IsOutOfRoom || IsOutOfHall)
            {
                return false;
            }

            Drawn.AddMark(new DungeonDrawnMark(GetMarkKind(StrokeTool), LastCell));
            return true;
        }

        public static DungeonDrawnMark.Kinds GetMarkKind(Tools MarkTool)
        {
            switch (MarkTool)
            {
                case Tools.StairsUp:
                    return DungeonDrawnMark.Kinds.StairsUp;

                case Tools.StairsDown:
                    return DungeonDrawnMark.Kinds.StairsDown;

                case Tools.Chest:
                    return DungeonDrawnMark.Kinds.Chest;

                case Tools.Creatures:
                    return DungeonDrawnMark.Kinds.Creatures;

                case Tools.Captive:
                    return DungeonDrawnMark.Kinds.Captive;

                case Tools.Gate:
                    return DungeonDrawnMark.Kinds.Gate;

                case Tools.Key:
                    return DungeonDrawnMark.Kinds.Key;

                case Tools.Fountain:
                    return DungeonDrawnMark.Kinds.Fountain;

                default:
                    return DungeonDrawnMark.Kinds.Wanderer;
            }
        }
    }
}
