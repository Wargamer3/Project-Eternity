using System;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SpellVisualPlayback
    {
        private readonly double Duration;
        private readonly double SoundTime;
        private bool SoundStarted;

        public bool VisualStarted;
        public bool PlaySound;
        public bool IsComplete;
        public double Seconds;

        public SpellVisualPlayback(double Duration, double SoundTime)
        {
            this.Duration = Duration;
            this.SoundTime = SoundTime;
        }

        public void Update(double ElapsedSeconds, bool AnnouncementPlaying)
        {
            PlaySound = false;
            if (IsComplete)
            {
                return;
            }
            if (!VisualStarted)
            {
                if (AnnouncementPlaying)
                {
                    return;
                }
                VisualStarted = true;
            }
            else
            {
                Seconds = Math.Min(Seconds + ElapsedSeconds, Duration);
            }

            if (!SoundStarted && Seconds >= SoundTime)
            {
                SoundStarted = true;
                PlaySound = true;
            }
            IsComplete = Seconds >= Duration;
        }
    }
}
