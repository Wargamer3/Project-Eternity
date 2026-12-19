using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The dungeon editor's Floor page: selects a cell on the floor plan or in the view, inspects what is on it, places, moves and removes
    // chests and occupants as undoable edits, and moves the party for testing. Every edit belongs to this entrance's dungeon only.
    sealed class DungeonFloorTools
    {
        public enum Tools { Select, Chest, Monster, Captive, Explorer }

        const int StartingGold = 12;
        const int GoldPerFloor = 5;
        const int GoldStep = 5;
        const int HealthStep = 2;
        const float LookHeight = 20f;
        const float LookDistance = 160f;

        public readonly WorldEditHistory History;
        public readonly DungeonFloorCheck Check;
        // What the selected cell holds, as the inspector shows it.
        public readonly List<string> ListSelectionLines;
        readonly DungeonRun Run;
        public Tools Tool;
        public bool HasSelection;
        public Point SelectedCell;
        // The selected chest or occupant waits for the cell it moves to.
        public bool Moving;
        public int FirstIssue;
        public string Message = "";
        DungeonFloor Floor;

        public DungeonFloorTools(DungeonRun Run)
        {
            this.Run = Run;
            History = new WorldEditHistory();
            Check = new DungeonFloorCheck();
            ListSelectionLines = new List<string>();
        }

        // Follows the floor the party stands on. A new floor or a regenerated one drops the selection and the check.
        public void Refresh(DungeonFloor ShownFloor)
        {
            if (Floor != ShownFloor)
            {
                Floor = ShownFloor;
                HasSelection = false;
                Moving = false;
                FirstIssue = 0;
                Check.Clear();
            }
            BuildSelectionLines();
        }

        public DungeonFloor GetFloor()
        {
            return Floor;
        }

        public void ChangeTool(int Step)
        {
            Tools[] ArrayTools = Enum.GetValues<Tools>();
            Tool = ArrayTools[(Convert.ToInt32(Tool) + Step + ArrayTools.Length) % ArrayTools.Length];
            Moving = false;
            Message = GetToolHelp();
        }

        public string GetToolHelp()
        {
            switch (Tool)
            {
                case Tools.Select:
                    return "Click a cell on the plan or in the view to inspect it.";

                case Tools.Chest:
                    return "Click an empty floor cell to place a chest.";
            }

            return "Click an empty floor cell to place a " + Tool.ToString().ToLowerInvariant() + ".";
        }

        // A cell clicked on the plan or in the view: the destination of a move, a new chest or occupant, or the new selection.
        public void ClickCell(Point Cell)
        {
            if (Floor.At(Cell.X, Cell.Y) == null)
            {
                return;
            }
            if (Moving)
            {
                MoveSelectionTo(Cell);
                return;
            }
            if (Tool == Tools.Chest)
            {
                PlaceChest(Cell);
            }
            else if (Tool != Tools.Select)
            {
                PlaceOccupant(Cell);
            }
            HasSelection = true;
            SelectedCell = Cell;
            BuildSelectionLines();
        }

        public void SelectCell(Point Cell)
        {
            HasSelection = true;
            SelectedCell = Cell;
            Moving = false;
            BuildSelectionLines();
        }

        public DungeonObject GetChest()
        {
            if (!HasSelection)
            {
                return null;
            }
            foreach (DungeonObject FloorChest in Floor.Objects)
            {
                if (FloorChest.X == SelectedCell.X && FloorChest.Y == SelectedCell.Y)
                {
                    return FloorChest;
                }
            }
            return null;
        }

        public DungeonSpawn GetOccupant()
        {
            if (!HasSelection)
            {
                return null;
            }
            return GetOccupantAt(SelectedCell);
        }

        DungeonSpawn GetOccupantAt(Point Cell)
        {
            foreach (DungeonSpawn FloorOccupant in Floor.Spawns)
            {
                if (FloorOccupant.X == Cell.X && FloorOccupant.Y == Cell.Y)
                {
                    return FloorOccupant;
                }
            }
            return null;
        }

        // Whether a chest or an occupant can go on a cell: open floor with nothing on it, away from the stairs.
        bool IsFree(Point Cell)
        {
            DungeonCell Target = Floor.At(Cell.X, Cell.Y);
            if (Target == null || !Target.Walkable() || Target.Role == DungeonRole.StairUp || Target.Role == DungeonRole.StairDown)
            {
                Message = "Pick an open floor cell away from the stairs.";
                return false;
            }
            if (DungeonObjects.Occupied(Floor, Target) || GetOccupantAt(Cell) != null)
            {
                Message = "Something already stands on that cell.";
                return false;
            }
            return true;
        }

        void PlaceChest(Point Cell)
        {
            if (!IsFree(Cell))
            {
                return;
            }
            DungeonObject Chest = new DungeonObject();
            Chest.X = Cell.X;
            Chest.Y = Cell.Y;
            Chest.Gold = StartingGold + Floor.Index * GoldPerFloor;
            Chest.Item = "Herb";
            Chest.Amount = 1;
            Floor.Objects.Add(Chest);
            if (!DungeonObjects.Traversable(Floor))
            {
                Floor.Objects.Remove(Chest);
                Message = "A chest there would cut off part of the floor.";
                return;
            }
            History.Add(new DungeonChestPresenceEdit(Run, Floor, Chest, "place chest"));
            Message = "Placed a chest.";
        }

        void PlaceOccupant(Point Cell)
        {
            if (!IsFree(Cell))
            {
                return;
            }
            DungeonSpawn Occupant = new DungeonSpawn();
            Occupant.X = Cell.X;
            Occupant.Y = Cell.Y;
            Occupant.Name = Tool.ToString() + " " + Floor.Index + " " + Floor.Spawns.Count;
            if (Tool == Tools.Monster)
            {
                Occupant.Kind = DungeonPersonKind.Monster;
                Occupant.Model = "Jester.glb";
                Occupant.Purse = 8 + Floor.Index;
            }
            else if (Tool == Tools.Captive)
            {
                Occupant.Kind = DungeonPersonKind.Captive;
                Occupant.Trade = Trades.ByFloor(Floor.Index, Floor.Spawns.Count);
            }
            else
            {
                Occupant.Kind = DungeonPersonKind.Explorer;
            }
            Occupant.Body = Spellcast.Unlisted(Occupant.Name);
            Occupant.HP = Occupant.Body.CurrentHP;
            PlaceBody(Floor, Occupant);
            Floor.Spawns.Add(Occupant);
            History.Add(new DungeonOccupantPresenceEdit(Run, Floor, Occupant, "place " + Tool.ToString().ToLowerInvariant()));
            Message = "Placed " + Occupant.Name + ".";
        }

        // Puts an occupant's body on the centre of its cell, in the dungeon's world: X and Y on the ground and the height in Z.
        public static void PlaceBody(DungeonFloor Floor, DungeonSpawn Occupant)
        {
            if (Occupant.Body == null)
            {
                return;
            }
            DungeonCell Cell = Floor.At(Occupant.X, Occupant.Y);
            Occupant.Body.Position = new Vector3((Occupant.X + 0.5f) * DungeonView.Cell, (Occupant.Y + 0.5f) * DungeonView.Cell, Cell.Height * DungeonView.Rise);
        }

        public void DeleteSelection()
        {
            DungeonObject Chest = GetChest();
            if (Chest != null)
            {
                Floor.Objects.Remove(Chest);
                History.Add(new DungeonChestPresenceEdit(Run, Floor, Chest, "remove chest"));
                Message = "Removed the chest.";
                return;
            }
            DungeonSpawn Occupant = GetOccupant();
            if (Occupant != null)
            {
                Floor.Spawns.Remove(Occupant);
                History.Add(new DungeonOccupantPresenceEdit(Run, Floor, Occupant, "remove " + Occupant.Name));
                Message = "Removed " + Occupant.Name + ".";
            }
        }

        public void ChangeGold(int Step)
        {
            DungeonObject Chest = GetChest();
            if (Chest == null)
            {
                return;
            }
            DungeonChestValuesEdit Edit = new DungeonChestValuesEdit(Run, Floor, Chest);
            Chest.Gold = Math.Max(0, Chest.Gold + Step * GoldStep);
            History.Add(Edit);
        }

        // An opened chest is refilled, a closed one emptied as if a party had opened it.
        public void ToggleOpened()
        {
            DungeonObject Chest = GetChest();
            if (Chest == null)
            {
                return;
            }
            DungeonChestValuesEdit Edit = new DungeonChestValuesEdit(Run, Floor, Chest);
            Chest.Opened = !Chest.Opened;
            History.Add(Edit);
        }

        public void ChangeHealth(int Step)
        {
            DungeonSpawn Occupant = GetOccupant();
            if (Occupant == null || Occupant.Body == null)
            {
                return;
            }
            DungeonOccupantValuesEdit Edit = new DungeonOccupantValuesEdit(Run, Floor, Occupant);
            Occupant.Body.MaxHP = Math.Max(1, Occupant.Body.MaxHP + Step * HealthStep);
            Occupant.Body.CurrentHP = Occupant.Body.MaxHP;
            Occupant.HP = Occupant.Body.CurrentHP;
            History.Add(Edit);
        }

        public void StartMove()
        {
            if (GetChest() == null && GetOccupant() == null)
            {
                return;
            }
            Moving = true;
            Message = "Click the cell to move it to.";
        }

        void MoveSelectionTo(Point Cell)
        {
            Moving = false;
            if (!IsFree(Cell))
            {
                return;
            }
            DungeonObject Chest = GetChest();
            DungeonSpawn Occupant = GetOccupant();
            DungeonOccupantMoveEdit Edit = new DungeonOccupantMoveEdit(Run, Floor, Chest, Occupant);
            if (Chest != null)
            {
                Chest.X = Cell.X;
                Chest.Y = Cell.Y;
                if (!DungeonObjects.Traversable(Floor))
                {
                    Edit.Switch();
                    Message = "A chest there would cut off part of the floor.";
                    return;
                }
            }
            else
            {
                Occupant.X = Cell.X;
                Occupant.Y = Cell.Y;
                PlaceBody(Floor, Occupant);
            }
            History.Add(Edit);
            SelectedCell = Cell;
            Message = "Moved.";
        }

        public void StepHistory(bool Forward)
        {
            Message = History.Step(Forward);
            Moving = false;
        }

        // Puts the party on the selected cell of this floor, or on the stairs of the floor above or below, to test from there.
        public void MovePartyHere(PlayerOverseer Owner)
        {
            DungeonCell Target = Floor.At(SelectedCell.X, SelectedCell.Y);
            if (!HasSelection || Target == null || !Target.Walkable())
            {
                Message = "Select an open floor cell first.";
                return;
            }
            Run.MoveParty(Owner.Session.PartyId, Floor.Index, SelectedCell.X, SelectedCell.Y);
            FrameParty(Owner);
            Message = "Moved the party.";
        }

        public void MovePartyToFloor(PlayerOverseer Owner, int Step)
        {
            int TargetIndex = Floor.Index + Step;
            DungeonFloor TargetFloor = Run.Visit(TargetIndex);
            if (TargetFloor == null)
            {
                Message = "There is no floor " + (TargetIndex + 1) + ".";
                return;
            }
            Point Arrival = new Point(TargetFloor.UpX, TargetFloor.UpY);
            if (Step < 0 || Arrival.X < 0)
            {
                Arrival = new Point(TargetFloor.DownX, TargetFloor.DownY);
            }
            if (Arrival.X < 0)
            {
                Arrival = new Point(TargetFloor.EntryX, TargetFloor.EntryY);
            }
            Run.MoveParty(Owner.Session.PartyId, TargetIndex, Arrival.X, Arrival.Y);
            FrameParty(Owner);
            Message = "The party is on floor " + (TargetIndex + 1) + ".";
        }

        void FrameParty(PlayerOverseer Owner)
        {
            string PartyId = Owner.Session.PartyId;
            Owner.Session.DungeonAimTarget = null;
            Owner.Session.DungeonAimX = Run.CellX[PartyId];
            Owner.Session.DungeonAimY = Run.CellY[PartyId];
            DungeonView.Frame(Owner.Camera, Run, PartyId);
        }

        // Turns the party's camera to the selected cell.
        public void LookAtSelection(Camera3D Camera)
        {
            if (!HasSelection)
            {
                return;
            }
            Vector3 Focus = DungeonView.Spot(SelectedCell.X, SelectedCell.Y, 0);
            Focus.Y = LookHeight;
            LifeSimFreeCamera.Frame(Camera, Focus, LookDistance);
        }

        public void RunCheck()
        {
            Check.Run(Run, Floor);
            FirstIssue = 0;
            Message = Check.ListIssues.Count + " issues on floor " + (Floor.Index + 1) + ".";
            if (Check.ListIssues.Count == 0)
            {
                Message = "Floor " + (Floor.Index + 1) + " passes: stairs reachable, nothing blocked.";
            }
        }

        public void SelectIssue(int IssueIndex, Camera3D Camera)
        {
            DungeonIssue Issue = Check.ListIssues[IssueIndex];
            SelectCell(Issue.Cell);
            LookAtSelection(Camera);
            Message = Issue.Text;
        }

        void BuildSelectionLines()
        {
            ListSelectionLines.Clear();
            if (!HasSelection || Floor == null)
            {
                return;
            }
            DungeonCell Cell = Floor.At(SelectedCell.X, SelectedCell.Y);
            if (Cell == null)
            {
                HasSelection = false;
                return;
            }
            ListSelectionLines.Add("Cell " + Cell.X + ", " + Cell.Y + "  " + Cell.Role + "  height " + Cell.Height);
            if (Cell.RoomId >= 0 && Cell.RoomId < Floor.RoomDetails.Count)
            {
                ListSelectionLines.Add("Room " + Cell.RoomId + "  " + Floor.RoomDetails[Cell.RoomId].Purpose);
            }
            int Distance = Check.GetDistance(Floor, Cell.X, Cell.Y);
            if (Distance < 0)
            {
                ListSelectionLines.Add("Not reachable from the entry");
            }
            else
            {
                ListSelectionLines.Add(Distance + " cells from the entry");
            }
            DungeonObject Chest = GetChest();
            if (Chest != null)
            {
                string State = "closed";
                if (Chest.Opened)
                {
                    State = "opened";
                }
                ListSelectionLines.Add("Chest  " + Chest.Gold + " gold, " + Chest.Item + " x" + Chest.Amount + ", " + State);
            }
            DungeonSpawn Occupant = GetOccupant();
            if (Occupant != null)
            {
                ListSelectionLines.Add(Occupant.Kind + "  " + Occupant.Name);
                if (Occupant.Body != null)
                {
                    ListSelectionLines.Add(DungeonView.HealthText(Occupant.Body));
                }
                if (Occupant.Kind == DungeonPersonKind.Monster)
                {
                    string Drop = "no drop";
                    if (!string.IsNullOrEmpty(Occupant.Drop))
                    {
                        Drop = "drops " + Occupant.Drop;
                    }
                    ListSelectionLines.Add("Purse " + Occupant.Purse + ", " + Drop);
                }
                else if (Occupant.Kind == DungeonPersonKind.Captive)
                {
                    string Freed = "waiting";
                    if (Occupant.Freed)
                    {
                        Freed = "freed";
                    }
                    ListSelectionLines.Add("Trade " + Occupant.Trade + ", " + Freed);
                }
            }
        }

        // Outlines the selected cell in white and the cells of the check's issues in orange, in the party's view.
        public void DrawMarks(CustomSpriteBatch Batch, Viewport Pane, Matrix View, Matrix Projection, Rectangle Clip)
        {
            foreach (DungeonIssue Issue in Check.ListIssues)
            {
                DrawCellOutline(Batch, Pane, View, Projection, Clip, Issue.Cell, Color.Orange);
            }
            if (HasSelection)
            {
                Color Tint = Color.White;
                if (Moving)
                {
                    Tint = Color.Yellow;
                }
                DrawCellOutline(Batch, Pane, View, Projection, Clip, SelectedCell, Tint);
            }
        }

        void DrawCellOutline(CustomSpriteBatch Batch, Viewport Pane, Matrix View, Matrix Projection, Rectangle Clip, Point Cell, Color Tint)
        {
            float Inset = 2f;
            float MinX = Cell.X * DungeonView.Cell + Inset;
            float MinZ = Cell.Y * DungeonView.Cell + Inset;
            float MaxX = (Cell.X + 1) * DungeonView.Cell - Inset;
            float MaxZ = (Cell.Y + 1) * DungeonView.Cell - Inset;
            Vector3 CornerA = GetGroundPoint(MinX, MinZ);
            Vector3 CornerB = GetGroundPoint(MaxX, MinZ);
            Vector3 CornerC = GetGroundPoint(MaxX, MaxZ);
            Vector3 CornerD = GetGroundPoint(MinX, MaxZ);
            DrawLine(Batch, Pane, View, Projection, Clip, CornerA, CornerB, Tint);
            DrawLine(Batch, Pane, View, Projection, Clip, CornerB, CornerC, Tint);
            DrawLine(Batch, Pane, View, Projection, Clip, CornerC, CornerD, Tint);
            DrawLine(Batch, Pane, View, Projection, Clip, CornerD, CornerA, Tint);
        }

        // A point just above the dungeon's ground, in its render space: X across, Y up, Z along the floor's rows.
        Vector3 GetGroundPoint(float X, float Z)
        {
            return new Vector3(X, DungeonRun.GroundAt(Floor, X, Z) + 1f, Z);
        }

        static void DrawLine(CustomSpriteBatch Batch, Viewport Pane, Matrix View, Matrix Projection, Rectangle Clip, Vector3 From, Vector3 To, Color Tint)
        {
            Vector3 Start = Pane.Project(From, Projection, View, Matrix.Identity);
            Vector3 End = Pane.Project(To, Projection, View, Matrix.Identity);
            Vector2 StartPixel = new Vector2(Start.X, Start.Y);
            Vector2 EndPixel = new Vector2(End.X, End.Y);
            if (Start.Z <= 0f || Start.Z >= 1f || End.Z <= 0f || End.Z >= 1f || !Clip.Contains(StartPixel) || !Clip.Contains(EndPixel))
            {
                return;
            }
            Vector2 Delta = EndPixel - StartPixel;
            Batch.Draw(GameScreen.sprPixel, StartPixel, null, Tint, MathF.Atan2(Delta.Y, Delta.X), Vector2.Zero, new Vector2(Delta.Length() + 1f, 2f), SpriteEffects.None, 0f);
        }
    }
}
