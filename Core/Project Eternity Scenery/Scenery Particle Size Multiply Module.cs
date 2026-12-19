using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// Scales the chosen axes of the size by the multiplier over life, or by the multiplier times the speed.
    /// </summary>
    public sealed class SceneryParticleSizeMultiplyModule : SceneryParticleModule
    {
        private readonly SceneryParticleDistribution Multiplier;
        private readonly bool IsByVelocity;
        private readonly bool MultiplyX;
        private readonly bool MultiplyY;
        private readonly bool MultiplyZ;

        public SceneryParticleSizeMultiplyModule(SceneryParticleDistribution Multiplier, bool IsByVelocity, bool MultiplyX, bool MultiplyY, bool MultiplyZ)
        {
            this.Multiplier = Multiplier;
            this.IsByVelocity = IsByVelocity;
            this.MultiplyX = MultiplyX;
            this.MultiplyY = MultiplyY;
            this.MultiplyZ = MultiplyZ;
        }

        public override void Spawn(SceneryParticleEmitterInstance Owner, SceneryParticle SpawnedParticle, float SpawnTime)
        {
            MultiplySize(Owner, SpawnedParticle);
        }

        public override void Update(SceneryParticleEmitterInstance Owner, SceneryParticle ActiveParticle, float DeltaTime)
        {
            MultiplySize(Owner, ActiveParticle);
        }

        private void MultiplySize(SceneryParticleEmitterInstance Owner, SceneryParticle ActiveParticle)
        {
            Vector3 SizeScale;
            if (IsByVelocity)
            {
                SizeScale = Multiplier.GetVector(Owner.EmitterTime, Owner) * ActiveParticle.Velocity.Length();
            }
            else
            {
                SizeScale = Multiplier.GetVector(ActiveParticle.RelativeTime, Owner);
            }

            Vector3 Size = ActiveParticle.Size;
            if (MultiplyX)
            {
                Size.X *= SizeScale.X;
            }

            if (MultiplyY)
            {
                Size.Y *= SizeScale.Y;
            }

            if (MultiplyZ)
            {
                Size.Z *= SizeScale.Z;
            }

            ActiveParticle.Size = Size;
        }
    }
}
