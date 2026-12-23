using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class LobbyNumberInput
    {
        private const int LargeStepMultiplier = 10;

        public bool IsOpen;
        public int Value;
        private int StartingValue;
        private int MinValue;
        private int MaxValue;
        private int SmallStep;

        public void Open(int StartingValue, int MinValue, int MaxValue, int SmallStep)
        {
            this.StartingValue = StartingValue;
            this.MinValue = MinValue;
            this.MaxValue = MaxValue;
            this.SmallStep = SmallStep;
            Value = StartingValue;
            IsOpen = true;
        }

        public void Update()
        {
            int Step = Math.Sign(MouseHelper.InputMouseWheelValue()) * SmallStep;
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
