namespace ProjectEternity.Core.Sounds
{
    /// <summary>
    /// What a node gives the nodes under it as a sound is parsed, as Unreal Engine 3's AudioComponent keeps it while it parses its cue:
    /// the volume and pitch they multiply, the share of the high frequencies that remains, whether the sound is placed around the listener,
    /// the closest loop above that starts its children over when their sound files end, and whether that loop plays its sound files as seamless loops,
    /// which a Random, Mixer or Delay node between the loop and the file turns off.
    /// </summary>
    public class SoundCueParseState
    {
        public float Volume;
        public float Pitch;
        public float HighFrequencyGain;
        public bool IsSpatialized;
        public SoundCueLoopingPlayback LoopPlayback;
        public bool IsSeamlessLooping;

        public SoundCueParseState(float Volume, float Pitch)
        {
            this.Volume = Volume;
            this.Pitch = Pitch;
            HighFrequencyGain = 1f;
            IsSpatialized = false;
            LoopPlayback = null;
            IsSeamlessLooping = false;
        }

        public SoundCueParseState(SoundCueParseState Source)
        {
            Volume = Source.Volume;
            Pitch = Source.Pitch;
            HighFrequencyGain = Source.HighFrequencyGain;
            IsSpatialized = Source.IsSpatialized;
            LoopPlayback = Source.LoopPlayback;
            IsSeamlessLooping = Source.IsSeamlessLooping;
        }
    }
}
