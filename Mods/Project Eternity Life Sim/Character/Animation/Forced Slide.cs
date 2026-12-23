using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A creature moved by force is at its new place at once for the rules. Its body is drawn sliding there from where it stood, fast at first.
    public sealed class ForcedSlide
    {
        // 5 feet take .36 second.
        private const float UnitsPerSecond = 135f;
        private const float ShortestSeconds = .25f;
        private const float LongestSeconds = 1f;

        private readonly Vector3 StartOffset;
        private readonly float DurationSeconds;
        private float ElapsedSeconds;

        // StartOffset: from the new place back to where the body stood, in the world.
        public ForcedSlide(Vector3 StartOffset)
        {
            this.StartOffset = StartOffset;
            DurationSeconds = MathHelper.Clamp(StartOffset.Length() / UnitsPerSecond, ShortestSeconds, LongestSeconds);
        }

        public void Advance(float Seconds)
        {
            ElapsedSeconds += Seconds;
        }

        public bool IsOver()
        {
            return ElapsedSeconds >= DurationSeconds;
        }

        // What is left of the way, from the new place.
        public Vector3 GetOffset()
        {
            float Left = MathHelper.Clamp(1f - ElapsedSeconds / DurationSeconds, 0f, 1f);
            return StartOffset * (Left * Left);
        }
    }
}
