using System;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Draws the dungeon of a gate by hand, over the world editor where the gate was chosen.
    public sealed class ActionPanelDungeonDrawing : ActionPanelAdminMenu
    {
        readonly ActionPanelWorldEditor Editor;
        // The editor's own, so that neither reads twice what closes the other.
        readonly WorldEditorInput Input;
        readonly DungeonDrawingTable Table;
        readonly DungeonDrawingUI UI;
        // The name of a room to keep, while the player types it.
        Task<string> RoomNameInput;
        int NamedRoomId;

        public ActionPanelDungeonDrawing(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Holder, ActionPanelWorldEditor Editor, WorldEditorInput Input, DungeonRun Run)
            : base(Owner, MapManager, Holder, false)
        {
            this.Editor = Editor;
            this.Input = Input;
            Table = new DungeonDrawingTable(Run);
            UI = new DungeonDrawingUI();
        }

        public override void OnSelect()
        {
        }

        public override void DoUpdate(GameTime gameTime)
        {
            ControllerHelper Pad = Owner.GetEditorPad();
            MouseState MouseNow = Mouse.GetState();
            KeyboardState KeysNow = Keyboard.GetState();
            if (Input.ChooseDevice(Owner, Pad, MouseNow, KeysNow))
            {
                Table.Pen.Cancel();
            }

            if (Input.IsPadActive())
            {
                MouseNow = ReadPadPointer(Pad, gameTime);
                KeysNow = ReadPadKeys(Pad);
            }

            if (Input.IsPadActive() || Owner.OwnsKeyboard)
            {
                ReadFrame(MouseNow, KeysNow);
                Input.EndFrame(MouseNow, KeysNow);
            }

            Owner.EndKeys();
        }

        // X is the other end of the pen.
        MouseState ReadPadPointer(ControllerHelper Pad, GameTime gameTime)
        {
            MouseState PadPointer = Input.ReadPadPointer(Pad, Owner.Pane, gameTime);
            ButtonState EraserState = ButtonState.Released;
            if (Pad.IsButtonDown(Buttons.X))
            {
                EraserState = ButtonState.Pressed;
            }

            return new MouseState(PadPointer.X, PadPointer.Y, PadPointer.ScrollWheelValue, PadPointer.LeftButton, ButtonState.Released, EraserState, ButtonState.Released, ButtonState.Released);
        }

        static KeyboardState ReadPadKeys(ControllerHelper Pad)
        {
            if (Pad.IsButtonDown(Buttons.B))
            {
                return new KeyboardState(Keys.Escape);
            }

            if (Pad.IsButtonDown(Buttons.LeftShoulder))
            {
                return new KeyboardState(Keys.LeftControl, Keys.Z);
            }

            if (Pad.IsButtonDown(Buttons.RightShoulder))
            {
                return new KeyboardState(Keys.LeftControl, Keys.Y);
            }

            return new KeyboardState();
        }

        void ReadFrame(MouseState MouseNow, KeyboardState KeysNow)
        {
            Input.PlacePointer(MouseNow, Owner.Pane);
            Layout();
            if (RoomNameInput != null)
            {
                ReadRoomName();
                return;
            }

            if (Table.Pen.IsDown())
            {
                ReadStroke(MouseNow, KeysNow);
                return;
            }

            if (Input.Pressed(KeysNow, Keys.Escape) || Input.Pressed(KeysNow, Keys.F1))
            {
                RemoveFromPanelList(this);
                return;
            }

            ReadHistory(KeysNow);
            ReadWheel(MouseNow);
            bool IsPressed = MouseNow.LeftButton == ButtonState.Pressed && Input.PreviousMouse.LeftButton == ButtonState.Released;
            bool IsErasing = MouseNow.RightButton == ButtonState.Pressed && Input.PreviousMouse.RightButton == ButtonState.Released;
            if (IsPressed || IsErasing)
            {
                Table.Message = string.Empty;
            }

            Point Cell = UI.Sheet.GetCell(Input.Pointer);
            if (UI.View.Contains(Input.Pointer) && DungeonDrawnFloor.IsInside(Cell))
            {
                if (IsPressed)
                {
                    Table.Pen.Press(Cell);
                }
                else if (IsErasing)
                {
                    Table.Pen.PressEraser(Cell);
                }
            }
            else if (IsPressed)
            {
                Press(UI.GetButton(Input.Pointer));
            }
        }

        void ReadStroke(MouseState MouseNow, KeyboardState KeysNow)
        {
            if (Input.Pressed(KeysNow, Keys.Escape))
            {
                Table.Pen.Cancel();
                return;
            }

            Point Cell = UI.Sheet.GetCell(Input.Pointer);
            if (DungeonDrawnFloor.IsInside(Cell))
            {
                Table.Pen.MoveTo(Cell);
            }

            ReadWheel(MouseNow);
            if (MouseNow.LeftButton == ButtonState.Pressed || MouseNow.RightButton == ButtonState.Pressed)
            {
                return;
            }

            if (Table.Pen.IsKeepingRoom())
            {
                AskRoomName();
            }
            else
            {
                Table.Lift();
            }
        }

        // With the gamepad the room keeps the name it is offered.
        void AskRoomName()
        {
            NamedRoomId = Table.GetFloor().GetRoomId(Table.Pen.GetStrokeCell());
            Table.Pen.Cancel();
            if (NamedRoomId < 0)
            {
                return;
            }

            string OfferedName = Table.GetFloor().ListRoom[NamedRoomId].GetOfferedName();
            if (Input.IsPadActive())
            {
                Table.KeepRoom(NamedRoomId, OfferedName);
                return;
            }

            RoomNameInput = KeyboardInput.Show("Keep this room", "Its name. A room already kept under that name takes this shape.", OfferedName);
        }

        void ReadRoomName()
        {
            if (!RoomNameInput.IsCompleted)
            {
                return;
            }

            // Null when the player gave up.
            string RoomName = RoomNameInput.GetAwaiter().GetResult();
            RoomNameInput = null;
            if (RoomName != null)
            {
                Table.KeepRoom(NamedRoomId, RoomName);
            }
        }

        void ReadHistory(KeyboardState KeysNow)
        {
            bool IsControlHeld = KeysNow.IsKeyDown(Keys.LeftControl) || KeysNow.IsKeyDown(Keys.RightControl);
            if (IsControlHeld && Input.Pressed(KeysNow, Keys.Z) && Table.CanUndo())
            {
                Table.Undo();
            }
            else if (IsControlHeld && Input.Pressed(KeysNow, Keys.Y) && Table.CanRedo())
            {
                Table.Redo();
            }
        }

        void ReadWheel(MouseState MouseNow)
        {
            int Turn = Math.Sign(MouseNow.ScrollWheelValue - Input.PreviousMouse.ScrollWheelValue);
            if (Turn == 0)
            {
                return;
            }

            if (Table.Pen.Tool == DungeonPen.Tools.PutRoom)
            {
                Table.Pen.TurnRoom(Turn);
            }
            else if (!Table.Pen.IsDown())
            {
                Table.Pen.ChangeWidth(Turn);
            }
        }

        void Press(DungeonDrawingButton PressedButton)
        {
            if (PressedButton == null)
            {
                return;
            }

            switch (PressedButton.Command)
            {
                case DungeonDrawingButton.Commands.Tool:
                    Table.Pen.ChooseTool(Enum.GetValues<DungeonPen.Tools>()[PressedButton.Value]);
                    break;

                case DungeonDrawingButton.Commands.Shape:
                    Table.Pen.Shape = Enum.GetValues<DungeonPenShape.Shapes>()[PressedButton.Value];
                    break;

                case DungeonDrawingButton.Commands.Width:
                    Table.Pen.ChangeWidth(PressedButton.Value);
                    break;

                case DungeonDrawingButton.Commands.Theme:
                    Table.Pen.ChooseTheme(DungeonTheme.GetThemes()[PressedButton.Value]);
                    break;

                case DungeonDrawingButton.Commands.Kind:
                    Table.Pen.ChangeKind(PressedButton.Value);
                    break;

                case DungeonDrawingButton.Commands.Floor:
                    Table.ShowFloor(Table.FloorIndex + PressedButton.Value);
                    break;

                case DungeonDrawingButton.Commands.AddFloor:
                    Table.AddFloor();
                    break;

                case DungeonDrawingButton.Commands.RemoveFloor:
                    Table.RemoveFloor();
                    break;

                case DungeonDrawingButton.Commands.ClearFloor:
                    Table.ClearFloor();
                    break;

                case DungeonDrawingButton.Commands.Undo:
                    Table.Undo();
                    break;

                case DungeonDrawingButton.Commands.Redo:
                    Table.Redo();
                    break;

                case DungeonDrawingButton.Commands.Issue:
                    UI.IssueIndex = PressedButton.Value;
                    break;

                case DungeonDrawingButton.Commands.Visit:
                    Visit();
                    break;

                case DungeonDrawingButton.Commands.Done:
                    RemoveFromPanelList(this);
                    break;
            }
        }

        // Closes the editor under this panel too.
        void Visit()
        {
            RemoveFromPanelList(this);
            Editor.Play();
            DungeonOrders.VisitDrawnFloor(MapManager.Home, Owner.Session, Owner.Session.InformationCharacter, Table.Run, Table.FloorIndex);
        }

        void Layout()
        {
            UI.Layout(Owner.Pane, Table, Owner.Session.InformationCharacter != null);
        }

        // The sheet covers the world.
        public override void Draw(CustomSpriteBatch g)
        {
            MapManager.BeginOverlay(g);
            Matrix PaneScale = g.Scale;
            g.End();
            g.Scale = Matrix.Identity;
            g.Begin();
            Layout();
            UI.Draw(g, Table, Input.Pointer);
            Input.DrawPadPointer(g, UI.View, false);
            g.End();
            g.Scale = PaneScale;
            g.Begin();
        }

        // The editor under it stays open.
        protected override void OnCancelPanel()
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelDungeonDrawing(Owner, MapManager, ListActionMenuChoice, Editor, Input, Table.Run);
        }
    }
}
