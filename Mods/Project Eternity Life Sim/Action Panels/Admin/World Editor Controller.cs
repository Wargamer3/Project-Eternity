using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class WorldEditorController
    {
        internal bool Active;
        // The d-pad moves between the editor's buttons instead of turning the wheel.
        internal bool Focusing;
        Vector2 Position;
        float Repeat;
        int LastDirection;

        internal void Center(Rectangle Pane)
        {
            Position = new Vector2(Pane.Width / 2f, Pane.Height / 2f);
            Repeat = 0f;
            LastDirection = 0;
        }

        internal static bool IsUsing(ControllerHelper Pad)
        {
            return Pad.LeftStickPosition().LengthSquared() > .01f || Pad.RightStickPosition().LengthSquared() > .01f || Pad.IsButtonDown(Buttons.A) || Pad.IsButtonDown(Buttons.X)
                || Pad.IsButtonDown(Buttons.Y) || Pad.IsButtonDown(Buttons.B) || Pad.IsButtonDown(Buttons.Back) || Pad.IsButtonDown(Buttons.LeftShoulder) || Pad.IsButtonDown(Buttons.RightShoulder)
                || Pad.IsButtonDown(Buttons.LeftTrigger) || Pad.IsButtonDown(Buttons.RightTrigger) || Pad.IsButtonDown(Buttons.RightStick)
                || Pad.IsButtonDown(Buttons.DPadUp) || Pad.IsButtonDown(Buttons.DPadDown) || Pad.IsButtonDown(Buttons.DPadLeft) || Pad.IsButtonDown(Buttons.DPadRight);
        }

        internal MouseState ReadPointer(ControllerHelper Pad, Rectangle Pane, float Seconds, int Wheel)
        {
            Vector2 Stick = Pad.LeftStickPosition();
            if (Stick.LengthSquared() > .01f)
            {
                float Speed = Math.Max(440f, Pane.Width * .8f) * Math.Min(1f, Stick.Length());
                Position += new Vector2(Stick.X, -Stick.Y) * Speed * Seconds;
            }
            Position = Vector2.Clamp(Position, Vector2.Zero, new Vector2(Math.Max(0, Pane.Width - 1), Math.Max(0, Pane.Height - 1)));
            int Direction = 0;
            if (Pad.IsButtonDown(Buttons.DPadUp))
            {
                Direction++;
            }
            if (Pad.IsButtonDown(Buttons.DPadDown))
            {
                Direction--;
            }
            Repeat -= Seconds;
            if (Focusing)
            {
                Direction = 0;
            }
            if (Direction != 0 && (Direction != LastDirection || Repeat <= 0f))
            {
                Wheel += Direction * 120;
                Repeat = .12f;
                if (Direction != LastDirection)
                {
                    Repeat = .36f;
                }
            }
            LastDirection = Direction;
            ButtonState Select = ButtonState.Released;
            if (Pad.IsButtonDown(Buttons.A))
            {
                Select = ButtonState.Pressed;
            }
            return new MouseState(Pane.X + Convert.ToInt32(Position.X), Pane.Y + Convert.ToInt32(Position.Y), Wheel, Select, ButtonState.Released, ButtonState.Released, ButtonState.Released, ButtonState.Released);
        }

        // Puts the cursor on a point of the pane, such as the button the focus moved to.
        internal void PlaceAt(Point PanePoint)
        {
            Position = new Vector2(PanePoint.X, PanePoint.Y);
        }

        internal void Draw(CustomSpriteBatch Batch, Rectangle View, Point Pointer, bool DungeonHelp)
        {
            if (DungeonHelp)
            {
                Rectangle Help = new Rectangle(View.X, View.Bottom - 44, View.Width, 44);
                WorldEditorUI.Fill(Batch, Help, new Color(18, 23, 29, 222));
                WorldEditorUI.Label(Batch, "LS cursor   A select   B back", Help.X + 5, Help.Y, Help.Width - 10, Color.White);
                WorldEditorUI.Label(Batch, "LB/RB tabs   D-pad scroll", Help.X + 5, Help.Y + 20, Help.Width - 10, Color.White);
            }
            WorldEditorUI.Fill(Batch, new Rectangle(Pointer.X - 8, Pointer.Y - 2, 17, 5), Color.Black);
            WorldEditorUI.Fill(Batch, new Rectangle(Pointer.X - 2, Pointer.Y - 8, 5, 17), Color.Black);
            WorldEditorUI.Fill(Batch, new Rectangle(Pointer.X - 7, Pointer.Y, 15, 1), Color.White);
            WorldEditorUI.Fill(Batch, new Rectangle(Pointer.X, Pointer.Y - 7, 1, 15), Color.White);
        }
    }
}
