using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The on-screen keyboard of the launch screen, for naming a map, checkpoint or character with the gamepad. The d-pad moves between
    // keys, A presses the focused key and B cancels. A click presses the key under the mouse, and Escape cancels.
    public sealed class LaunchKeyboard
    {
        const int BoxWidth = 560;
        const int KeyHeight = 36;
        const int RowStep = 40;
        const int KeysTop = 92;

        readonly ScreenKeyboard Keyboard;
        int FocusRow;
        int FocusColumn;

        public LaunchKeyboard(ScreenKeyboard Keyboard)
        {
            this.Keyboard = Keyboard;
        }

        // Puts the focus back on the first key, for a keyboard that just opened.
        public void FocusFirstKey()
        {
            FocusRow = 0;
            FocusColumn = 0;
        }

        public void ReadInput(MouseState Pointer, MouseState LastPointer, KeyboardState Input, KeyboardState LastKeys, GamePadState Pad, GamePadState LastPad, int Width, int Height)
        {
            if (IsPressed(Pad, LastPad, Buttons.B) || Input.IsKeyDown(Keys.Escape) && LastKeys.IsKeyUp(Keys.Escape))
            {
                Keyboard.Cancel();
                return;
            }

            int RowCount = Keyboard.ListKeyRows.Count;
            if (IsPressed(Pad, LastPad, Buttons.DPadUp))
            {
                FocusRow = Math.Max(0, FocusRow - 1);
            }
            if (IsPressed(Pad, LastPad, Buttons.DPadDown))
            {
                FocusRow = Math.Min(RowCount - 1, FocusRow + 1);
            }
            if (IsPressed(Pad, LastPad, Buttons.DPadLeft))
            {
                FocusColumn--;
            }
            if (IsPressed(Pad, LastPad, Buttons.DPadRight))
            {
                FocusColumn++;
            }
            FocusColumn = Math.Clamp(FocusColumn, 0, Keyboard.ListKeyRows[FocusRow].Count - 1);
            if (IsPressed(Pad, LastPad, Buttons.A))
            {
                Keyboard.Press(GetKeyIndex(FocusRow, FocusColumn));
                return;
            }

            if (Pointer.LeftButton != ButtonState.Pressed || LastPointer.LeftButton != ButtonState.Released)
            {
                return;
            }
            Rectangle Box = GetBox(Width, Height);
            for (int R = 0; R < RowCount; R++)
            {
                for (int K = 0; K < Keyboard.ListKeyRows[R].Count; K++)
                {
                    if (GetKeyBounds(Box, R, K).Contains(Pointer.X, Pointer.Y))
                    {
                        FocusRow = R;
                        FocusColumn = K;
                        Keyboard.Press(GetKeyIndex(R, K));
                        return;
                    }
                }
            }
        }

        public void Draw(CustomSpriteBatch g, SpriteFont Font, Texture2D Pixel, int Width, int Height)
        {
            Rectangle Box = GetBox(Width, Height);
            g.Draw(Pixel, new Rectangle(0, 0, Width, Height), new Color(0, 0, 0, 150));
            g.Draw(Pixel, Box, new Color(26, 34, 39));
            g.DrawString(Font, Keyboard.Title, new Vector2(Box.X + 10, Box.Y + 6), new Color(114, 215, 180));
            g.DrawString(Font, Keyboard.Description, new Vector2(Box.X + 10, Box.Y + 30), Color.LightGray);
            g.Draw(Pixel, new Rectangle(Box.X + 10, Box.Y + 56, Box.Width - 20, 28), new Color(15, 22, 26));
            g.DrawString(Font, Keyboard.Text + "_", new Vector2(Box.X + 16, Box.Y + 58), Color.White);
            for (int R = 0; R < Keyboard.ListKeyRows.Count; R++)
            {
                List<string> ListRow = Keyboard.ListKeyRows[R];
                for (int K = 0; K < ListRow.Count; K++)
                {
                    Rectangle KeyBounds = GetKeyBounds(Box, R, K);
                    Color Fill = new Color(40, 54, 57);
                    if (R == FocusRow && K == FocusColumn)
                    {
                        Fill = new Color(48, 103, 84);
                    }
                    g.Draw(Pixel, KeyBounds, Fill);
                    string Label = Keyboard.GetKeyLabel(ListRow[K]);
                    Vector2 Size = Font.MeasureString(Label);
                    g.DrawString(Font, Label, new Vector2(KeyBounds.Center.X - Size.X / 2f, KeyBounds.Center.Y - Size.Y / 2f), Color.White);
                }
            }
        }

        static bool IsPressed(GamePadState Pad, GamePadState LastPad, Buttons Button)
        {
            return Pad.IsButtonDown(Button) && LastPad.IsButtonUp(Button);
        }

        // The key's place in the keyboard's flattened list, which Press takes.
        int GetKeyIndex(int RowIndex, int Column)
        {
            int KeyIndex = Column;
            for (int R = 0; R < RowIndex; R++)
            {
                KeyIndex += Keyboard.ListKeyRows[R].Count;
            }
            return KeyIndex;
        }

        Rectangle GetBox(int Width, int Height)
        {
            int BoxHeight = KeysTop + Keyboard.ListKeyRows.Count * RowStep + 6;
            int W = Math.Min(BoxWidth, Width - 20);
            int H = Math.Min(BoxHeight, Height - 20);
            return new Rectangle((Width - W) / 2, (Height - H) / 2, W, H);
        }

        // Each row shares the box's width between its keys.
        Rectangle GetKeyBounds(Rectangle Box, int RowIndex, int Column)
        {
            int Span = Box.Width - 20;
            int KeyWidth = Span / Keyboard.ListKeyRows[RowIndex].Count;
            return new Rectangle(Box.X + 10 + Column * KeyWidth, Box.Y + KeysTop + RowIndex * RowStep, KeyWidth - 3, KeyHeight);
        }
    }
}
