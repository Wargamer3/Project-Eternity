using Microsoft.Xna.Framework.Input;
using System;

namespace ProjectEternity.Core.ControlHelper
{
    public class KeyboardHelper
    {
        private enum InputStatus { FirstPress = 1, SecondPress = 50, ThirdPress = 80, FourthPress = 110, LastPress = 140 };

        public static KeyboardState PlayerState;
        public static KeyboardState PlayerStateLast;

        public static Keys[] MoveLeft;
        public static Keys[] MoveRight;
        public static Keys[] MoveUp;
        public static Keys[] MoveDown;
        public static Keys[] ConfirmChoice;
        public static Keys[] CancelChoice;
        public static Keys[] Command1;
        public static Keys[] Command2;
        public static Keys[] LButton;
        public static Keys[] RButton;
        public static Keys[] Skip;

        internal static int InputLeftStatus = 0;
        internal static int InputRightStatus = 0;
        internal static int InputUpStatus = 0;
        internal static int InputDownStatus = 0;
        internal static int InputConfirmStatus = 0;
        internal static int InputCancelStatus = 0;
        internal static int InputCommand1Status = 0;
        internal static int InputCommand2Status = 0;
        internal static int InputLButtonStatus = 0;
        internal static int InputRButtonStatus = 0;
        internal static int InputSkipStatus = 0;

        static KeyboardHelper()
        {
            MoveLeft = new Keys[] { Keys.Left };
            MoveRight = new Keys[] { Keys.Right };
            MoveUp = new Keys[] { Keys.Up };
            MoveDown = new Keys[] { Keys.Down };
            ConfirmChoice = new Keys[] { Keys.X };
            CancelChoice = new Keys[] { Keys.Z };
            Command1 = new Keys[] { Keys.A };
            Command2 = new Keys[] { Keys.S };
            LButton = new Keys[] { Keys.D };
            RButton = new Keys[] { Keys.C };
            Skip = new Keys[] { Keys.Escape, Keys.Enter };
        }


        internal static bool InputPressed(int StatusValue)
        {
            if (StatusValue == 0)
            {
                return false;
            }
            else if (StatusValue == (int)InputStatus.FirstPress)
            {
                return true;
            }
            else if (StatusValue <= (int)InputStatus.SecondPress)
            {
                if (StatusValue % 50 == 0)
                {
                    return true;
                }
            }
            else if (StatusValue <= (int)InputStatus.ThirdPress)
            {
                if (StatusValue % 10 == 0)
                {
                    return true;
                }
            }
            else if (StatusValue <= (int)InputStatus.FourthPress)
            {
                if (StatusValue % 5 == 0)
                {
                    return true;
                }
            }
            else if (StatusValue <= (int)InputStatus.LastPress)
            {
                if (StatusValue % 2 == 0)
                {
                    return true;
                }
            }
            else
            {
                return true;
            }

            return false;
        }

        public static void UpdateKeyboardStatus()
        {
            bool KeyPressed;

        #region Left
            KeyPressed = false;

            for (int K = 0; K < MoveLeft.Length; K++)
            {
                if (PlayerState.IsKeyDown(MoveLeft[K]))
                {
                    KeyPressed = true;
                }
            }


            if (KeyPressed)
            {
                InputLeftStatus++;
            }
            else
            {
                InputLeftStatus = 0;
            }


        #endregion
        #region Right
            KeyPressed = false;

            for (int K = 0; K < MoveRight.Length; K++)
            {
                if (PlayerState.IsKeyDown(MoveRight[K]))
                {
                    KeyPressed = true;
                }
            }


            if (KeyPressed)
            {
                InputRightStatus++;
            }
            else
            {
                InputRightStatus = 0;
            }


        #endregion
        #region Up
            KeyPressed = false;

            for (int K = 0; K < MoveUp.Length; K++)
            {
                if (PlayerState.IsKeyDown(MoveUp[K]))
                {
                    KeyPressed = true;
                }
            }


            if (KeyPressed)
            {
                InputUpStatus++;
            }
            else
            {
                InputUpStatus = 0;
            }


        #endregion
        #region Down
            KeyPressed = false;

            for (int K = 0; K < MoveDown.Length; K++)
            {
                if (PlayerState.IsKeyDown(MoveDown[K]))
                {
                    KeyPressed = true;
                }
            }


            if (KeyPressed)
            {
                InputDownStatus++;
            }
            else
            {
                InputDownStatus = 0;
            }


        #endregion
        #region Confirm
            KeyPressed = false;

            for (int K = 0; K < ConfirmChoice.Length; K++)
            {
                if (PlayerState.IsKeyDown(ConfirmChoice[K]))
                {
                    KeyPressed = true;
                }
            }


            if (KeyPressed)
            {
                InputConfirmStatus++;
            }
            else
            {
                InputConfirmStatus = 0;
            }


        #endregion
        #region Cancel
            KeyPressed = false;

            for (int K = 0; K < CancelChoice.Length; K++)
            {
                if (PlayerState.IsKeyDown(CancelChoice[K]))
                {
                    KeyPressed = true;
                }
            }


            if (KeyPressed)
            {
                InputCancelStatus++;
            }
            else
            {
                InputCancelStatus = 0;
            }


        #endregion
        #region Command 1
            KeyPressed = false;

            for (int K = 0; K < Command1.Length; K++)
            {
                if (PlayerState.IsKeyDown(Command1[K]))
                {
                    KeyPressed = true;
                }
            }


            if (KeyPressed)
            {
                InputCommand1Status++;
            }
            else
            {
                InputCommand1Status = 0;
            }


        #endregion
        #region Command 2
            KeyPressed = false;

            for (int K = 0; K < Command2.Length; K++)
            {
                if (PlayerState.IsKeyDown(Command2[K]))
                {
                    KeyPressed = true;
                }
            }


            if (KeyPressed)
            {
                InputCommand2Status++;
            }
            else
            {
                InputCommand2Status = 0;
            }


        #endregion
        #region L Button
            KeyPressed = false;

            for (int K = 0; K < LButton.Length; K++)
            {
                if (PlayerState.IsKeyDown(LButton[K]))
                {
                    KeyPressed = true;
                }
            }


            if (KeyPressed)
            {
                InputLButtonStatus++;
            }
            else
            {
                InputLButtonStatus = 0;
            }


        #endregion
        #region R Button
            KeyPressed = false;

            for (int K = 0; K < RButton.Length; K++)
            {
                if (PlayerState.IsKeyDown(RButton[K]))
                {
                    KeyPressed = true;
                }
            }


            if (KeyPressed)
            {
                InputRButtonStatus++;
            }
            else
            {
                InputRButtonStatus = 0;
            }


        #endregion
        #region Skip
            KeyPressed = false;

            for (int K = 0; K < Skip.Length; K++)
            {
                if (PlayerState.IsKeyDown(Skip[K]))
                {
                    KeyPressed = true;
                }
            }


            if (KeyPressed)
            {
                InputSkipStatus++;
            }
            else
            {
                InputSkipStatus = 0;
            }


        #endregion
            KeyboardHelper.PlayerState = Keyboard.GetState();
        }

