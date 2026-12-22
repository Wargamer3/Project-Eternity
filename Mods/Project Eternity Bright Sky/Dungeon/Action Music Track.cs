namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One long sound of the floor (its music, the battle music, the ambience, a kind of sound source): the sound bank's entry it plays, whether it
    /// plays, and at what share of its default volume.
    /// </summary>
    public class ActionMusicTrack
    {
        public readonly bool IsLooping;
        public string Bank;
        public int SoundNumber;
        public bool IsPlaying;

        /// <summary>
        /// sndSePause: the track keeps its place until sndSePlay goes on from there.
        /// </summary>
        public bool IsPaused;
        public float Volume;
        public float Pan;

        /// <summary>
        /// How many times the track was started, so the player knows to start it over.
        /// </summary>
        public int StartCount;

        public ActionMusicTrack(bool IsLooping)
        {
            this.IsLooping = IsLooping;
            Bank = string.Empty;
            SoundNumber = 0;
            IsPlaying = false;
            IsPaused = false;
            Volume = 1f;
            Pan = 0f;
            StartCount = 0;
        }

        public void Start(string Bank, int SoundNumber, float Volume)
        {
            this.Bank = Bank;
            this.SoundNumber = SoundNumber;
            this.Volume = Volume;
            IsPlaying = true;
            IsPaused = false;
            Pan = 0f;
            ++StartCount;
        }

        public void Stop()
        {
            IsPlaying = false;
            IsPaused = false;
        }
    }
}
