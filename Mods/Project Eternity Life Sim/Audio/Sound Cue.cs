namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A sound of an effect, from the SFX track of its animation: when it starts, and how loud it is.
    public sealed class SoundCue
    {
        public readonly int Frame;
        // Under Content/SFX.
        public readonly string SoundPath;
        public readonly float Volume;
        public readonly bool IsLooping;

        public SoundCue(int Frame, string SoundPath, float Volume, bool IsLooping)
        {
            this.Frame = Frame;
            this.SoundPath = SoundPath;
            this.Volume = Volume;
            this.IsLooping = IsLooping;
        }
    }
}
