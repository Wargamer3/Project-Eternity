namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// A mesh particle's starting roll, pitch and yaw, given in turns.
    /// </summary>
    public sealed class SceneryParticleMeshRotationModule : SceneryParticleModule
    {
        private const float DegreesPerTurn = 360f;

        private readonly SceneryParticleDistribution StartRotation;

        public SceneryParticleMeshRotationModule(SceneryParticleDistribution StartRotation)
        {
            this.StartRotation = StartRotation;
        }

        public override void Spawn(SceneryParticleEmitterInstance Owner, SceneryParticle SpawnedParticle, float SpawnTime)
        {
            SpawnedParticle.MeshRotation += StartRotation.GetVector(Owner.EmitterTime, Owner) * DegreesPerTurn;
        }
    }
}
