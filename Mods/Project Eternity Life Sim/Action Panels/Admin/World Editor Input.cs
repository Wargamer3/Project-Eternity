using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The admin editors' input: the mouse and keyboard, or a pointer the gamepad moves, whichever was used last, with the previous frame
    // of the one in use so a press is read once.
    public sealed class WorldEditorInput
    {
        readonly WorldEditorController Controller;
        MouseState HardwareMouse;
        KeyboardState HardwareKeys;
        public MouseState PreviousMouse;
        public KeyboardState PreviousKeys;
        // In the pane, from its top left corner.
        public Point Pointer;

        public WorldEditorInput()
        {
            Controller = new WorldEditorController();
        }

        // Starts on the gamepad when the player has no keyboard or opened the editor with it, without reading the button that opened it.
        public void Open(PlayerOverseer Owner)
        {
            PreviousMouse = Mouse.GetState();
            PreviousKeys = Keyboard.GetState();
            HardwareMouse = PreviousMouse;
            HardwareKeys = PreviousKeys;
            Controller.Center(Owner.Pane);
            Controller.Active = !Owner.OwnsKeyboard || Owner.EditorPressed();
            if (Controller.Active)
            {
                PreviousMouse = new MouseState();
                PreviousKeys = new KeyboardState();
            }
        }

        public bool IsPadActive()
        {
            return Controller.Active;
        }

        // Moves to the gamepad when it is used and to the mouse and keyboard when they are, but only between drags. Returns true when it
        // changed, so the editor can drop what the other one was doing.
        public bool ChooseDevice(PlayerOverseer Owner, ControllerHelper Pad, MouseState MouseNow, KeyboardState KeysNow)
        {
            bool MouseActivity = MouseNow != HardwareMouse || KeysNow != HardwareKeys;
            bool UsePad = Controller.Active;
            if (Pad == null)
            {
                UsePad = false;
            }
            else if (!Owner.OwnsKeyboard || (PreviousMouse.LeftButton == ButtonState.Released && PreviousMouse.RightButton == ButtonState.Released))
            {
                if (!Owner.OwnsKeyboard || WorldEditorController.IsUsing(Pad))
                {
                    UsePad = true;
                }
                else if (MouseActivity)
                {
                    UsePad = false;
                }
            }

            bool Changed = UsePad != Controller.Active;
            if (Changed)
            {
                PreviousMouse = HardwareMouse;
                PreviousKeys = HardwareKeys;
                if (UsePad)
                {
                    PreviousMouse = new MouseState();
                    PreviousKeys = new KeyboardState();
                }
                Controller.Active = UsePad;
            }

            HardwareMouse = MouseNow;
            HardwareKeys = KeysNow;
            return Changed;
        }

        // The left stick moves the pointer, A presses, and the d-pad turns the wheel.
        public MouseState ReadPadPointer(ControllerHelper Pad, Rectangle Pane, GameTime Time)
        {
            float Seconds = Math.Min(.1f, Convert.ToSingle(Time.ElapsedGameTime.TotalSeconds));
            return Controller.ReadPointer(Pad, Pane, Seconds, PreviousMouse.ScrollWheelValue);
        }

        public void PlacePointer(MouseState MouseNow, Rectangle Pane)
        {
            Pointer = new Point(MouseNow.X - Pane.X, MouseNow.Y - Pane.Y);
        }

        public bool IsFocusing()
        {
            return Controller.Focusing;
        }

        public void SetFocusing(bool Focusing)
        {
            Controller.Focusing = Focusing;
        }

        // Moves the gamepad's cursor to a point of the pane.
        public void PlacePadPointer(Point PanePoint)
        {
            Controller.PlaceAt(PanePoint);
            Pointer = PanePoint;
        }

        public bool Pressed(KeyboardState State, Keys Key)
        {
            return State.IsKeyDown(Key) && PreviousKeys.IsKeyUp(Key);
        }

        public void EndFrame(MouseState MouseNow, KeyboardState KeysNow)
        {
            PreviousMouse = MouseNow;
            PreviousKeys = KeysNow;
        }

        // The gamepad's cursor, drawn only while the gamepad is in use. The dungeon editor also shows its controls over the view; the world
        // editor lists them on its controls line.
        public void DrawPadPointer(CustomSpriteBatch Batch, Rectangle View, bool DungeonHelp)
        {
            if (Controller.Active)
            {
                Controller.Draw(Batch, View, Pointer, DungeonHelp);
            }
        }
    }
}
