using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A short burst straight ahead, on the ground or in the air. The physics holds the character at the dash speed and at
    // its height until the dash ends.
    public sealed class DashMotion
    {
        public bool Active { get; private set; }
        // The direction on the map, X and Y, of unit length.
        public Vector2 Direction { get; private set; }
        public float UnitsPerSecond { get; private set; }
        public float RemainingSeconds { get; private set; }

        public void Begin(Vector2 Direction, float UnitsPerSecond, float Seconds)
        {
            Active = true;
            this.Direction = Vector2.Normalize(Direction);
            this.UnitsPerSecond = UnitsPerSecond;
            RemainingSeconds = Seconds;
        }

        public void Advance(float Seconds)
        {
            RemainingSeconds -= Seconds;
            if (RemainingSeconds <= 0f)
            {
                Reset();
            }
        }

        public void Reset()
        {
            Active = false;
            RemainingSeconds = 0f;
        }
    }
}
