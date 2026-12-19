namespace ProjectEternity.Core.Sounds
{
    /// <summary>
    /// Picks a child as it starts and plays only that one. A loop above it starts the files under it over itself rather than looping them seamlessly.
    /// </summary>
    public class SoundCueRandomPlayback : SoundCueNodePlayback
    {
        private readonly SoundCueRandomNode PlayedRandom;
        private bool IsStarted;
        private int PickedChildIndex;

        public SoundCueRandomPlayback(SoundCuePlayback ActiveSound, SoundCueRandomNode PlayedRandom)
            : base(ActiveSound, PlayedRandom)
        {
            this.PlayedRandom = PlayedRandom;
            IsStarted = false;
        }

        public override bool Parse(SoundCueParseState ParentState)
        {
            if (!IsStarted)
            {
                PickedChildIndex = PlayedRandom.PickChild(ActiveSound.GetRandomShare());
                IsStarted = true;
            }

            PlayedRandom.RestartHistoryWhenSpent(PickedChildIndex);
            SoundCueParseState PickedState = new SoundCueParseState(ParentState);
            PickedState.IsSeamlessLooping = false;
            return ParseChild(PickedChildIndex, PickedState);
        }

        public override void Reset()
        {
            IsStarted = false;
            base.Reset();
        }

        public override int GetWaveCount()
        {
            if (!IsStarted)
            {
                return 0;
            }

            return GetChildWaveCount(PickedChildIndex);
        }
    }
}
