using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// An acceleration picked at the particle's spawn and kept for its life.
    /// </summary>
    public sealed class SceneryParticleAccelerationModule : SceneryParticleModule
    {
        private readonly SceneryParticleDistribution Acceleration;
        private readonly int ModuleVectorIndex;

        public SceneryParticleAccelerationModule(SceneryParticleDistribution Acceleration, int ModuleVectorIndex)
        {
            this.Acceleration = Acceleration;
            this.ModuleVectorIndex = ModuleVectorIndex;
        }

        public override void Spawn(SceneryParticleEmitterInstance Owner, SceneryParticle SpawnedParticle, float SpawnTime)
        {
            Vector3 UsedAcceleration = Acceleration.GetVector(Owner.EmitterTime, Owner);
            SpawnedParticle.ArrayModuleVector[ModuleVectorIndex] = UsedAcceleration;
            SpawnedParticle.Velocity += UsedAcceleration * SpawnTime;
            SpawnedParticle.BaseVelocity += UsedAcceleration * SpawnTime;
        }

        public override void Update(SceneryParticleEmitterInstance Owner, SceneryParticle ActiveParticle, float DeltaTime)
        {
            Vector3 UsedAcceleration = ActiveParticle.ArrayModuleVector[ModuleVectorIndex];
            ActiveParticle.Velocity += UsedAcceleration * DeltaTime;
            ActiveParticle.BaseVelocity += UsedAcceleration * DeltaTime;
        }
    }
}
