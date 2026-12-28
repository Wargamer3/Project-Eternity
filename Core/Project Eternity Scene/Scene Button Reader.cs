using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// Tells a scene what the player does with the controls of the game. Keeping a button down only counts as one press: a scene can ask for several.
    /// It reads the keyboard, the mouse and the first gamepad; a game with other controls overrides how a button and the stick are read.
    /// </summary>
    public class SceneButtonReader
    {
        private static readonly SceneButtonPrompt.Buttons[] ArrayButton = (SceneButtonPrompt.Buttons[])Enum.GetValues(typeof(SceneButtonPrompt.Buttons));
        private readonly bool[] ArrayHeld;
        private readonly ControllerHelper Pad;

        public SceneButtonReader()
        {
            Pad = new ControllerHelper(PlayerIndex.One);
            // Those down before the first reading have to be released first.
            ArrayHeld = new bool[ArrayButton.Length];
            Array.Fill(ArrayHeld, true);
        }

        /// <summary>
        /// Gives the scene what the player did since the last call. Called once for each frame of the game, even while the scene asks for nothing.
        /// </summary>
        public void Read(CinematicPlayback Playback)
        {
            ScenePromptInput Input = new ScenePromptInput();
            for (int B = 0; B < ArrayButton.Length; B++)
            {
                bool IsDown = IsHeld(ArrayButton[B]);
                if (IsDown)
                {
                    Input.SetHeldButton.Add(ArrayButton[B]);
                    if (!ArrayHeld[B])
                    {
                        Input.SetPressedButton.Add(ArrayButton[B]);
                    }
                }

                ArrayHeld[B] = IsDown;
            }

            if (Playback.AskedPrompt != null)
            {
                Pad.Update();
                // A stick pushed up gives a positive height; the screen counts down.
                Input.Stick = GetStick() * new Vector2(1, -1);
                Input.MouseMove = GetMouseMove();
                Playback.FollowInput(Input);
            }
        }

        /// <summary>
        /// Where the player pushes the stick that turns and swipes, as the gamepad gives it.
        /// </summary>
        protected virtual Vector2 GetStick()
        {
            return Pad.LeftStickPosition();
        }

        // As far on the reference canvas of the scenes, whatever the size of the window.
        private static Vector2 GetMouseMove()
        {
            const float CanvasWidth = 1280;
            MouseState Mouse = MouseHelper.MouseStateCurrent;
            MouseState LastMouse = MouseHelper.MouseStateLast;
            return new Vector2(Mouse.X - LastMouse.X, Mouse.Y - LastMouse.Y) * CanvasWidth / Constants.Width;
        }

        protected virtual bool IsHeld(SceneButtonPrompt.Buttons Button)
        {
            switch (Button)
            {
                case SceneButtonPrompt.Buttons.Up:
                    return InputHelper.InputUpHold();

                case SceneButtonPrompt.Buttons.Down:
                    return InputHelper.InputDownHold();

                case SceneButtonPrompt.Buttons.Left:
                    return InputHelper.InputLeftHold();

                case SceneButtonPrompt.Buttons.Right:
                    return InputHelper.InputRightHold();

                case SceneButtonPrompt.Buttons.Cancel:
                    return InputHelper.InputCancelHold();

                case SceneButtonPrompt.Buttons.LButton:
                    return InputHelper.InputLButtonHold();

                case SceneButtonPrompt.Buttons.RButton:
                    return InputHelper.InputRButtonHold();

                default:
                    return InputHelper.InputConfirmHold();
            }
        }
    }
}
