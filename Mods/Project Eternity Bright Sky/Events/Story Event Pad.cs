namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The buttons pressed since the last tick of a story event, and its stick.
    /// </summary>
    public class StoryEventPad
    {
        /// <summary>
        /// _GET_PADDOWN's bits: the directions of the pad.
        /// </summary>
        private const int UpBit = 4096;
        private const int RightBit = 8192;
        private const int DownBit = 16384;
        private const int LeftBit = 32768;

        public bool IsConfirmPressed;
        public bool IsCancelPressed;
        public bool IsSquarePressed;
        public bool IsStartPressed;
        public bool IsSelectPressed;
        public bool IsUpPressed;
        public bool IsDownPressed;
        public bool IsLeftPressed;
        public bool IsRightPressed;

        public StoryEventPad()
        {
            Clear();
        }

        public void Clear()
        {
            IsConfirmPressed = false;
            IsCancelPressed = false;
            IsSquarePressed = false;
            IsStartPressed = false;
            IsSelectPressed = false;
            IsUpPressed = false;
            IsDownPressed = false;
            IsLeftPressed = false;
            IsRightPressed = false;
        }

        public int GetDirectionBits()
        {
            int Bits = 0;
            if (IsUpPressed)
            {
                Bits |= UpBit;
            }

            if (IsRightPressed)
            {
                Bits |= RightBit;
            }

            if (IsDownPressed)
            {
                Bits |= DownBit;
            }

            if (IsLeftPressed)
            {
                Bits |= LeftBit;
            }

            return Bits;
        }

        /// <summary>
        /// _CHECK_BUTTON: 0 is the cancel button, 1 the confirm one, 2 the square and 3 the select one.
        /// </summary>
        public bool IsPressed(int Button)
        {
            switch (Button)
            {
                case 0:
                    return IsCancelPressed;

                case 1:
                    return IsConfirmPressed;

                case 2:
                    return IsSquarePressed;

                case 3:
                    return IsSelectPressed;

                default:
                    return false;
            }
        }
    }
}
