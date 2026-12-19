namespace ProjectEternity.Core.Sounds
{
    /// <summary>
    /// Plays every child at its input volume. A loop above it starts the files under it over itself rather than looping them seamlessly.
    /// </summary>
    public class SoundCueMixerPlayback : SoundCueNodePlayback
    {
        private readonly SoundCueMixerNode PlayedMixer;

        public SoundCueMixerPlayback(SoundCuePlayback ActiveSound, SoundCueMixerNode PlayedMixer)
            : base(ActiveSound, PlayedMixer)
        {
            this.PlayedMixer = PlayedMixer;
        }

        public override bool Parse(SoundCueParseState ParentState)
        {
            bool IsActive = false;
            for (int C = 0; C < ListChildPlayback.Count; ++C)
            {
                SoundCueParseState ChildState = new SoundCueParseState(ParentState);
                ChildState.Volume *= PlayedMixer.GetInputVolume(C);
                ChildState.IsSeamlessLooping = false;
                if (ParseChild(C, ChildState))
                {
                    IsActive = true;
                }
            }

            return IsActive;
        }
    }
}
