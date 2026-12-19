using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scenery
{
    public sealed class SceneryParticleSizeModule : SceneryParticleModule
    {
        private readonly SceneryParticleDistribution StartSize;

        public SceneryParticleSizeModule(SceneryParticleDistribution StartSize)
        {
            this.StartSize = StartSize;
        }

        public override void Spawn(SceneryParticleEmitterInstance Owner, SceneryParticle SpawnedParticle, float SpawnTime)
        {
            Vector3 Size = StartSize.GetVector(Owner.EmitterTime, Owner);
            SpawnedParticle.Size += Size;
            SpawnedParticle.BaseSize += Size;
        }
    }
}
