using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The screen a dungeon is drawn on: the sheet in the middle, the floors and what is left to mend on its left, the tools on its right.
    public sealed class DungeonDrawingUI
    {
        const int TopBar = 40;
        const int FooterHeight = 28;
        const int RowHeight = 26;
        const int Margin = 8;
        const int FloorTop = 48;
        const int ToolColumnCount = 2;
        const int ShapeColumnCount = 3;

        static readonly string[] ArrayToolLabel = new string[]
        {
            "Room", "Hall", "Rock", "Look", "Kind", "Raise", "Steps", "Flatten", "Stairs up", "Stairs down", "Chest", "Creatures", "Captive", "Explorer", "Gate", "Key", "Fountain",
            "Erase mark", "Put a room", "Keep room",
        };
        static readonly string[] ArrayToolHelp = new string[]
        {
            "Drag a room. It becomes part of the rooms of the same look it touches.",
            "Drag a hall. Halls stay level.",
            "Drag over the ground to fill with rock.",
            "Drag over the rooms to give them the chosen look.",
            "Drag over the rooms to make them the chosen kind: it says what stands there, who lives there and what the chests hold.",
            "Drag over the part of a room to raise. People need steps to go up there.",
            "Drag steps in a room, beside the raised ground they lead to.",
            "Drag over raised ground and steps to make them level.",
            "Click where people arrive. A floor has one way up.",
            "Click where people go on to the next floor. A floor has one way down.",
            "Click where a chest stands.",
            "Click where creatures wait. A room has one group, chosen for its kind and for the visitors' level.",
            "Click where a captive waits for someone to free them.",
            "Click where an explorer rests.",
            "Click a hall to close it with a gate, up to three cells wide. The gates around the same part open together.",
            "Click a room to hide a key there. Its creatures keep it, or else its chest. Any key opens any gate of the floor, once.",
            "Click in a room, best along a wall, where a fountain stands. Its water heals the whole group, then needs some hours to fill again.",
            "Click a mark to take it away.",
            "Click where the chosen room goes. Wheel: turn it.",
            "Click a room to keep it under a name. Random dungeons can then have it, by the halls that are drawn to it or by any side.",
        };
        static readonly DungeonPen.Tools[] ArrayTool = Enum.GetValues<DungeonPen.Tools>();
        static readonly DungeonPenShape.Shapes[] ArrayShape = Enum.GetValues<DungeonPenShape.Shapes>();
        static readonly Color AccentColor = new Color(114, 215, 180);
        static readonly Color PanelColor = new Color(26, 34, 39);
        static readonly Color BarColor = new Color(15, 22, 26);

        readonly List<DungeonDrawingButton> ListButton;
        // In pixels. The rest is in units as large as the size of the editor's text.
        public Rectangle View;
        public DungeonSheet Sheet;
        float Scale;
        int Width;
        int Height;
        int Sidebar;
        int ToolLeft;
        // The issue whose cells show on the sheet.
        public int IssueIndex;

        public DungeonDrawingUI()
        {
            ListButton = new List<DungeonDrawingButton>();
        }

        public void Layout(Rectangle Pane, DungeonDrawingTable Table, bool CanVisit)
        {
            Scale = Math.Max(1f, Math.Min(WorldEditorUI.TextScale, Math.Min(Pane.Width / 640f, Pane.Height / 460f)));
            Width = Convert.ToInt32(Pane.Width / Scale);
            Height = Convert.ToInt32(Pane.Height / Scale);
            Sidebar = Math.Clamp(Width / 5, 150, 250);
            ToolLeft = Width - Math.Clamp(Width / 5, 170, 250);
            View = GetPixels(new Rectangle(Sidebar, TopBar, ToolLeft - Sidebar, Height - TopBar - FooterHeight));
            Sheet = new DungeonSheet(View);
            IssueIndex = Math.Clamp(IssueIndex, 0, Math.Max(0, Table.ListIssueGroup.Count - 1));
            ListButton.Clear();
            LayoutTopBar(Table, CanVisit);
            LayoutFloors(Table);
            LayoutTools(Table.Pen);
        }

        void LayoutTopBar(DungeonDrawingTable Table, bool CanVisit)
        {
            AddButton(new Rectangle(8, 6, 72, 28), DungeonDrawingButton.Commands.Done, 0, "Done", false, true);
            AddButton(new Rectangle(84, 6, 62, 28), DungeonDrawingButton.Commands.Undo, 0, "Undo", false, Table.CanUndo());
            AddButton(new Rectangle(150, 6, 62, 28), DungeonDrawingButton.Commands.Redo, 0, "Redo", false, Table.CanRedo());
            AddButton(new Rectangle(216, 6, 132, 28), DungeonDrawingButton.Commands.Visit, 0, "Visit this floor", false, CanVisit && Table.ListUnfinishedFloor.Count == 0);
        }

        void LayoutFloors(DungeonDrawingTable Table)
        {
            int Span = Sidebar - Margin * 2;
            int Half = Span / 2;
            int FloorCount = Table.Run.Drawing.ListFloor.Count;
            int Top = FloorTop;
            AddStepper(new Rectangle(Margin, Top, Span, 24), DungeonDrawingButton.Commands.Floor, "Floor " + (Table.FloorIndex + 1) + " of " + FloorCount, Table.FloorIndex > 0, Table.FloorIndex < FloorCount - 1);
            Top += RowHeight;
            AddButton(new Rectangle(Margin, Top, Half - 1, 24), DungeonDrawingButton.Commands.AddFloor, 0, "Add floor", false, Table.CanAddFloor());
            AddButton(new Rectangle(Margin + Half + 1, Top, Span - Half - 1, 24), DungeonDrawingButton.Commands.RemoveFloor, 0, "Remove", false, Table.CanRemoveFloor());
            Top += RowHeight;
            AddButton(new Rectangle(Margin, Top, Span, 24), DungeonDrawingButton.Commands.ClearFloor, 0, "Empty this floor", false, true);
            Top += RowHeight * 2;
            for (int I = 0; I < Table.ListIssueGroup.Count; I++)
            {
                DungeonIssueGroup Issue = Table.ListIssueGroup[I];
                string Label = Issue.Text;
                if (Issue.ListCell.Count > 1)
                {
                    Label = Issue.ListCell.Count + "x " + Label;
                }

                AddButton(new Rectangle(Margin, Top, Span, 24), DungeonDrawingButton.Commands.Issue, I, Label, I == IssueIndex, true);
                Top += RowHeight;
            }
        }

        void LayoutTools(DungeonPen Pen)
        {
            int Left = ToolLeft + Margin;
            int Span = Width - ToolLeft - Margin * 2;
            int Column = Span / ToolColumnCount;
            int Top = FloorTop;
            for (int T = 0; T < ArrayToolLabel.Length; T++)
            {
                Rectangle Bounds = new Rectangle(Left + T % ToolColumnCount * Column, Top + T / ToolColumnCount * RowHeight, Column - 2, 24);
                AddButton(Bounds, DungeonDrawingButton.Commands.Tool, T, ArrayToolLabel[T], ArrayTool[T] == Pen.Tool, true);
            }

            Top += (ArrayToolLabel.Length + 1) / ToolColumnCount * RowHeight + Margin;
            Column = Span / ShapeColumnCount;
            bool HasShape = DungeonPen.DrawsGround(Pen.Tool);
            for (int S = 0; S < ArrayShape.Length; S++)
            {
                Rectangle Bounds = new Rectangle(Left + S % ShapeColumnCount * Column, Top + S / ShapeColumnCount * RowHeight, Column - 2, 24);
                AddButton(Bounds, DungeonDrawingButton.Commands.Shape, S, ArrayShape[S].ToString(), HasShape && ArrayShape[S] == Pen.Shape, HasShape);
            }

            Top += RowHeight * 2;
            bool HasWidth = HasShape && DungeonPenShape.HasWidth(Pen.Shape);
            AddStepper(new Rectangle(Left, Top, Span, 24), DungeonDrawingButton.Commands.Width, "Width  " + Pen.Width, HasWidth && Pen.Width > 1, HasWidth && Pen.Width < DungeonPen.WidestLine);
            Top += RowHeight + Margin;
            List<DungeonTheme> ListTheme = DungeonTheme.GetThemes();
            Column = Span / ListTheme.Count;
            bool HasKind = Pen.Tool == DungeonPen.Tools.Room || Pen.Tool == DungeonPen.Tools.Kind || Pen.Tool == DungeonPen.Tools.PutRoom;
            bool HasTheme = HasKind || Pen.Tool == DungeonPen.Tools.Look;
            for (int T = 0; T < ListTheme.Count; T++)
            {
                Rectangle Bounds = new Rectangle(Left + T * Column, Top, Column - 2, 24);
                AddButton(Bounds, DungeonDrawingButton.Commands.Theme, T, ListTheme[T].Name, HasTheme && ListTheme[T] == Pen.Theme, HasTheme);
            }

            Top += RowHeight;
            bool HasSeveralKinds = HasKind && Pen.GetKinds().Count > 1;
            AddStepper(new Rectangle(Left, Top, Span, 24), DungeonDrawingButton.Commands.Kind, GetKindLabel(Pen), HasSeveralKinds, HasSeveralKinds);
        }

        static string GetKindLabel(DungeonPen Pen)
        {
            if (Pen.Kind != null)
            {
                return Pen.Kind.Name;
            }

            if (Pen.Tool == DungeonPen.Tools.PutRoom)
            {
                return "No room kept yet";
            }

            return "For its use";
        }

        // A < button, a label and a > button. The buttons send -1 and 1.
        void AddStepper(Rectangle Bounds, DungeonDrawingButton.Commands Command, string Label, bool CanGoBack, bool CanGoOn)
        {
            AddButton(new Rectangle(Bounds.X, Bounds.Y, 24, Bounds.Height), Command, -1, "<", false, CanGoBack);
            AddButton(new Rectangle(Bounds.X + 26, Bounds.Y, Bounds.Width - 52, Bounds.Height), DungeonDrawingButton.Commands.None, 0, Label, false, false);
            AddButton(new Rectangle(Bounds.Right - 24, Bounds.Y, 24, Bounds.Height), Command, 1, ">", false, CanGoOn);
        }

        void AddButton(Rectangle Bounds, DungeonDrawingButton.Commands Command, int Value, string Label, bool IsActive, bool IsEnabled)
        {
            ListButton.Add(new DungeonDrawingButton(Bounds, Command, Value, Label, IsActive, IsEnabled));
        }

        // The one under a point of the pane, in pixels. Null where there is none, or one that can't be used now.
        public DungeonDrawingButton GetButton(Point Pointer)
        {
            foreach (DungeonDrawingButton ShownButton in ListButton)
            {
                if (ShownButton.IsEnabled && GetPixels(ShownButton.Bounds).Contains(Pointer))
                {
                    return ShownButton;
                }
            }

            return null;
        }

        Rectangle GetPixels(Rectangle Units)
        {
            Point Start = (Units.Location.ToVector2() * Scale).ToPoint();
            Point End = (new Vector2(Units.Right, Units.Bottom) * Scale).ToPoint();
            return new Rectangle(Start, End - Start);
        }

        public void Draw(CustomSpriteBatch g, DungeonDrawingTable Table, Point Pointer)
        {
            WorldEditorUI.Fill(g, View, BarColor);
            Sheet.DrawFloor(g, Table.GetFloor());
            Sheet.DrawWalls(g, Table.ListWall);
            Sheet.DrawGates(g, Table.ListGate);
            if (IssueIndex < Table.ListIssueGroup.Count)
            {
                Sheet.TintCells(g, Table.ListIssueGroup[IssueIndex].ListCell, new Color(255, 120, 0) * 0.65f);
            }

            Sheet.TintCells(g, Table.Pen.SetStrokeCell, AccentColor * 0.6f);
            Matrix PaneScale = g.Scale;
            g.End();
            g.Scale = Matrix.CreateScale(Scale);
            g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullCounterClockwise);
            DrawPanels(g, Table, Pointer);
            g.End();
            g.Scale = PaneScale;
            g.Begin();
        }

        void DrawPanels(CustomSpriteBatch g, DungeonDrawingTable Table, Point Pointer)
        {
            WorldEditorUI.Fill(g, new Rectangle(0, 0, Width, TopBar), BarColor);
            WorldEditorUI.Fill(g, new Rectangle(0, TopBar, Sidebar, Height - TopBar - FooterHeight), PanelColor);
            WorldEditorUI.Fill(g, new Rectangle(ToolLeft, TopBar, Width - ToolLeft, Height - TopBar - FooterHeight), PanelColor);
            WorldEditorUI.Fill(g, new Rectangle(0, Height - FooterHeight, Width, FooterHeight), BarColor);
            string Heading = "Left to mend";
            if (Table.ListIssueGroup.Count == 0)
            {
                Heading = "This floor is ready";
            }

            WorldEditorUI.Label(g, Heading, Margin, FloorTop + RowHeight * 4 - 22, Sidebar - Margin * 2, AccentColor);
            WorldEditorUI.Label(g, GetUnfinishedFloors(Table), 360, 11, Width - 368, Color.Silver);
            WorldEditorUI.Label(g, GetHint(Table, Pointer), Margin, Height - 24, Width - Margin * 2, Color.White);
            foreach (DungeonDrawingButton ShownButton in ListButton)
            {
                DrawButton(g, ShownButton, Pointer);
            }
        }

        void DrawButton(CustomSpriteBatch g, DungeonDrawingButton ShownButton, Point Pointer)
        {
            Color Background = new Color(44, 56, 62);
            Color Ink = Color.White;
            if (ShownButton.IsActive)
            {
                Background = new Color(38, 102, 83);
            }
            else if (!ShownButton.IsEnabled)
            {
                Background = new Color(32, 40, 45);
                Ink = new Color(146, 158, 163);
            }
            else if (GetPixels(ShownButton.Bounds).Contains(Pointer))
            {
                Background = new Color(62, 80, 88);
            }

            WorldEditorUI.Fill(g, ShownButton.Bounds, Background);
            int LabelLeft = ShownButton.Bounds.X + 4;
            Rectangle IconBounds = new Rectangle(LabelLeft, ShownButton.Bounds.Y + 5, 14, 14);
            if (ShownButton.Command == DungeonDrawingButton.Commands.Tool && HasIcon(ShownButton.Value))
            {
                DungeonSheet.DrawMark(g, DungeonPen.GetMarkKind(ArrayTool[ShownButton.Value]), IconBounds);
                LabelLeft += 20;
            }
            else if (ShownButton.Command == DungeonDrawingButton.Commands.Theme)
            {
                WorldEditorUI.Fill(g, new Rectangle(ShownButton.Bounds.X, ShownButton.Bounds.Bottom - 3, ShownButton.Bounds.Width, 3), DungeonTheme.GetThemes()[ShownButton.Value].SheetColor);
            }

            WorldEditorUI.Label(g, ShownButton.Label, LabelLeft, ShownButton.Bounds.Y + 3, ShownButton.Bounds.Right - LabelLeft - 2, Ink);
        }

        static bool HasIcon(int ToolIndex)
        {
            DungeonPen.Tools ShownTool = ArrayTool[ToolIndex];
            return !DungeonPen.DrawsGround(ShownTool) && ShownTool < DungeonPen.Tools.EraseMark;
        }

        static string GetUnfinishedFloors(DungeonDrawingTable Table)
        {
            if (Table.ListUnfinishedFloor.Count == 0)
            {
                return "People can go through this dungeon.";
            }

            List<string> ListFloorName = new List<string>();
            foreach (int UnfinishedFloorIndex in Table.ListUnfinishedFloor)
            {
                ListFloorName.Add((UnfinishedFloorIndex + 1).ToString());
            }

            return "The dungeon stays closed until these floors are mended: " + string.Join(", ", ListFloorName);
        }

        // What the room under the pointer is like, for the tools about that. Empty elsewhere.
        string GetRoomText(DungeonDrawingTable Table, Point Pointer)
        {
            Point Cell = Sheet.GetCell(Pointer);
            bool IsAboutKind = Table.Pen.Tool == DungeonPen.Tools.Kind || Table.Pen.Tool == DungeonPen.Tools.KeepRoom;
            if (!IsAboutKind || !View.Contains(Pointer) || !DungeonDrawnFloor.IsInside(Cell) || Table.GetFloor().GetRoomId(Cell) < 0)
            {
                return string.Empty;
            }

            DungeonDrawnRoom PointedRoom = Table.GetFloor().ListRoom[Table.GetFloor().GetRoomId(Cell)];
            if (PointedRoom.Kind == null)
            {
                return PointedRoom.Theme.Name + ", furnished for its use.  ";
            }

            return PointedRoom.Theme.Name + ", " + PointedRoom.Kind.Name + ".  ";
        }

        // How large the stroke is while the pen is down, and what the tool does otherwise.
        string GetHint(DungeonDrawingTable Table, Point Pointer)
        {
            if (Table.Message.Length > 0)
            {
                return Table.Message;
            }

            if (Table.Pen.SetStrokeCell.Count <= 1)
            {
                string RoomText = GetRoomText(Table, Pointer);
                if (RoomText.Length > 0)
                {
                    return RoomText + ArrayToolHelp[Convert.ToInt32(Table.Pen.Tool)];
                }

                return ArrayToolHelp[Convert.ToInt32(Table.Pen.Tool)] + "  Right button: erase.  Wheel: width.  Ctrl+Z: undo.";
            }

            Point First = new Point(DungeonDrawnFloor.Size);
            Point Last = Point.Zero;
            foreach (Point StrokeCell in Table.Pen.SetStrokeCell)
            {
                First = new Point(Math.Min(First.X, StrokeCell.X), Math.Min(First.Y, StrokeCell.Y));
                Last = new Point(Math.Max(Last.X, StrokeCell.X), Math.Max(Last.Y, StrokeCell.Y));
            }

            Point Size = Last - First + new Point(1);
            float CellMeters = DungeonKit.CellSize / PracticeMath.UnitsPerMeter;
            return Size.X + " x " + Size.Y + " cells, " + Size.X * CellMeters + " x " + Size.Y * CellMeters + " m";
        }
    }
}
