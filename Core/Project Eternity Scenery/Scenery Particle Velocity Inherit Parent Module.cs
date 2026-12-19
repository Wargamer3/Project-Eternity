using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// Adds the component's velocity, times a scale, to a new particle, in the component's space when the emitter keeps its particles there.
    /// </summary>
    public sealed class SceneryParticleVelocityInheritParentModule : SceneryParticleModule
    {
        private readonly SceneryParticleDistribution Scale;

        public SceneryParticleVelocityInheritParentModule(SceneryParticleDistribution Scale)
        {
            this.Scale = Scale;
        }

        public override void Spawn(SceneryParticleEmitterInstance Owner, SceneryParticle SpawnedParticle, float SpawnTime)
        {
            Vector3 InheritedVelocity = Owner.ParentSystem.ComponentVelocity;
            if (Owner.Template.UseLocalSpace)
            {
                InheritedVelocity = Owner.InverseTransformNormal(InheritedVelocity);
            }

            InheritedVelocity *= Scale.GetVector(Owner.EmitterTime, Owner);
            SpawnedParticle.Velocity += InheritedVelocity;
            SpawnedParticle.BaseVelocity += InheritedVelocity;
        }
    }
}
