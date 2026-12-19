using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scenery
{
    public sealed class SceneryParticleAccelerationOverLifetimeModule : SceneryParticleModule
    {
        private readonly SceneryParticleDistribution AccelerationOverLife;

        public SceneryParticleAccelerationOverLifetimeModule(SceneryParticleDistribution AccelerationOverLife)
        {
            this.AccelerationOverLife = AccelerationOverLife;
        }

        public override void Update(SceneryParticleEmitterInstance Owner, SceneryParticle ActiveParticle, float DeltaTime)
        {
            Vector3 Acceleration = AccelerationOverLife.GetVector(ActiveParticle.RelativeTime, Owner);
            ActiveParticle.Velocity += Acceleration * DeltaTime;
            ActiveParticle.BaseVelocity += Acceleration * DeltaTime;
        }
    }
}
