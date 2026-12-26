using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class LobbyNumberInput
    {
        private const int LargeStepMultiplier = 10;
        private const int WheelValuePerNotch = 120;

        public bool IsOpen;
        public int Value;
        private int StartingValue;
        private int MinValue;
        private int MaxValue;
        private int SmallStep;
        private int UnusedWheelValue;

        public void Open(int StartingValue, int MinValue, int MaxValue, int SmallStep)
        {
            this.StartingValue = StartingValue;
            this.MinValue = MinValue;
            this.MaxValue = MaxValue;
            this.SmallStep = SmallStep;
            Value = StartingValue;
            UnusedWheelValue = 0;
            IsOpen = true;
        }

        public void Update()
        {
            // The stick of a controller sends less than a notch per frame.
            UnusedWheelValue += MouseHelper.InputMouseWheelValue();
            int WheelNotchCount = UnusedWheelValue / WheelValuePerNotch;
            UnusedWheelValue -= WheelNotchCount * WheelValuePerNotch;
            int Step = WheelNotchCount * SmallStep;
            if (InputHelper.InputConfirmPressed())
            {
                IsOpen = false;
            }
            else if (InputHelper.InputCancelPressed())
            {
                Value = StartingValue;
                IsOpen = false;
            }
            else if (InputHelper.InputUpPressed())
            {
                Step = SmallStep;
            }
            else if (InputHelper.InputDownPressed())
            {
                Step = -SmallStep;
            }
            else if (InputHelper.InputRightPressed())
            {
                Step = SmallStep * LargeStepMultiplier;
            }
            else if (InputHelper.InputLeftPressed())
            {
                Step = -SmallStep * LargeStepMultiplier;
            }

            if (Step != 0)
            {
                Value = MathHelper.Clamp(Value + Step, MinValue, MaxValue);
            }
        }

        public string GetHelpText()
        {
            return "Up/Down: " + SmallStep + ", Left/Right: " + SmallStep * LargeStepMultiplier;
        }
    }
}
