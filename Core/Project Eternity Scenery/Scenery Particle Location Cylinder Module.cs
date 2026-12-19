using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// Spawns inside a cylinder of StartRadius around HeightAxis and StartHeight along it, or on its surface; a radial velocity
    /// leaves out the part along the height.
    /// </summary>
    public sealed class SceneryParticleLocationCylinderModule : SceneryParticleLocationPrimitiveModule
    {
        private const int MaxDirectionAttempts = 50;

        private readonly SceneryParticleDistribution StartRadius;
        private readonly SceneryParticleDistribution StartHeight;
        private readonly int HeightIndex;
        private readonly bool IsRadialVelocity;

        public SceneryParticleLocationCylinderModule(bool PositiveX, bool PositiveY, bool PositiveZ, bool NegativeX, bool NegativeY, bool NegativeZ, bool SurfaceOnly, bool HasVelocity,
            SceneryParticleDistribution VelocityScale, SceneryParticleDistribution StartLocation, SceneryParticleDistribution StartRadius, SceneryParticleDistribution StartHeight, int HeightIndex, bool IsRadialVelocity)
            : base(PositiveX, PositiveY, PositiveZ, NegativeX, NegativeY, NegativeZ, SurfaceOnly, HasVelocity, VelocityScale, StartLocation)
        {
            this.StartRadius = StartRadius;
            this.StartHeight = StartHeight;
            this.HeightIndex = HeightIndex;
            this.IsRadialVelocity = IsRadialVelocity;
        }

        public override void Spawn(SceneryParticleEmitterInstance Owner, SceneryParticle SpawnedParticle, float SpawnTime)
        {
            int FirstRadialIndex = 0;
            int SecondRadialIndex = 1;
            if (HeightIndex == 0)
            {
                FirstRadialIndex = 1;
                SecondRadialIndex = 2;
            }
            else if (HeightIndex == 1)
            {
                SecondRadialIndex = 2;
            }

            Vector3 Start = StartLocation.GetVector(Owner.EmitterTime, Owner);
            float Radius = StartRadius.GetFloat(Owner.EmitterTime, Owner);
            float HalfHeight = StartHeight.GetFloat(Owner.EmitterTime, Owner) / 2f;

            float FirstDirection = 0f;
            float SecondDirection = 0f;
            float HeightDirection = 0f;
            for (int A = 0; A < MaxDirectionAttempts; A++)
            {
                Vector3 RandomDirection = GetUnitDirection(Owner.RandomSource);
                FirstDirection = GetAxis(RandomDirection, FirstRadialIndex);
                SecondDirection = GetAxis(RandomDirection, SecondRadialIndex);
                HeightDirection = GetAxis(RandomDirection, HeightIndex);
                if (FirstDirection * FirstDirection + SecondDirection * SecondDirection <= 1f)
                {
                    break;
                }
            }

            Vector2 RadialDirection = new Vector2(FirstDirection, SecondDirection);
            if (RadialDirection.LengthSquared() > 0f)
            {
                RadialDirection = Vector2.Normalize(RadialDirection);
            }

            float HeightOffset = HeightDirection * HalfHeight;
            float FirstOffset = FirstDirection * Radius;
            float SecondOffset = SecondDirection * Radius;
            if (SurfaceOnly && Math.Abs(HeightOffset) != HalfHeight)
            {
                FirstOffset = RadialDirection.X * Radius;
                SecondOffset = RadialDirection.Y * Radius;
            }

            FirstOffset = Math.Clamp(FirstOffset, -Math.Abs(RadialDirection.X * Radius), Math.Abs(RadialDirection.X * Radius));
            SecondOffset = Math.Clamp(SecondOffset, -Math.Abs(RadialDirection.Y * Radius), Math.Abs(RadialDirection.Y * Radius));
            HeightOffset = Math.Clamp(HeightOffset, -Math.Abs(HalfHeight), Math.Abs(HalfHeight));

            Vector3 Offset = Vector3.Zero;
            SetAxis(ref Offset, FirstRadialIndex, FirstOffset);
            SetAxis(ref Offset, SecondRadialIndex, SecondOffset);
            SetAxis(ref Offset, HeightIndex, HeightOffset);
            Vector3 Velocity = Offset;
            if (IsRadialVelocity)
            {
                SetAxis(ref Velocity, HeightIndex, 0f);
            }

            PlaceParticle(Owner, SpawnedParticle, Offset + Start, Velocity);
        }

        private static float GetAxis(Vector3 Value, int Index)
        {
            switch (Index)
            {
                case 0:
                    return Value.X;

                case 1:
                    return Value.Y;

                default:
                    return Value.Z;
            }
        }

        private static void SetAxis(ref Vector3 Value, int Index, float AxisValue)
        {
            switch (Index)
            {
                case 0:
                    Value.X = AxisValue;
                    break;

                case 1:
                    Value.Y = AxisValue;
                    break;

                default:
                    Value.Z = AxisValue;
                    break;
            }
        }
    }
}
