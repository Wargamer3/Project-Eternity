namespace ProjectEternity.Core.Sounds
{
    public class SoundCueContinuousModulatorPlayback : SoundCueNodePlayback
    {
        private readonly SoundCueContinuousModulatorNode PlayedModulator;

        public SoundCueContinuousModulatorPlayback(SoundCuePlayback ActiveSound, SoundCueContinuousModulatorNode PlayedModulator)
            : base(ActiveSound, PlayedModulator)
        {
            this.PlayedModulator = PlayedModulator;
        }

        public override bool Parse(SoundCueParseState ParentState)
        {
            SoundCueParseState ModulatedState = new SoundCueParseState(ParentState);
            ModulatedState.Volume *= PlayedModulator.Volume.GetValue(ActiveSound);
            ModulatedState.Pitch *= PlayedModulator.Pitch.GetValue(ActiveSound);
            return ParseChildren(ModulatedState);
        }
    }
}
