using System;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// After a tumble or a stall, a ship with a stutter time cuts its hover and thrust in and out, from the native stutter.
    /// Each cut or restart lasts a random time up to half the stutter time left, plus MinimumToggleTime.
    /// </summary>
    public class ShipStutter
    {
        private const float MinimumToggleTime = 0.05f;

        private readonly Random RandomToggleTime;
        private float TimeLeft;
        private float ToggleTimeLeft;
        /// <summary>
        /// 1 while the hover and thrust run, 0 while they are cut.
        /// </summary>
        public float Multiplier { get; private set; }

        public ShipStutter()
        {
            RandomToggleTime = new Random();
            TimeLeft = 0f;
            ToggleTimeLeft = 0f;
            Multiplier = 1f;
        }

        public void Start(float Duration)
        {
            TimeLeft = Duration;
        }

        public void Stop()
        {
            TimeLeft = 0f;
        }

        public void Update(float DeltaTime)
        {
            if (TimeLeft <= 0f)
            {
                Multiplier = 1f;
                return;
            }

            TimeLeft -= DeltaTime;
            ToggleTimeLeft -= DeltaTime;
            if (ToggleTimeLeft <= 0f)
            {
                ToggleTimeLeft = RandomToggleTime.NextSingle() * TimeLeft * 0.5f + MinimumToggleTime;
                Multiplier = 1f - Multiplier;
            }

            if (TimeLeft <= 0f)
            {
                Multiplier = 1f;
            }
        }
    }
}
