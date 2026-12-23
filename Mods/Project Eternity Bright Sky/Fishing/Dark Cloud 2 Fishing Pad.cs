namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The pad for one tick of the fishing (CPadControl's PAD_BTN_FISH buttons).
    /// </summary>
    public class DarkCloud2FishingPad
    {
        /// <summary>
        /// Casts, hooks and closes; held, it reels in, and the other button reels faster.
        /// </summary>
        public bool IsActionPressed;
        public bool IsReelHeld;
        public bool IsFastReelHeld;
        public bool IsCancelPressed;

        /// <summary>
        /// Looks at the float from close or goes back (R2).
        /// </summary>
        public bool IsZoomPressed;

        /// <summary>
        /// The left stick: X right, Y toward the player.
        /// </summary>
        public float StickX;
        public float StickY;

        /// <summary>
        /// The stick turned onto the ground by the camera, and the turn asked of the camera.
        /// </summary>
        public float MoveX;
        public float MoveZ;
        public float CameraTurn;

        public DarkCloud2FishingPad()
        {
            IsActionPressed = false;
            IsReelHeld = false;
            IsFastReelHeld = false;
            IsCancelPressed = false;
            IsZoomPressed = false;
            StickX = 0f;
            StickY = 0f;
            MoveX = 0f;
            MoveZ = 0f;
            CameraTurn = 0f;
        }
    }
}
