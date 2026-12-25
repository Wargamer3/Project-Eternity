namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// How much of a sound a mouth shows: from 0 for none of it to 1 for that sound alone.
    /// </summary>
    public sealed class SceneSoundPart
    {
        public readonly SceneFacePose.MouthSounds Sound;
        public float Part;

        public SceneSoundPart(SceneFacePose.MouthSounds Sound, float Part)
        {
            this.Sound = Sound;
            this.Part = Part;
        }
    }
}
