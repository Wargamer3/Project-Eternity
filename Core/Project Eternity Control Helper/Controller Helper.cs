using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace ProjectEternity.Core.ControlHelper
{
    public class ControllerHelper
    {
        private GamePadState LasGamePadState;
        private GamePadState CurrentGamePadState;
        private PlayerIndex ControllerIndex;

        public ControllerHelper(PlayerIndex ControllerIndex)
        {
            LasGamePadState = new GamePadState();
            CurrentGamePadState = new GamePadState();
            this.ControllerIndex = ControllerIndex;
        }

        public void Update()
        {
            // store off the last state before reading the new one:
            LasGamePadState = CurrentGamePadState;
            CurrentGamePadState = GamePad.GetState(ControllerIndex);
        }

        public bool IsButtonPressed(Buttons ButtonToCheck)
        {
            return CurrentGamePadState.IsButtonDown(ButtonToCheck) && LasGamePadState.IsButtonUp(ButtonToCheck);
        }

        public bool IsButtonReleased(Buttons ButtonToCheck)
        {
            return CurrentGamePadState.IsButtonUp(ButtonToCheck) && LasGamePadState.IsButtonDown(ButtonToCheck);
        }

        public bool IsButtonDown(Buttons ButtonToCheck)
        {
            return CurrentGamePadState.IsButtonDown(ButtonToCheck);
        }

        public bool IsConnected
        {
            get
            {
                return CurrentGamePadState.IsConnected;
            }
        }

        public Vector2 LeftStickPosition()
        {
            return CurrentGamePadState.ThumbSticks.Left;
        }

        public Vector2 RightStickPosition()
        {
            return CurrentGamePadState.ThumbSticks.Right;
        }

        public float LeftTriggerPosition()
        {
            return CurrentGamePadState.Triggers.Left;
        }

        public float RightTriggerPosition()
        {
            return CurrentGamePadState.Triggers.Right;
        }
    }
}
