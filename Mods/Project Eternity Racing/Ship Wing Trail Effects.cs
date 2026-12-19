using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Scenery;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The trails a ship's wings leave at speed, as the original's vehicle plays its WingTipEffects (their creation in 82C62CC8 and their update 82C61828
    /// in the Xbox 360 executable). Each wing trails the system from its socket, turned with the ship. From TrailSpeed, out of the water, both trails
    /// start, faded in by their alpha parameter from nothing at TrailSpeed to all of it at FullTrailSpeed, in the speed squared. Past the ship's top speed,
    /// their material's color parameter goes from white to TopSpeedColorShift added to it at twice the top speed. Slower or in the water, they stop
    /// and their particles vanish at once.
    /// </summary>
    public class ShipWingTrailEffects
    {
        private const float TrailSpeed = 5000f;
        private const float TrailFadeSpeedSquaredRange = 1.9E+08f;
        private const float TopSpeedFactorLimit = 2f;

        private static readonly Vector4 TopSpeedColorShift = new Vector4(4f, 0.5f, -0.6f, 0f);

        private readonly ShipEffectSettings Settings;
        private SceneryParticleSystem LeftTrailSystem;
        private SceneryParticleSystem RightTrailSystem;
        /// <summary>
        /// Whether the trails start the next time the ship is fast enough, the original's m_bActivateWindTrailEffects.
        /// </summary>
        private bool IsTrailStartReady = true;

        public ShipWingTrailEffects(ShipEffectSettings Settings)
        {
            this.Settings = Settings;
        }

        public void Update(RaceEffects Effects, ShipSimulation Simulation, Matrix BodyToSimulation, Vector3 LeftWingLocation, Vector3 RightWingLocation, float DeltaTime)
        {
            Matrix LeftTrailToSimulation = BodyToSimulation;
            LeftTrailToSimulation.Translation = LeftWingLocation;
            Matrix RightTrailToSimulation = BodyToSimulation;
            RightTrailToSimulation.Translation = RightWingLocation;
            float SpeedSquared = Simulation.PhysicsState.LinearVelocity.LengthSquared();
            if (SpeedSquared < TrailSpeed * TrailSpeed || Simulation.IsInWater)
            {
                if (!IsTrailStartReady)
                {
                    StopTrail(LeftTrailSystem);
                    StopTrail(RightTrailSystem);
                }

                IsTrailStartReady = true;
                MoveTrail(LeftTrailSystem, LeftTrailToSimulation, DeltaTime);
                MoveTrail(RightTrailSystem, RightTrailToSimulation, DeltaTime);
                return;
            }

            if (IsTrailStartReady)
            {
                LeftTrailSystem = StartTrail(Effects, LeftTrailSystem, LeftTrailToSimulation);
                RightTrailSystem = StartTrail(Effects, RightTrailSystem, RightTrailToSimulation);
                IsTrailStartReady = false;
            }

            float TrailAlpha = MathHelper.Clamp((SpeedSquared - TrailSpeed * TrailSpeed) / TrailFadeSpeedSquaredRange, 0f, 1f);
            Vector4 TrailColor = GetTrailColor(Simulation.PhysicsState.LinearVelocityMagnitude, Simulation.MaxSpeed);
            ShowTrail(LeftTrailSystem, LeftTrailToSimulation, TrailAlpha, TrailColor, DeltaTime);
            ShowTrail(RightTrailSystem, RightTrailToSimulation, TrailAlpha, TrailColor, DeltaTime);
        }

        /// <summary>
        /// Starts the trail's system the first time, or starts it again; the effects file may have none.
        /// </summary>
        private SceneryParticleSystem StartTrail(RaceEffects Effects, SceneryParticleSystem TrailSystem, Matrix TrailToSimulation)
        {
            if (TrailSystem == null)
            {
                return Effects.StartSystem(Settings.WingTrailEffect, TrailToSimulation);
            }

            TrailSystem.Activate();
            return TrailSystem;
        }

        private void ShowTrail(SceneryParticleSystem TrailSystem, Matrix TrailToSimulation, float TrailAlpha, Vector4 TrailColor, float DeltaTime)
        {
            if (TrailSystem == null)
            {
                return;
            }

            TrailSystem.SetParameter(Settings.WingTrailAlphaParameter, TrailAlpha);
            TrailSystem.SetMaterialParameter(Settings.WingTrailColorParameter, TrailColor);
            TrailSystem.MoveTo(TrailToSimulation, DeltaTime);
        }

        private static void StopTrail(SceneryParticleSystem TrailSystem)
        {
            if (TrailSystem != null)
            {
                TrailSystem.Deactivate();
                TrailSystem.KillParticles();
            }
        }

        private static void MoveTrail(SceneryParticleSystem TrailSystem, Matrix TrailToSimulation, float DeltaTime)
        {
            if (TrailSystem != null)
            {
                TrailSystem.MoveTo(TrailToSimulation, DeltaTime);
            }
        }

        /// <summary>
        /// White up to the top speed, then shifted by the share of the top speed past it, at most TopSpeedFactorLimit times the top speed.
        /// </summary>
        private static Vector4 GetTrailColor(float Speed, float MaxSpeed)
        {
            if (Speed <= MaxSpeed)
            {
                return Vector4.One;
            }

            float TopSpeedShare = Math.Min(Speed / MaxSpeed, TopSpeedFactorLimit) - 1f;
            return Vector4.One + TopSpeedColorShift * TopSpeedShare;
        }
    }
}
