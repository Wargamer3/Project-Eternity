using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Scenery;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The particle systems a ship trails over the ground and lands with, as the original's vehicle plays them (its WindEffects[1] update 82C624D8
    /// and its WindEffects[2] update 82C61C10 in the Xbox 360 executable). The ground is the physical material the front ground ray hits, and the
    /// hover height HoverHeightShare of the ship's maximum thrust height.
    /// From WindSpeed, out of the water, within twice the hover height of a material that names a terrain wind system, the ship trails it below its
    /// center at its height above the ground, taken along its up axis, turned only to the yaw of its velocity and scaled with its speed; the trail
    /// stops spawning at the next update after the ship leaves it. Slower or in the water, within the hover height of a material that names a terrain
    /// hover system, the ship trails it below its center the same way, unturned, at HoverScale. Both carry the material's vector parameter.
    /// The landing system is the third of those the material gives a hit by the ship's impact type. Rising arms it; once armed, a drop of WindLandingDrop
    /// at speed, HoverLandingDrop below it, within the hover height, plays it once where the front ray hits, turned to the ship's pitch and roll
    /// with no yaw, at LandingScale, starting with a share of the ship's velocity it loses at its next update.
    /// </summary>
    public class ShipHoverEffects
    {
        private const float WindSpeed = 3000f;
        private const float WindScaleSpeedShare = 0.0002f;
        private const float MinimumWindScale = 0.75f;
        private const float MaximumWindScale = 1f;
        private const float WindScaleFactor = 1.2f;
        private const float HoverHeightShare = 0.1f;
        private const float WindHeightFactor = 2f;
        private const float HoverScale = 0.7f;
        private const float WindLandingDrop = 15f;
        private const float HoverLandingDrop = 10f;
        private const float WindLandingVelocityShare = 0.5f;
        private const float HoverLandingVelocityShare = 0.3f;
        private const float LandingScale = 0.7f;
        private const float MinimumInheritedSpeed = 1f;
        private const int LandingEffectIndex = 2;

        private readonly ShipTerrainTrail WindTrail;
        private readonly ShipTerrainTrail HoverTrail;
        /// <summary>
        /// The landing systems played at the last update, which lose the velocity they started with at this one.
        /// </summary>
        private readonly List<SceneryParticleSystem> ListStartedLanding;
        /// <summary>
        /// Whether the wind trail was shown at the last update, the original's in-use flag of WindEffects[1].
        /// </summary>
        private bool IsWindTrailInUse;
        private bool IsLandingArmed;
        private float LastHoverHeight;

        public ShipHoverEffects()
        {
            WindTrail = new ShipTerrainTrail();
            HoverTrail = new ShipTerrainTrail();
            ListStartedLanding = new List<SceneryParticleSystem>();
        }

        public void Update(RaceEffects Effects, ShipSimulation Simulation, ShipImpactSettings ImpactSettings, Matrix BodyToSimulation, float DeltaTime)
        {
            foreach (SceneryParticleSystem StartedLanding in ListStartedLanding)
            {
                StartedLanding.MoveTo(StartedLanding.ComponentToWorld, DeltaTime);
            }

            ListStartedLanding.Clear();
            if (!IsWindTrailInUse)
            {
                WindTrail.Deactivate();
            }

            float HoverHeight = HoverHeightShare * Simulation.Thrust.MaxThrustHeight;
            if (Simulation.PhysicsState.LinearVelocity.LengthSquared() >= WindSpeed * WindSpeed && !Simulation.IsInWater)
            {
                UpdateWind(Effects, Simulation, ImpactSettings, BodyToSimulation, HoverHeight, DeltaTime);
            }
            else
            {
                IsWindTrailInUse = false;
                UpdateHover(Effects, Simulation, ImpactSettings, BodyToSimulation, HoverHeight, DeltaTime);
            }
        }

        private void UpdateWind(RaceEffects Effects, ShipSimulation Simulation, ShipImpactSettings ImpactSettings, Matrix BodyToSimulation, float HoverHeight, float DeltaTime)
        {
            HoverTrail.Deactivate();
            ShipPhysicsState PhysicsState = Simulation.PhysicsState;
            ShipGroundState Ground = Simulation.Ground;
            SceneryPhysicalMaterial GroundMaterial = null;
            if (Ground.Height < WindHeightFactor * HoverHeight)
            {
                GroundMaterial = Ground.FrontHitMaterial;
            }

            UpdateLanding(Effects, Simulation, GroundMaterial, ImpactSettings, BodyToSimulation, HoverHeight, WindLandingDrop, WindLandingVelocityShare);
            if (GroundMaterial == null || GroundMaterial.TerrainWindEffect.Length == 0)
            {
                IsWindTrailInUse = false;
                return;
            }

            IsWindTrailInUse = true;
            float WindScale = MathHelper.Clamp(PhysicsState.LinearVelocityMagnitude * WindScaleSpeedShare, MinimumWindScale, MaximumWindScale) * WindScaleFactor;
            Vector3 LevelVelocity = new Vector3(PhysicsState.LinearVelocity.X, PhysicsState.LinearVelocity.Y, 0f);
            Matrix WindToSimulation = Matrix.CreateScale(WindScale) * RaceEffects.GetFrameAlong(LevelVelocity, GetGroundPoint(BodyToSimulation, Ground.Height));
            WindTrail.Show(Effects, GroundMaterial.TerrainWindEffect, WindToSimulation, GroundMaterial, DeltaTime);
        }

        private void UpdateHover(RaceEffects Effects, ShipSimulation Simulation, ShipImpactSettings ImpactSettings, Matrix BodyToSimulation, float HoverHeight, float DeltaTime)
        {
            ShipGroundState Ground = Simulation.Ground;
            SceneryPhysicalMaterial GroundMaterial = null;
            if (Ground.Height < HoverHeight)
            {
                GroundMaterial = Ground.FrontHitMaterial;
            }

            UpdateLanding(Effects, Simulation, GroundMaterial, ImpactSettings, BodyToSimulation, HoverHeight, HoverLandingDrop, HoverLandingVelocityShare);
            if (GroundMaterial == null || GroundMaterial.TerrainHoverEffect.Length == 0)
            {
                HoverTrail.Deactivate();
                return;
            }

            Matrix HoverToSimulation = Matrix.CreateScale(HoverScale) * Matrix.CreateTranslation(GetGroundPoint(BodyToSimulation, Ground.Height));
            HoverTrail.Show(Effects, GroundMaterial.TerrainHoverEffect, HoverToSimulation, GroundMaterial, DeltaTime);
        }

        private void UpdateLanding(RaceEffects Effects, ShipSimulation Simulation, SceneryPhysicalMaterial GroundMaterial, ShipImpactSettings ImpactSettings, Matrix BodyToSimulation,
            float HoverHeight, float LandingDrop, float LandingVelocityShare)
        {
            ShipGroundState Ground = Simulation.Ground;
            string LandingEffect = GetLandingEffect(GroundMaterial, ImpactSettings);
            float HeightDrop = LastHoverHeight - Ground.Height;
            LastHoverHeight = Ground.Height;
            if (LandingEffect.Length == 0)
            {
                return;
            }

            if (HeightDrop < 0f)
            {
                IsLandingArmed = true;
            }
            else if (IsLandingArmed && HeightDrop >= LandingDrop && Ground.Height < HoverHeight)
            {
                PlayLanding(Effects, Simulation, GroundMaterial, LandingEffect, BodyToSimulation, LandingVelocityShare);
                IsLandingArmed = false;
            }
        }

        private void PlayLanding(RaceEffects Effects, ShipSimulation Simulation, SceneryPhysicalMaterial GroundMaterial, string LandingEffect, Matrix BodyToSimulation, float LandingVelocityShare)
        {
            Matrix LandingToSimulation = Matrix.CreateScale(LandingScale) * GetLevelledFrame(BodyToSimulation, RaceSounds.ToXna(Simulation.Ground.FrontHitPosition));
            SceneryParticleSystem LandingSystem = Effects.PlaySystem(LandingEffect, LandingToSimulation);
            if (LandingSystem == null)
            {
                return;
            }

            Vector3 ShipVelocity = RaceSounds.ToXna(Simulation.PhysicsState.LinearVelocity);
            if (Math.Abs(ShipVelocity.X) >= MinimumInheritedSpeed || Math.Abs(ShipVelocity.Y) >= MinimumInheritedSpeed || Math.Abs(ShipVelocity.Z) >= MinimumInheritedSpeed)
            {
                LandingSystem.ComponentVelocity = ShipVelocity * LandingVelocityShare;
            }

            if (GroundMaterial.TerrainParameterName.Length > 0)
            {
                LandingSystem.SetParameter(GroundMaterial.TerrainParameterName, GroundMaterial.TerrainParameterValue);
            }

            ListStartedLanding.Add(LandingSystem);
        }

        /// <summary>
        /// The third system the material gives a hit by the impact type, or empty when it gives fewer or none.
        /// </summary>
        private static string GetLandingEffect(SceneryPhysicalMaterial GroundMaterial, ShipImpactSettings ImpactSettings)
        {
            if (GroundMaterial == null || !GroundMaterial.HasImpactEffects(ImpactSettings.ImpactType))
            {
                return string.Empty;
            }

            List<string> ListSystemName = GroundMaterial.GetImpactEffects(ImpactSettings.ImpactType);
            if (ListSystemName.Count <= LandingEffectIndex)
            {
                return string.Empty;
            }

            return ListSystemName[LandingEffectIndex];
        }

        /// <summary>
        /// The point the height below the body's center along its up axis, as a component attached at (0, 0, -height) lies.
        /// </summary>
        private static Vector3 GetGroundPoint(Matrix BodyToSimulation, float Height)
        {
            return BodyToSimulation.Translation - BodyToSimulation.Backward * Height;
        }

        /// <summary>
        /// The body's frame with its yaw taken out, as a rotator of its pitch and roll places it, at the location.
        /// </summary>
        private static Matrix GetLevelledFrame(Matrix BodyToSimulation, Vector3 Location)
        {
            Vector3 Forward = BodyToSimulation.Right;
            Matrix LevelledToSimulation = BodyToSimulation * Matrix.CreateRotationZ(-MathF.Atan2(Forward.Y, Forward.X));
            LevelledToSimulation.Translation = Location;
            return LevelledToSimulation;
        }
    }
}
