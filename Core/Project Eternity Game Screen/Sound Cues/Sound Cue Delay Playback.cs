namespace ProjectEternity.Core.Sounds
{
    /// <summary>
    /// Waits the drawn time from its start, counted in the sound's play time, which stops while the sounds are paused, and keeps the sound alive meanwhile.
    /// A loop above it starts the files under it over itself rather than looping them seamlessly.
    /// </summary>
    public class SoundCueDelayPlayback : SoundCueNodePlayback
    {
        private readonly SoundCueDelayNode PlayedDelay;
        private bool IsStarted;
        private float EndTime;

        public SoundCueDelayPlayback(SoundCuePlayback ActiveSound, SoundCueDelayNode PlayedDelay)
            : base(ActiveSound, PlayedDelay)
        {
            this.PlayedDelay = PlayedDelay;
            IsStarted = false;
        }

        public override bool Parse(SoundCueParseState ParentState)
        {
            if (!IsStarted)
            {
                EndTime = ActiveSound.PlaybackTime + PlayedDelay.Duration.GetValue(ActiveSound);
                IsStarted = true;
            }

            if (ActiveSound.PlaybackTime < EndTime)
            {
                return true;
            }

            SoundCueParseState DelayedState = new SoundCueParseState(ParentState);
            DelayedState.IsSeamlessLooping = false;
            return ParseChildren(DelayedState);
        }

        public override void Reset()
        {
            IsStarted = false;
            base.Reset();
        }
    }
}
