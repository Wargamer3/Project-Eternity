using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scenery
{
    public sealed class SceneryParticleLocationModule : SceneryParticleModule
    {
        private readonly SceneryParticleDistribution StartLocation;

        public SceneryParticleLocationModule(SceneryParticleDistribution StartLocation)
        {
            this.StartLocation = StartLocation;
        }

        public override void Spawn(SceneryParticleEmitterInstance Owner, SceneryParticle SpawnedParticle, float SpawnTime)
        {
            Vector3 Offset = StartLocation.GetVector(Owner.EmitterTime, Owner);
            if (!Owner.Template.UseLocalSpace)
            {
                Offset = Owner.TransformNormal(Offset);
            }

            SpawnedParticle.Location += Offset;
        }
    }
}
