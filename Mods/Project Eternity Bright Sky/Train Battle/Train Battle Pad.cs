using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The pad of a tick of the train's shooting game. Stick is no longer than 1, X to the right and Y down; CameraTurn is the right stick's turn.
    /// </summary>
    public class TrainBattlePad
    {
        public Vector2 Stick;
        public float CameraTurn;
        public bool IsConfirmPressed;
        public bool IsCancelPressed;
        public bool IsR1Held;

        public TrainBattlePad()
        {
            Stick = Vector2.Zero;
            CameraTurn = 0f;
            IsConfirmPressed = false;
            IsCancelPressed = false;
            IsR1Held = false;
        }

        public void SetStick(float StickX, float StickY)
        {
            Stick = new Vector2(StickX, StickY);
            if (Stick.LengthSquared() > 1f)
            {
                Stick.Normalize();
            }
        }

        public void ClearPresses()
        {
            IsConfirmPressed = false;
            IsCancelPressed = false;
        }
    }
}
