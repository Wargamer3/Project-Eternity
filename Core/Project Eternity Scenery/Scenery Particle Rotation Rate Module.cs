using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// The rotation rate, in turns per second.
    /// </summary>
    public sealed class SceneryParticleRotationRateModule : SceneryParticleModule
    {
        private readonly SceneryParticleDistribution StartRotationRate;

        public SceneryParticleRotationRateModule(SceneryParticleDistribution StartRotationRate)
        {
            this.StartRotationRate = StartRotationRate;
        }

        public override void Spawn(SceneryParticleEmitterInstance Owner, SceneryParticle SpawnedParticle, float SpawnTime)
        {
            float RotationRate = MathF.PI * 2f * StartRotationRate.GetFloat(Owner.EmitterTime, Owner);
            SpawnedParticle.RotationRate += RotationRate;
            SpawnedParticle.BaseRotationRate += RotationRate;
        }
    }
}