        /// <summary>
        /// Determine if a key is pressed.
        /// </summary>
        /// <param name="K">The key to use for the test.</param>
        /// <returns>True if the key was found; else, false.</returns>
        public static bool KeyPressed(Keys K)
        {//If the key is currently pressed and was not already pressed before
            return PlayerState.IsKeyDown(K) && PlayerStateLast.IsKeyUp(K);
        }

        /// <summary>
        /// Determine if a key is released.
        /// </summary>
        /// <param name="K">The key to use for the test.</param>
        /// <returns>True if the key was found; else, false.</returns>
        public static bool KeyReleased(Keys K)
        {//If the key is currently pressed and was not already pressed before
            return PlayerStateLast.IsKeyDown(K) && PlayerState.IsKeyUp(K);
        }

        public static Keys[] KeyPressed()
        {
            return Keyboard.GetState().GetPressedKeys();
        }

        /// <summary>
        /// Determine if a key is holden.
        /// </summary>
        /// <param name="K">The key to use for the test.</param>
        /// <returns>True if the key was found; else, false.</returns>
        public static bool KeyHold(Keys K)
        {
            return PlayerState.IsKeyDown(K);
        }

        /// <summary>
        /// Uses up the presses of this frame. A key still held afterwards counts as held, not as a new press, so the screen opened by the press does not receive it again.
        /// </summary>
        internal static void ResetState()
        {
            PlayerStateLast = PlayerState;
            InputLeftStatus = GetUsedStatus(InputLeftStatus);
            InputRightStatus = GetUsedStatus(InputRightStatus);
            InputUpStatus = GetUsedStatus(InputUpStatus);
            InputDownStatus = GetUsedStatus(InputDownStatus);
            InputConfirmStatus = GetUsedStatus(InputConfirmStatus);
            InputCancelStatus = GetUsedStatus(InputCancelStatus);
            InputCommand1Status = GetUsedStatus(InputCommand1Status);
            InputCommand2Status = GetUsedStatus(InputCommand2Status);
            InputLButtonStatus = GetUsedStatus(InputLButtonStatus);
            InputRButtonStatus = GetUsedStatus(InputRButtonStatus);
            InputSkipStatus = GetUsedStatus(InputSkipStatus);
        }

        /// <summary>
        /// A status that reads as pressed this frame moves one frame further into the hold, where it no longer reads as pressed.
        /// </summary>
        private static int GetUsedStatus(int StatusValue)
        {
            if (InputPressed(StatusValue))
            {
                return StatusValue + 1;
            }

            return StatusValue;
        }

        public static bool InputLeftPressed()
        {
            return InputPressed(InputLeftStatus);
        }

        public static bool InputRightPressed()
        {
            return InputPressed(InputRightStatus);
        }

        public static bool InputUpPressed()
        {
            return InputPressed(InputUpStatus);
        }

        public static bool InputDownPressed()
        {
            return InputPressed(InputDownStatus);
        }

        public static bool InputConfirmPressed()
        {
            return InputPressed(InputConfirmStatus);
        }

        public static bool InputCancelPressed()
        {
            return InputPressed(InputCancelStatus);
        }

        public static bool InputConfirmHold()
        {
            return InputConfirmStatus > 0;
        }

        public static bool InputCancelHold()
        {
            return InputCancelStatus > 0;
        }

        public static bool InputCommand1Pressed()
        {
            return InputPressed(InputCommand1Status);
        }

        public static bool InputCommand2Pressed()
        {
            return InputPressed(InputCommand2Status);
        }

        public static bool InputSkipPressed()
        {
            return InputPressed(InputSkipStatus);
        }
    }
}
