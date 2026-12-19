using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scenery
{
    public sealed class SceneryParticleLifetimeModule : SceneryParticleModule
    {
        private readonly SceneryParticleDistribution Lifetime;

        public SceneryParticleLifetimeModule(SceneryParticleDistribution Lifetime)
        {
            this.Lifetime = Lifetime;
        }

        /// <summary>
        /// A lifetime of 0 never ends.
        /// </summary>
        public override void Spawn(SceneryParticleEmitterInstance Owner, SceneryParticle SpawnedParticle, float SpawnTime)
        {
            float MaxLifetime = Lifetime.GetFloat(Owner.EmitterTime, Owner);
            SpawnedParticle.OneOverMaxLifetime = 0f;
            if (MaxLifetime > 0f)
            {
                SpawnedParticle.OneOverMaxLifetime = 1f / MaxLifetime;
            }

            SpawnedParticle.RelativeTime = SpawnTime * SpawnedParticle.OneOverMaxLifetime;
        }
    }
}
