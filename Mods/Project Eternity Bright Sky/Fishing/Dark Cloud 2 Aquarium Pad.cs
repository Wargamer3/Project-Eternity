namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The pad for one frame of the aquarium: the cross, the buttons and the two sticks.
    /// </summary>
    public class DarkCloud2AquariumPad
    {
        public bool IsUpPressed;
        public bool IsDownPressed;
        public bool IsLeftPressed;
        public bool IsRightPressed;
        public bool IsConfirmPressed;
        public bool IsCancelPressed;

        /// <summary>
        /// Opens the commands (Triangle).
        /// </summary>
        public bool IsMenuPressed;

        /// <summary>
        /// The left stick: X right, Y toward the player.
        /// </summary>
        public float StickX;
        public float StickY;

        /// <summary>
        /// The right stick.
        /// </summary>
        public float LookX;
        public float LookY;

        public DarkCloud2AquariumPad()
        {
            StickX = 0f;
            StickY = 0f;
            LookX = 0f;
            LookY = 0f;
            ClearPresses();
        }

        public void ClearPresses()
        {
            IsUpPressed = false;
            IsDownPressed = false;
            IsLeftPressed = false;
            IsRightPressed = false;
            IsConfirmPressed = false;
            IsCancelPressed = false;
            IsMenuPressed = false;
        }

        public bool IsAnyPressed()
        {
            return IsUpPressed || IsDownPressed || IsLeftPressed || IsRightPressed || IsConfirmPressed || IsCancelPressed || IsMenuPressed;
        }
    }
}
