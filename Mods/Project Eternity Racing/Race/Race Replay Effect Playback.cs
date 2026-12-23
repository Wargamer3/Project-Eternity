using ProjectEternity.Core.Scenery;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The system or mesh the replay started for a track, until the replay drops it, and how many of the track's parameters it was given.
    /// </summary>
    public class RaceReplayEffectPlayback
    {
        public readonly RaceReplayEffectTrack Track;
        public SceneryParticleSystem PlayedSystem;
        public SceneryInstance PlayedInstance;
        public int NextParameterIndex;
        /// <summary>
        /// The time of the last update, to start the parameters over when the replay goes back.
        /// </summary>
        public float LastTime;

        public RaceReplayEffectPlayback(RaceReplayEffectTrack Track)
        {
            this.Track = Track;
            PlayedSystem = null;
            PlayedInstance = null;
            NextParameterIndex = 0;
            LastTime = 0f;
        }

        public bool IsShown()
        {
            return PlayedSystem != null || PlayedInstance != null;
        }
    }
}
