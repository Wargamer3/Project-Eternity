using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The mark that blinks where a hit reached Toan (CHitPointMark, the game's MyHitPointMark): it lasts 16 ticks and turns its blink over every
    /// fourth one, so it shows for four ticks, hides for four, and so on. A blow leaves none.
    /// </summary>
    public class DungeonHitPointMark
    {
        public const int MarkTicks = 16;
        public const float Size = 5f;

        private const int BlinkTicks = 4;

        public Vector3 Position;
        public bool IsOn;
        public bool IsBlinkShown;
        public int TicksLeft;

        public bool IsShown
        {
            get
            {
                return IsOn && IsBlinkShown;
            }
        }

        public DungeonHitPointMark()
        {
            Position = Vector3.Zero;
            IsOn = false;
            IsBlinkShown = false;
            TicksLeft = 0;
        }

        public void Set(Vector3 Position)
        {
            this.Position = Position;
            IsOn = true;
            IsBlinkShown = false;
            TicksLeft = MarkTicks;
        }

        public void Update()
        {
            if (!IsOn)
            {
                return;
            }

            if (TicksLeft % BlinkTicks == 0)
            {
                IsBlinkShown = !IsBlinkShown;
            }

            if (TicksLeft == 0)
            {
                IsOn = false;
                return;
            }

            --TicksLeft;
        }
    }
}
