using System;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// Tells a scene which buttons of the game the player presses. Keeping one down only counts once: a scene can ask for several presses.
    /// It reads the keyboard and the mouse; a game with other controls overrides how a button is read.
    /// </summary>
    public class SceneButtonReader
    {
        private static readonly SceneButtonPrompt.Buttons[] ArrayButton = (SceneButtonPrompt.Buttons[])Enum.GetValues(typeof(SceneButtonPrompt.Buttons));
        private readonly bool[] ArrayHeld;

        public SceneButtonReader()
        {
            // Those down before the first reading have to be released first.
            ArrayHeld = new bool[ArrayButton.Length];
            Array.Fill(ArrayHeld, true);
        }

        /// <summary>
        /// Gives the scene the buttons pressed since the last call. Called once for each frame of the game, even while the scene asks for none.
        /// </summary>
        public void Read(CinematicPlayback Playback)
        {
            for (int B = 0; B < ArrayButton.Length; B++)
            {
                bool IsDown = IsHeld(ArrayButton[B]);
                if (IsDown && !ArrayHeld[B])
                {
                    Playback.PressButton(ArrayButton[B]);
                }

                ArrayHeld[B] = IsDown;
            }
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
