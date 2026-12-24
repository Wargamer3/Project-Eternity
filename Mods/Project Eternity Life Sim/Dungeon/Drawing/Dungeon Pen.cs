using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the player draws a floor with. A stroke shows as it is made, and changes the floor once the pen is lifted.
    public sealed class DungeonPen
    {
        public enum Tools { Room, Hall, Rock, Look, Raise, Steps, Flatten, StairsUp, StairsDown, Chest, Creatures, Captive, Wanderer, EraseMark }

        public const int WidestLine = 8;

        public Tools Tool;
        // What the stroke does: what the tool does, or taking away what the tool draws.
        Tools StrokeTool;
        public DungeonPenShape.Shapes Shape;
        public int Width;
        // What the rooms it draws are built like.
        public DungeonTheme Theme;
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
            else
            {
                IsChanged = DrawMark(Drawn);
            }

            SetStrokeCell.Clear();
            return IsChanged;
        }

        void CoverCells(Point Cell)
        {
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

        // The rooms of the same theme under the stroke become one, which it makes larger. A stroke that touches none starts a new room.
        int GetDrawnRoom(DungeonDrawnFloor Drawn)
        {
            int DrawnRoomId = DungeonDrawnFloor.NoRoom;
            foreach (Point StrokeCell in SetStrokeCell)
            {
                int RoomId = Drawn.GetRoomId(StrokeCell);
                if (RoomId < 0 || RoomId == DrawnRoomId || Drawn.ListRoomTheme[RoomId] != Theme)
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
                DrawnRoomId = Drawn.AddRoom(Theme);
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
                    if (CellRoomId < 0 || Drawn.ListRoomTheme[CellRoomId] == Theme)
                    {
                        return false;
                    }

                    Drawn.ListRoomTheme[CellRoomId] = Theme;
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
            // Creatures keep to the rooms.
            bool IsOutOfRoom = StrokeTool == Tools.Creatures && Drawn.GetRoomId(LastCell) < 0;
            if (!Drawn.HasStandingGround(LastCell) || IsOutOfRoom)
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

                default:
                    return DungeonDrawnMark.Kinds.Wanderer;
            }
        }
    }
}
