namespace ProjectEternity.Core.Sounds
{
    public class SoundCueModulatorPlayback : SoundCueNodePlayback
    {
        private readonly SoundCueModulatorNode PlayedModulator;
        private bool IsStarted;
        private float UsedVolume;
        private float UsedPitch;

        public SoundCueModulatorPlayback(SoundCuePlayback ActiveSound, SoundCueModulatorNode PlayedModulator)
            : base(ActiveSound, PlayedModulator)
        {
            this.PlayedModulator = PlayedModulator;
            IsStarted = false;
        }

        public override bool Parse(SoundCueParseState ParentState)
        {
            if (!IsStarted)
            {
                UsedVolume = PlayedModulator.Volume.GetValue(ActiveSound);
                UsedPitch = PlayedModulator.Pitch.GetValue(ActiveSound);
                IsStarted = true;
            }

            SoundCueParseState ModulatedState = new SoundCueParseState(ParentState);
            ModulatedState.Volume *= UsedVolume;
            ModulatedState.Pitch *= UsedPitch;
            return ParseChildren(ModulatedState);
        }

        public override void Reset()
        {
            IsStarted = false;
            base.Reset();
        }
    }
}
