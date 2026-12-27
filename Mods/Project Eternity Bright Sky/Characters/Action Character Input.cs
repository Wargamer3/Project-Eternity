namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The pad as an action character reads it on one tick (CPadControl's logical buttons and the left stick). The stick comes already turned
    /// by the camera's angle onto the ground, as HumanMoveIF turns it: MoveX and MoveZ are the world direction, as long as the stick is pushed (0 to 1).
    /// </summary>
    public class ActionCharacterInput
    {
        /// <summary>
        /// PAD_BTN_ACTION_CONFIRM (50): the confirm button pressed this tick. Attacks.
        /// </summary>
        public bool IsConfirmPressed;

        /// <summary>
        /// PAD_BTN_ACTION_SQUARE (51): square pressed this tick. Uses the active item.
        /// </summary>
        public bool IsSquarePressed;

        /// <summary>
        /// PAD_BTN_ACTION_CANCEL (52): the cancel button pressed this tick.
        /// </summary>
        public bool IsCancelPressed;

        /// <summary>
        /// PAD_BTN_L1_HELD_2 (53): L1 held. Aims the gun.
        /// </summary>
        public bool IsL1Held;

        /// <summary>
        /// PAD_BTN_R1_HELD_2 (54): R1 held. Guards.
        /// </summary>
        public bool IsR1Held;

        /// <summary>
        /// 55: select pressed this tick.
        /// </summary>
        public bool IsSelectPressed;

        /// <summary>
        /// PAD_BTN_ACTION_HELD (56): the confirm button held. Charges.
        /// </summary>
        public bool IsConfirmHeld;

        public float MoveX;
        public float MoveZ;

        /// <summary>
        /// GetLXf and GetLYf: the left stick as the pad gives it, -1 to 1, Y negative upward (the ridepod's wheels steer and speed with it).
        /// </summary>
        public float StickX;
        public float StickY;

        public ActionCharacterInput()
        {
            Clear();
        }

        /// <summary>
        /// Nothing pressed, the stick at rest.
        /// </summary>
        public void Clear()
        {
            IsConfirmPressed = false;
            IsSquarePressed = false;
            IsCancelPressed = false;
            IsL1Held = false;
            IsR1Held = false;
            IsSelectPressed = false;
            IsConfirmHeld = false;
            MoveX = 0f;
            MoveZ = 0f;
            StickX = 0f;
            StickY = 0f;
        }

        /// <summary>
        /// CPadControl::Btn for the logical buttons an action script reads with _GET_BTN; 0 for the others.
        /// </summary>
        public int GetButton(int Button)
        {
            bool IsOn = false;

            switch (Button)
            {
                case 50:
                    IsOn = IsConfirmPressed;
                    break;

                case 51:
                    IsOn = IsSquarePressed;
                    break;

                case 52:
                    IsOn = IsCancelPressed;
                    break;

                case 53:
                    IsOn = IsL1Held;
                    break;

                case 54:
                    IsOn = IsR1Held;
                    break;

                case 55:
                    IsOn = IsSelectPressed;
                    break;

                case 56:
                    IsOn = IsConfirmHeld;
                    break;
            }

            if (IsOn)
            {
                return 1;
            }

            return 0;
        }
    }
}
