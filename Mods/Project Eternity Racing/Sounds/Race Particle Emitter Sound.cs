using ProjectEternity.Core.Sounds;
using ProjectEternity.Core.Scenery;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The sound of one emitter of a particle system, as the original keeps one audio component for each emitter instance: the starts of the emitter
    /// it has played, the sound playing, null before the first, and the update that last saw the emitter in the scenery.
    /// </summary>
    public class RaceParticleEmitterSound
    {
        public readonly SceneryParticleEmitterInstance SoundEmitter;
        public int PlayedStartCount;
        public SoundCuePlayback PlayingSound;
        public int LastSeenUpdateIndex;

        public RaceParticleEmitterSound(SceneryParticleEmitterInstance SoundEmitter)
        {
            this.SoundEmitter = SoundEmitter;
        }
    }
}
