using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// Spawns at a particle of another emitter of the system, picked at random or in turn, and can take its velocity and rotation.
    /// A particle spawned while the other emitter has none stays at the origin.
    /// </summary>
    public sealed class SceneryParticleLocationEmitterModule : SceneryParticleModule
    {
        private readonly string SourceEmitterName;
        private readonly bool IsSequential;
        private readonly bool InheritSourceVelocity;
        private readonly float InheritSourceVelocityScale;
        private readonly bool InheritSourceRotation;
        private readonly float InheritSourceRotationScale;

        public SceneryParticleLocationEmitterModule(string SourceEmitterName, bool IsSequential, bool InheritSourceVelocity, float InheritSourceVelocityScale, bool InheritSourceRotation, float InheritSourceRotationScale)
        {
            this.SourceEmitterName = SourceEmitterName;
            this.IsSequential = IsSequential;
            this.InheritSourceVelocity = InheritSourceVelocity;
            this.InheritSourceVelocityScale = InheritSourceVelocityScale;
            this.InheritSourceRotation = InheritSourceRotation;
            this.InheritSourceRotationScale = InheritSourceRotationScale;
        }

        public override void Spawn(SceneryParticleEmitterInstance Owner, SceneryParticle SpawnedParticle, float SpawnTime)
        {
            SceneryParticleEmitterInstance SourceEmitter = Owner.ParentSystem.FindEmitter(SourceEmitterName);
            if (SourceEmitter == null || SourceEmitter.ListParticle.Count == 0)
            {
                return;
            }

            int SourceIndex;
            if (IsSequential)
            {
                SourceIndex = Owner.NextSourceParticleIndex % SourceEmitter.ListParticle.Count;
                Owner.NextSourceParticleIndex = SourceIndex + 1;
            }
            else
            {
                SourceIndex = Owner.RandomSource.Next(SourceEmitter.ListParticle.Count);
            }

            SceneryParticle SourceParticle = SourceEmitter.ListParticle[SourceIndex];
            SpawnedParticle.Location = SourceParticle.Location;
            if (InheritSourceVelocity)
            {
                SpawnedParticle.Velocity += SourceParticle.Velocity * InheritSourceVelocityScale;
                SpawnedParticle.BaseVelocity += SourceParticle.Velocity * InheritSourceVelocityScale;
            }

            if (InheritSourceRotation)
            {
                SpawnedParticle.Rotation += SourceParticle.Rotation * InheritSourceRotationScale;
            }
        }
    }
}
