namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// How fast a mesh particle's roll, pitch and yaw turn, given in turns a second.
    /// </summary>
    public sealed class SceneryParticleMeshRotationRateModule : SceneryParticleModule
    {
        private const float DegreesPerTurn = 360f;

        private readonly SceneryParticleDistribution StartRotationRate;

        public SceneryParticleMeshRotationRateModule(SceneryParticleDistribution StartRotationRate)
        {
            this.StartRotationRate = StartRotationRate;
        }

        public override void Spawn(SceneryParticleEmitterInstance Owner, SceneryParticle SpawnedParticle, float SpawnTime)
        {
            SpawnedParticle.MeshRotationRate += StartRotationRate.GetVector(Owner.EmitterTime, Owner) * DegreesPerTurn;
        }
    }
}
