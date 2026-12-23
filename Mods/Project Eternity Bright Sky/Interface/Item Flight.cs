using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// An item on its way from the board to a quick-use slot after Triangle (CMenuIconAutoGet). The pack holds it in the slot already; the page shows it there once it
    /// arrives.
    /// </summary>
    public class ItemFlight
    {
        public const int FirstTargetX = 0x5C;
        public const int TargetStep = 64;
        public const float TargetY = 105f;
        private const float Ease = 4f;
        private const float ArrivalDistance = 4f;

        public readonly Item Definition;
        public readonly int Slot;
        public Vector2 Position;

        public ItemFlight(Item Definition, int Slot, Vector2 Position)
        {
            this.Definition = Definition;
            this.Slot = Slot;
            this.Position = Position;
        }

        /// <summary>
        /// A quarter of the way left each tick; returns true when it arrives.
        /// </summary>
        public bool Step()
        {
            float TargetX = FirstTargetX + TargetStep * Slot;
            Position.X += (TargetX - Position.X) / Ease;
            Position.Y += (TargetY - Position.Y) / Ease;
            return Position.X - TargetX < ArrivalDistance;
        }
    }
}
