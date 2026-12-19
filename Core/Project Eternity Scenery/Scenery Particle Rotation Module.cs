using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// The start rotation, in turns.
    /// </summary>
    public sealed class SceneryParticleRotationModule : SceneryParticleModule
    {
        private readonly SceneryParticleDistribution StartRotation;

        public SceneryParticleRotationModule(SceneryParticleDistribution StartRotation)
        {
            this.StartRotation = StartRotation;
        }

        public override void Spawn(SceneryParticleEmitterInstance Owner, SceneryParticle SpawnedParticle, float SpawnTime)
        {
            SpawnedParticle.Rotation += MathF.PI * 2f * StartRotation.GetFloat(Owner.EmitterTime, Owner);
        }
    }
}
