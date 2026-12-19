namespace ProjectEternity.Core.Sounds
{
    /// <summary>
    /// Draws the radii once as the sound starts or its loop starts over. A sound that is not spatialized, such as a ship's own sounds for its pilot,
    /// skips the attenuation: its volume and high frequencies stay whole and it is not placed around the listener.
    /// </summary>
    public class SoundCueAttenuationPlayback : SoundCueNodePlayback
    {
        private readonly SoundCueAttenuationNode PlayedAttenuation;
        private bool IsStarted;
        private float UsedMinRadius;
        private float UsedMaxRadius;
        private float UsedLowPassMinRadius;
        private float UsedLowPassMaxRadius;

        public SoundCueAttenuationPlayback(SoundCuePlayback ActiveSound, SoundCueAttenuationNode PlayedAttenuation)
            : base(ActiveSound, PlayedAttenuation)
        {
            this.PlayedAttenuation = PlayedAttenuation;
            IsStarted = false;
        }

        public override bool Parse(SoundCueParseState ParentState)
        {
            if (!IsStarted)
            {
                UsedMinRadius = PlayedAttenuation.MinRadius.GetValue(ActiveSound);
                UsedMaxRadius = PlayedAttenuation.MaxRadius.GetValue(ActiveSound);
                UsedLowPassMinRadius = PlayedAttenuation.LowPassMinRadius.GetValue(ActiveSound);
                UsedLowPassMaxRadius = PlayedAttenuation.LowPassMaxRadius.GetValue(ActiveSound);
                IsStarted = true;
            }

            SoundCueParseState AttenuatedState = new SoundCueParseState(ParentState);
            if (!ActiveSound.IsSpatialized)
            {
                AttenuatedState.IsSpatialized = false;
                return ParseChildren(AttenuatedState);
            }

            float ListenerDistance = ActiveSound.Device.Listener.GetDistance(ActiveSound.Location);
            if (PlayedAttenuation.IsAttenuated)
            {
                AttenuatedState.Volume *= PlayedAttenuation.GetAttenuation(ListenerDistance, UsedMinRadius, UsedMaxRadius);
            }

            if (PlayedAttenuation.IsLowPassFiltered)
            {
                AttenuatedState.HighFrequencyGain *= PlayedAttenuation.GetHighFrequencyGain(ListenerDistance, UsedLowPassMinRadius, UsedLowPassMaxRadius);
            }

            AttenuatedState.IsSpatialized = AttenuatedState.IsSpatialized || PlayedAttenuation.IsSpatialized;
            return ParseChildren(AttenuatedState);
        }

        public override void Reset()
        {
            IsStarted = false;
            base.Reset();
        }
    }
}
