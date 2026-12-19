using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// The settings a cylinder and a sphere share: the axes and directions they spawn along, around StartLocation,
    /// and whether a particle moves away from the center by its offset times VelocityScale.
    /// </summary>
    public abstract class SceneryParticleLocationPrimitiveModule : SceneryParticleModule
    {
        protected readonly bool PositiveX;
        protected readonly bool PositiveY;
        protected readonly bool PositiveZ;
        protected readonly bool NegativeX;
        protected readonly bool NegativeY;
        protected readonly bool NegativeZ;
        protected readonly bool SurfaceOnly;
        protected readonly bool HasVelocity;
        protected readonly SceneryParticleDistribution VelocityScale;
        protected readonly SceneryParticleDistribution StartLocation;

        protected SceneryParticleLocationPrimitiveModule(bool PositiveX, bool PositiveY, bool PositiveZ, bool NegativeX, bool NegativeY, bool NegativeZ, bool SurfaceOnly, bool HasVelocity,
            SceneryParticleDistribution VelocityScale, SceneryParticleDistribution StartLocation)
        {
            this.PositiveX = PositiveX;
            this.PositiveY = PositiveY;
            this.PositiveZ = PositiveZ;
            this.NegativeX = NegativeX;
            this.NegativeY = NegativeY;
            this.NegativeZ = NegativeZ;
            this.SurfaceOnly = SurfaceOnly;
            this.HasVelocity = HasVelocity;
            this.VelocityScale = VelocityScale;
            this.StartLocation = StartLocation;
        }

        /// <summary>
        /// A random direction whose axes go from -1 to 1, or only one way, or stay at 0, as the axis flags allow.
        /// </summary>
        protected Vector3 GetUnitDirection(Random RandomSource)
        {
            float RandomX = RandomSource.NextSingle();
            float RandomY = RandomSource.NextSingle();
            float RandomZ = RandomSource.NextSingle();
            return new Vector3(GetAxisDirection(RandomX, PositiveX, NegativeX), GetAxisDirection(RandomY, PositiveY, NegativeY), GetAxisDirection(RandomZ, PositiveZ, NegativeZ));
        }

        private static float GetAxisDirection(float RandomShare, bool IsPositive, bool IsNegative)
        {
            if (IsPositive && IsNegative)
            {
                return RandomShare * 2f - 1f;
            }

            if (IsPositive)
            {
                return RandomShare;
            }

            if (IsNegative)
            {
                return -RandomShare;
            }

            return 0f;
        }

        /// <summary>
        /// Moves the particle by the offset, turned into the world when the particles are not kept in the component's space,
        /// and gives it the velocity of the offset from StartLocation when the module has one.
        /// </summary>
        protected void PlaceParticle(SceneryParticleEmitterInstance Owner, SceneryParticle SpawnedParticle, Vector3 Offset, Vector3 Velocity)
        {
            if (!Owner.Template.UseLocalSpace)
            {
                Offset = Owner.TransformNormal(Offset);
            }

            SpawnedParticle.Location += Offset;
            if (HasVelocity)
            {
                Velocity *= VelocityScale.GetFloat(Owner.EmitterTime, Owner);
                SpawnedParticle.Velocity += Velocity;
                SpawnedParticle.BaseVelocity += Velocity;
            }
        }
    }
}
