namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// A sound of a KHR_audio_emitter emitter: the file it plays, with its path resolved from the scenery file's folder, its gain and the pitch
    /// multiplier its extras keep. An auto played source starts with the scenery.
    /// </summary>
    public sealed class SceneryAudioSource
    {
        public readonly string Name;
        public readonly string AudioFilePath;
        public readonly float Gain;
        public readonly float PitchMultiplier;
        public readonly bool IsAutoPlayed;

        public SceneryAudioSource(string Name, string AudioFilePath, float Gain, float PitchMultiplier, bool IsAutoPlayed)
        {
            this.Name = Name;
            this.AudioFilePath = AudioFilePath;
            this.Gain = Gain;
            this.PitchMultiplier = PitchMultiplier;
            this.IsAutoPlayed = IsAutoPlayed;
        }
    }
}
