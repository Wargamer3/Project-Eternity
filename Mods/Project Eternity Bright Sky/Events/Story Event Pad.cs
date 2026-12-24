using Microsoft.Xna.Framework;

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

        /// <summary>
        /// The keys push the stick further each tick they are held, so that a short press aims finely.
        /// </summary>
        private const float StickPush = 0.1f;

        /// <summary>
        /// The left stick (_GET_APAD), 1 to the right and down.
        /// </summary>
        public float StickX;
        public float StickY;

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
            StickX = 0f;
            StickY = 0f;
            Clear();
        }

        /// <summary>
        /// The buttons are read; the stick stays where the keys push it.
        /// </summary>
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

        /// <summary>
        /// Once a tick, the way the keys held push the stick: -1, 0 or 1 each way.
        /// </summary>
        public void PushStick(float WayX, float WayY)
        {
            StickX = GetPushed(StickX, WayX);
            StickY = GetPushed(StickY, WayY);
        }

        private static float GetPushed(float Stick, float Way)
        {
            if (Way == 0f)
            {
                return 0f;
            }

            if (Stick * Way < 0f)
            {
                return Way * StickPush;
            }

            return MathHelper.Clamp(Stick + Way * StickPush, -1f, 1f);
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
