namespace ProjectEternity.Core.Sounds
{
    /// <summary>
    /// A loop as Fatal Inertia's SoundNodeLooping plays it. As it starts, it truncates the count LoopCount draws. While it loops forever or has loops left,
    /// it is the loop its sound files tell when they end; once every file under it ended, it spends a loop and starts its children over, which draw again.
    /// A count of 3 plays the children four times. A loop that never ends plays the files right under it, without a Random, Mixer or Delay node between,
    /// as seamless loops.
    /// </summary>
    public class SoundCueLoopingPlayback : SoundCueNodePlayback
    {
        private readonly SoundCueLoopingNode PlayedLooping;
        private bool IsStarted;
        private int RemainingLoopCount;
        private int FinishedWaveCount;

        public SoundCueLoopingPlayback(SoundCuePlayback ActiveSound, SoundCueLoopingNode PlayedLooping)
            : base(ActiveSound, PlayedLooping)
        {
            this.PlayedLooping = PlayedLooping;
            IsStarted = false;
        }

        public override bool Parse(SoundCueParseState ParentState)
        {
            if (!IsStarted)
            {
                RemainingLoopCount = (int)PlayedLooping.LoopCount.GetValue(ActiveSound);
                FinishedWaveCount = 0;
                IsStarted = true;
            }

            SoundCueParseState LoopingState = new SoundCueParseState(ParentState);
            if (IsLooping())
            {
                LoopingState.LoopPlayback = this;
                LoopingState.IsSeamlessLooping = PlayedLooping.IsLoopingIndefinitely;
            }

            return ParseChildren(LoopingState);
        }

        public override void Reset()
        {
            IsStarted = false;
            base.Reset();
        }

        /// <summary>
        /// A sound file under the loop ended: once all of them ended, the loop spends a loop and starts its children over.
        /// </summary>
        public void NotifyWaveFinished()
        {
            if (!IsLooping())
            {
                return;
            }

            ++FinishedWaveCount;
            if (FinishedWaveCount < GetWaveCount())
            {
                return;
            }

            FinishedWaveCount = 0;
            --RemainingLoopCount;
            ResetChildren();
        }

        private bool IsLooping()
        {
            return PlayedLooping.IsLoopingIndefinitely || RemainingLoopCount > 0;
        }
    }
}
