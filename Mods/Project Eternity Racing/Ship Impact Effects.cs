using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Scenery;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The particle systems of a ship's collision effects, as the original's vehicle spawns them (its impact effect, vehicle slot 0x2EC, 82C608E8 in the
    /// Xbox 360 executable). An effect spawns the systems the hit gives the ship's impact type, from the last to the first: those of the hit scenery
    /// material, or the one another ship gives a hit by a ship. The third is never spawned. The second of a terrain material is the ship's own sparks:
    /// below AttachedSparkSpeed, its contact sparks at the contact, in its spark color; from it, its attached sparks, which the ship carries at
    /// 0.8 of the contact's offset from its origin, kept along the simulation's axes as the original attaches them with an absolute rotation, so
    /// that they do not turn with the ship, in its spark color, flying off at a velocity away from the ship's motion
    /// and from the contact that grows with the speed. Every other system lies at the contact, along the opposite of the up axis of the ship's velocity
    /// mirrored three times off the contact, scaled by the momentum against the full effect's, at least MinimumEffectScale. It starts with 0.6 of
    /// the ship's velocity, the contact sparks with all of it, a velocity it loses at its next tick, as the original's component works it out from
    /// how far it moved; a velocity under a unit a second on every axis is none.
    /// </summary>
    public class ShipImpactEffects
    {
        private const int TerrainSparkIndex = 1;
        private const int SkippedEffectIndex = 2;
        private const float AttachedSparkSpeed = 3000f;
        private const float AttachedSparkOffsetShare = 0.8f;
        private const float AttachedSparkInheritedShare = 0.8f;
        private const float AttachedSparkBaseSpeed = 1000f;
        private const float AttachedSparkSpeedShare = 0.8f;
        private const float AttachedSparkContactShare = 0.5f;
        private const float InheritedVelocityShare = 0.6f;
        private const float MinimumEffectScale = 0.7f;
        private const float VelocityMirrorFactor = 3f;
        private const float MinimumInheritedSpeed = 1f;
        private const float MinimumNormalizedLengthSquared = 1E-08f;

        /// <summary>
        /// The systems spawned at the last update, which lose the velocity they started with at this one.
        /// </summary>
        private readonly List<SceneryParticleSystem> ListStartedSystem;
        private readonly List<ShipAttachedSpark> ListAttachedSpark;
        private int LastEffectCount;

        public ShipImpactEffects()
        {
            ListStartedSystem = new List<SceneryParticleSystem>();
            ListAttachedSpark = new List<ShipAttachedSpark>();
        }

        public void Update(RaceEffects Effects, ShipSimulation Simulation, ShipImpactSettings Settings, Matrix BodyToSimulation, float DeltaTime)
        {
            foreach (SceneryParticleSystem StartedSystem in ListStartedSystem)
            {
                StartedSystem.MoveTo(StartedSystem.ComponentToWorld, DeltaTime);
            }

            ListStartedSystem.Clear();
            for (int A = ListAttachedSpark.Count - 1; A >= 0; --A)
            {
                ShipAttachedSpark AttachedSpark = ListAttachedSpark[A];
                if (AttachedSpark.SparkSystem.IsFinished())
                {
                    ListAttachedSpark.RemoveAt(A);
                }
                else
                {
                    AttachedSpark.SparkSystem.MoveTo(Matrix.CreateTranslation(BodyToSimulation.Translation + AttachedSpark.BodyOffset), DeltaTime);
                }
            }

            ShipCollisionEffects CollisionEffects = Simulation.CollisionEffects;
            if (CollisionEffects.EffectCount != LastEffectCount)
            {
                LastEffectCount = CollisionEffects.EffectCount;
                SpawnEffect(Effects, Simulation, Settings, BodyToSimulation, CollisionEffects.LastEffect);
            }
        }

        private void SpawnEffect(RaceEffects Effects, ShipSimulation Simulation, ShipImpactSettings Settings, Matrix BodyToSimulation, ShipCollisionEffect SpawnedEffect)
        {
            List<string> ListSystemName = new List<string>();
            bool IsTerrainHit = false;
            if (SpawnedEffect.HitMaterial != null)
            {
                if (SpawnedEffect.HitMaterial.HasImpactEffects(Settings.ImpactType))
                {
                    ListSystemName = SpawnedEffect.HitMaterial.GetImpactEffects(Settings.ImpactType);
                }

                IsTerrainHit = SpawnedEffect.HitMaterial.ImpactType == Settings.TerrainImpactType;
            }
            else if (SpawnedEffect.HitShip != null)
            {
                ListSystemName.Add(SpawnedEffect.HitShip.ImpactSettings.HitByShipEffect);
            }

            Vector3 ShipVelocity = RaceSounds.ToXna(SpawnedEffect.ShipVelocity);
            Vector3 Location = RaceSounds.ToXna(SpawnedEffect.Location);
            float EffectScale = Math.Clamp(Simulation.Physics.Mass * SpawnedEffect.RelativeSpeed / ShipCollisionEffects.SpawnEffectMaxMomentum, MinimumEffectScale, 1f);
            Matrix FreeEffectToSimulation = Matrix.CreateScale(EffectScale) * GetFreeEffectFrame(ShipVelocity, RaceSounds.ToXna(SpawnedEffect.Normal), Location);
            for (int S = ListSystemName.Count - 1; S >= 0; --S)
            {
                if (S == TerrainSparkIndex && IsTerrainHit)
                {
                    SpawnTerrainSparks(Effects, Simulation, Settings, BodyToSimulation, SpawnedEffect, FreeEffectToSimulation);
                }
                else if (S != SkippedEffectIndex)
                {
                    PlayFreeSystem(Effects, ListSystemName[S], FreeEffectToSimulation, GetInheritedVelocity(ShipVelocity) * InheritedVelocityShare);
                }
            }
        }

        private void SpawnTerrainSparks(RaceEffects Effects, ShipSimulation Simulation, ShipImpactSettings Settings, Matrix BodyToSimulation, ShipCollisionEffect SpawnedEffect,
            Matrix FreeEffectToSimulation)
        {
            Vector3 ShipVelocity = RaceSounds.ToXna(SpawnedEffect.ShipVelocity);
            Vector3 SparkColor = Settings.GetSparkColor(Simulation.HasActiveBarrier);
            if (SpawnedEffect.RelativeSpeed < AttachedSparkSpeed)
            {
                SceneryParticleSystem ContactSparks = PlayFreeSystem(Effects, Settings.ContactSparkEffect, FreeEffectToSimulation, GetInheritedVelocity(ShipVelocity));
                if (ContactSparks != null)
                {
                    ContactSparks.SetParameter(Settings.SparkColorParameter, SparkColor);
                }

                return;
            }

            Vector3 ContactOffset = RaceSounds.ToXna(SpawnedEffect.Location - Simulation.PhysicsState.Position);
            Vector3 BodyOffset = ContactOffset * AttachedSparkOffsetShare;
            SceneryParticleSystem AttachedSparks = Effects.PlaySystem(Settings.AttachedSparkEffect, Matrix.CreateTranslation(BodyToSimulation.Translation + BodyOffset));
            if (AttachedSparks == null)
            {
                return;
            }

            float SparkSpeed = (SpawnedEffect.RelativeSpeed - AttachedSparkSpeed) * AttachedSparkSpeedShare + AttachedSparkBaseSpeed;
            Vector3 SparkDirection = GetUnitDirection(ShipVelocity) + GetUnitDirection(ContactOffset) * AttachedSparkContactShare;
            AttachedSparks.SetParameter(Settings.SparkVelocityParameter, -SparkDirection * SparkSpeed);
            AttachedSparks.SetParameter(Settings.SparkColorParameter, SparkColor);
            AttachedSparks.ComponentVelocity = ShipVelocity * AttachedSparkInheritedShare;
            ListAttachedSpark.Add(new ShipAttachedSpark(AttachedSparks, BodyOffset));
        }

        private SceneryParticleSystem PlayFreeSystem(RaceEffects Effects, string SystemName, Matrix EffectToSimulation, Vector3 InheritedVelocity)
        {
            SceneryParticleSystem PlayedSystem = Effects.PlaySystem(SystemName, EffectToSimulation);
            if (PlayedSystem != null)
            {
                PlayedSystem.ComponentVelocity = InheritedVelocity;
                ListStartedSystem.Add(PlayedSystem);
            }

            return PlayedSystem;
        }

        /// <summary>
        /// The free effects' frame at the contact: its X axis is the opposite of the up axis of the ship's velocity mirrored three times off the contact.
        /// </summary>
        private static Matrix GetFreeEffectFrame(Vector3 ShipVelocity, Vector3 ContactNormal, Vector3 Location)
        {
            Vector3 MirroredVelocity = ShipVelocity - ContactNormal * (VelocityMirrorFactor * Vector3.Dot(ShipVelocity, ContactNormal));
            Matrix MirroredFrame = RaceEffects.GetFrameAlong(MirroredVelocity, Vector3.Zero);
            return RaceEffects.GetFrameAlong(-MirroredFrame.Backward, Location);
        }

        private static Vector3 GetInheritedVelocity(Vector3 ShipVelocity)
        {
            if (Math.Abs(ShipVelocity.X) < MinimumInheritedSpeed && Math.Abs(ShipVelocity.Y) < MinimumInheritedSpeed && Math.Abs(ShipVelocity.Z) < MinimumInheritedSpeed)
            {
                return Vector3.Zero;
            }

            return ShipVelocity;
        }

        /// <summary>
        /// The vector at unit length, or none when it is nearly none.
        /// </summary>
        private static Vector3 GetUnitDirection(Vector3 Direction)
        {
            if (Direction.LengthSquared() < MinimumNormalizedLengthSquared)
            {
                return Vector3.Zero;
            }

            return Vector3.Normalize(Direction);
        }
    }
}
