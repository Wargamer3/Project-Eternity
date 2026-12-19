namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// A module of a sprite emitter, as Unreal Engine 3 runs it: Spawn when a particle is born, SpawnTime seconds before the end of the tick,
    /// and Update for each living particle every tick. Values read over the emitter's time use the emitter's loop time, values over life
    /// the particle's RelativeTime.
    /// </summary>
    public abstract class SceneryParticleModule
    {
        public virtual void Spawn(SceneryParticleEmitterInstance Owner, SceneryParticle SpawnedParticle, float SpawnTime)
        {
        }

        public virtual void Update(SceneryParticleEmitterInstance Owner, SceneryParticle ActiveParticle, float DeltaTime)
        {
        }
    }
}
