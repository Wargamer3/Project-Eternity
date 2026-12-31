using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the pad of a player asks of a wheel of choices this frame (ChoiceWheel). Nothing without a pad.
    public sealed class WheelInput
    {
        public bool IsHeld;
        // Where the stick points, X to the right and Y up, each from -1 to 1.
        public Vector2 Aim;
        public bool Cancels;
        // The directional pad, for what stands beside the wheel.
        public bool PressesLeft;
        public bool PressesDown;
        public bool PressesRight;
    }
}
