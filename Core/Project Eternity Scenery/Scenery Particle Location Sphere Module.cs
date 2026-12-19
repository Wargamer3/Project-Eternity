using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// Spawns inside a sphere of StartRadius, or on its surface.
    /// </summary>
    public sealed class SceneryParticleLocationSphereModule : SceneryParticleLocationPrimitiveModule
    {
        private readonly SceneryParticleDistribution StartRadius;

        public SceneryParticleLocationSphereModule(bool PositiveX, bool PositiveY, bool PositiveZ, bool NegativeX, bool NegativeY, bool NegativeZ, bool SurfaceOnly, bool HasVelocity,
            SceneryParticleDistribution VelocityScale, SceneryParticleDistribution StartLocation, SceneryParticleDistribution StartRadius)
            : base(PositiveX, PositiveY, PositiveZ, NegativeX, NegativeY, NegativeZ, SurfaceOnly, HasVelocity, VelocityScale, StartLocation)
        {
            this.StartRadius = StartRadius;
        }

        public override void Spawn(SceneryParticleEmitterInstance Owner, SceneryParticle SpawnedParticle, float SpawnTime)
        {
            Vector3 Start = StartLocation.GetVector(Owner.EmitterTime, Owner);
            float Radius = StartRadius.GetFloat(Owner.EmitterTime, Owner);
            Vector3 Direction = GetUnitDirection(Owner.RandomSource);
            Vector3 NormalizedDirection = Direction;
            if (NormalizedDirection.LengthSquared() > 0f)
            {
                NormalizedDirection = Vector3.Normalize(NormalizedDirection);
            }

            Vector3 Offset;
            if (SurfaceOnly)
            {
                Offset = NormalizedDirection * Radius;
            }
            else
            {
                Vector3 MaxOffset = GetAbsolute(NormalizedDirection * Radius);
                Offset = Vector3.Clamp(Direction * Radius, -MaxOffset, MaxOffset);
            }

            PlaceParticle(Owner, SpawnedParticle, Offset + Start, Offset);
        }

        private static Vector3 GetAbsolute(Vector3 Value)
        {
            return new Vector3(Math.Abs(Value.X), Math.Abs(Value.Y), Math.Abs(Value.Z));
        }
    }
}
