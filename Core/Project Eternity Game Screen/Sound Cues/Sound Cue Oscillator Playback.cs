using System;

namespace ProjectEternity.Core.Sounds
{
    public class SoundCueOscillatorPlayback : SoundCueNodePlayback
    {
        private readonly SoundCueOscillatorNode PlayedOscillator;
        private bool IsStarted;
        private float UsedAmplitude;
        private float UsedFrequency;
        private float UsedOffset;
        private float UsedCenter;

        public SoundCueOscillatorPlayback(SoundCuePlayback ActiveSound, SoundCueOscillatorNode PlayedOscillator)
            : base(ActiveSound, PlayedOscillator)
        {
            this.PlayedOscillator = PlayedOscillator;
            IsStarted = false;
        }

        public override bool Parse(SoundCueParseState ParentState)
        {
            if (!IsStarted)
            {
                UsedAmplitude = PlayedOscillator.Amplitude.GetValue(ActiveSound);
                UsedFrequency = PlayedOscillator.Frequency.GetValue(ActiveSound);
                UsedOffset = PlayedOscillator.Offset.GetValue(ActiveSound);
                UsedCenter = PlayedOscillator.Center.GetValue(ActiveSound);
                IsStarted = true;
            }

            float ModulationFactor = UsedCenter + UsedAmplitude * (float)Math.Sin(UsedOffset + UsedFrequency * ActiveSound.PlaybackTime * Math.PI);
            SoundCueParseState ModulatedState = new SoundCueParseState(ParentState);
            if (PlayedOscillator.ModulatesVolume)
            {
                ModulatedState.Volume *= ModulationFactor;
            }

            if (PlayedOscillator.ModulatesPitch)
            {
                ModulatedState.Pitch *= ModulationFactor;
            }

            return ParseChildren(ModulatedState);
        }

        public override void Reset()
        {
            IsStarted = false;
            base.Reset();
        }
    }
}
