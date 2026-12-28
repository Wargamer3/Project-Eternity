using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// What the player does with the controls of a game on one of its frames, for the scene that asks for something.
    /// </summary>
    public sealed class ScenePromptInput
    {
        public readonly HashSet<SceneButtonPrompt.Buttons> SetHeldButton;
        // Those that weren't held on the frame before.
        public readonly HashSet<SceneButtonPrompt.Buttons> SetPressedButton;
        // Where the stick points, one long at most: X to the right, Y down. The buttons of the four directions point like a stick when it rests.
        public Vector2 Stick;
        // How far the mouse went since the frame before, on the reference canvas of the scenes.
        public Vector2 MouseMove;

        public ScenePromptInput()
        {
            SetHeldButton = new HashSet<SceneButtonPrompt.Buttons>();
            SetPressedButton = new HashSet<SceneButtonPrompt.Buttons>();
        }

        public Vector2 GetDirection()
        {
            if (Stick.Length() > ScenePromptProgress.RestingStick)
            {
                return Stick;
            }

            Vector2 Direction = Vector2.Zero;
            AddDirection(ref Direction, SceneButtonPrompt.Buttons.Up, -Vector2.UnitY);
            AddDirection(ref Direction, SceneButtonPrompt.Buttons.Down, Vector2.UnitY);
            AddDirection(ref Direction, SceneButtonPrompt.Buttons.Left, -Vector2.UnitX);
            AddDirection(ref Direction, SceneButtonPrompt.Buttons.Right, Vector2.UnitX);
            if (Direction != Vector2.Zero)
            {
                Direction.Normalize();
            }

            return Direction;
        }

        private void AddDirection(ref Vector2 Direction, SceneButtonPrompt.Buttons Button, Vector2 ButtonDirection)
        {
            if (SetHeldButton.Contains(Button))
            {
                Direction += ButtonDirection;
            }
        }
    }
}
