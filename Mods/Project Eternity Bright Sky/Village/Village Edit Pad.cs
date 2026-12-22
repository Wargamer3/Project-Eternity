namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What the player does on one tick of the village's building.
    /// </summary>
    public class VillageEditPad
    {
        /// <summary>
        /// The left stick, down and right positive, and whether it stands for the directional buttons, which move by one unit.
        /// </summary>
        public float StickX;
        public float StickY;
        public bool IsStep;
        public float CameraTurn;
        public float CameraPull;

        /// <summary>
        /// The buttons pressed since the last tick.
        /// </summary>
        public bool IsConfirmPressed;
        public bool IsCancelPressed;
        public bool IsSquarePressed;
        public bool IsTurnUpPressed;
        public bool IsTurnDownPressed;

        public VillageEditPad()
        {
            Clear();
        }

        /// <summary>
        /// The presses are used up.
        /// </summary>
        public void Clear()
        {
            StickX = 0f;
            StickY = 0f;
            IsStep = false;
            CameraTurn = 0f;
            CameraPull = 0f;
            IsConfirmPressed = false;
            IsCancelPressed = false;
            IsSquarePressed = false;
            IsTurnUpPressed = false;
            IsTurnDownPressed = false;
        }
    }
}
