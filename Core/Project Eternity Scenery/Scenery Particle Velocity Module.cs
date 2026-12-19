using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// StartVelocity in the component's space, or in the world's when InWorldSpace, plus StartVelocityRadial away from the emitter's origin.
    /// </summary>
    public sealed class SceneryParticleVelocityModule : SceneryParticleModule
    {
        private readonly SceneryParticleDistribution StartVelocity;
        private readonly SceneryParticleDistribution StartVelocityRadial;
        private readonly bool InWorldSpace;

        public SceneryParticleVelocityModule(SceneryParticleDistribution StartVelocity, SceneryParticleDistribution StartVelocityRadial, bool InWorldSpace)
        {
            this.StartVelocity = StartVelocity;
            this.StartVelocityRadial = StartVelocityRadial;
            this.InWorldSpace = InWorldSpace;
        }

        public override void Spawn(SceneryParticleEmitterInstance Owner, SceneryParticle SpawnedParticle, float SpawnTime)
        {
            Vector3 Velocity = StartVelocity.GetVector(Owner.EmitterTime, Owner);
            Vector3 FromOrigin = SpawnedParticle.Location - Owner.SpawnOrigin;
            if (FromOrigin.LengthSquared() > 0f)
            {
                FromOrigin = Vector3.Normalize(FromOrigin);
            }

            if (Owner.Template.UseLocalSpace)
            {
                if (InWorldSpace)
                {
                    Velocity = Owner.InverseTransformNormal(Velocity);
                }
            }
            else if (!InWorldSpace)
            {
                Velocity = Owner.TransformNormal(Velocity);
            }

            Velocity += FromOrigin * StartVelocityRadial.GetFloat(Owner.EmitterTime, Owner);
            SpawnedParticle.Velocity += Velocity;
            SpawnedParticle.BaseVelocity += Velocity;
        }
    }
}
