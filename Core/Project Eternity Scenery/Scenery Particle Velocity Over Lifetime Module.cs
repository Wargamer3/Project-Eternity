using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// An absolute velocity over life replaces the particle's velocity, given in the component's space; otherwise it scales it.
    /// </summary>
    public sealed class SceneryParticleVelocityOverLifetimeModule : SceneryParticleModule
    {
        private readonly SceneryParticleDistribution VelocityOverLife;
        private readonly bool IsAbsolute;

        public SceneryParticleVelocityOverLifetimeModule(SceneryParticleDistribution VelocityOverLife, bool IsAbsolute)
        {
            this.VelocityOverLife = VelocityOverLife;
            this.IsAbsolute = IsAbsolute;
        }

        public override void Spawn(SceneryParticleEmitterInstance Owner, SceneryParticle SpawnedParticle, float SpawnTime)
        {
            SetVelocity(Owner, SpawnedParticle);
        }

        public override void Update(SceneryParticleEmitterInstance Owner, SceneryParticle ActiveParticle, float DeltaTime)
        {
            SetVelocity(Owner, ActiveParticle);
        }

        private void SetVelocity(SceneryParticleEmitterInstance Owner, SceneryParticle ActiveParticle)
        {
            Vector3 Velocity = VelocityOverLife.GetVector(ActiveParticle.RelativeTime, Owner);
            if (!IsAbsolute)
            {
                ActiveParticle.Velocity *= Velocity;
                return;
            }

            if (!Owner.Template.UseLocalSpace)
            {
                Velocity = Owner.TransformNormal(Velocity);
            }

            ActiveParticle.Velocity = Velocity;
            ActiveParticle.BaseVelocity = Velocity;
        }
    }
}
