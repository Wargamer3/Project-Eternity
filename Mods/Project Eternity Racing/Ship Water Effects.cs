using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Scenery;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The particle systems a ship plays on the water, as the original's vehicle spawns them (its water splash 82C58D80, its WindEffects[3] update 82C62068
    /// and its bubble update 82C613F0 in the Xbox 360 executable). The splashes and ripples the water volumes start for the ship each play once where
    /// they lie: a splash at its scale, its velocity parameter set, and a ripple along its heading, its size parameter set.
    /// The wake trails on the water while the ship skims it at WakeSpeed or faster: in the water, its whole box not under the water's surface
    /// and its center less than its collision half height under it. It lies at the water's height below the ship's center, taken along the ship's
    /// up axis, along the ship's level velocity, and stops spawning once the ship no longer skims the water, its particles living out their lives.
    /// The bubbles start when the ship's whole box goes under the water, BubbleHeight above its center on its up axis, and follow it; they stop
    /// spawning when it comes out. Every bubble about to rise above the water's surface goes, and a system done with its bubbles is dropped.
    /// </summary>
    public class ShipWaterEffects
    {
        private const float WakeSpeed = 3000f;
        private const float BubbleHeight = 80f;

        private readonly ShipEffectSettings Settings;
        /// <summary>
        /// The wake's system, null before the ship first skims the water.
        /// </summary>
        private SceneryParticleSystem WakeSystem;
        /// <summary>
        /// The bubbles' system, null until the ship first goes under and once it is done with its bubbles.
        /// </summary>
        private SceneryParticleSystem BubbleSystem;
        /// <summary>
        /// Whether the bubbles start the next time the ship's whole box is under the water, the original's m_bActivateBubbleEffects.
        /// </summary>
        private bool IsBubbleStartReady = true;

        public ShipWaterEffects(ShipEffectSettings Settings)
        {
            this.Settings = Settings;
        }

        public void Update(RaceEffects Effects, ShipSimulation Simulation, List<ShipWaterSplash> ListNewSplash, Matrix BodyToSimulation, float DeltaTime)
        {
            foreach (ShipWaterSplash NewSplash in ListNewSplash)
            {
                PlaySplash(Effects, NewSplash);
            }

            UpdateWake(Effects, Simulation, BodyToSimulation, DeltaTime);
            UpdateBubbles(Effects, Simulation, BodyToSimulation, DeltaTime);
        }

        private void PlaySplash(RaceEffects Effects, ShipWaterSplash NewSplash)
        {
            Matrix SplashToSimulation = Matrix.CreateScale(NewSplash.Scale) * RaceEffects.GetFrameAlong(RaceSounds.ToXna(NewSplash.Forward), RaceSounds.ToXna(NewSplash.Location));
            SceneryParticleSystem SplashSystem = Effects.PlaySystem(NewSplash.SystemName, SplashToSimulation);
            if (SplashSystem == null)
            {
                return;
            }

            switch (NewSplash.SplashType)
            {
                case ShipWaterSplash.WaterSplashTypes.Splash:
                    SplashSystem.SetParameter(Settings.WaterSplashVelocityParameter, RaceSounds.ToXna(NewSplash.ParameterValue));
                    break;

                case ShipWaterSplash.WaterSplashTypes.Ripple:
                    SplashSystem.SetParameter(Settings.WaterRippleSizeParameter, RaceSounds.ToXna(NewSplash.ParameterValue));
                    break;
            }
        }

        private void UpdateWake(RaceEffects Effects, ShipSimulation Simulation, Matrix BodyToSimulation, float DeltaTime)
        {
            ShipPhysicsState PhysicsState = Simulation.PhysicsState;
            bool IsAboveSurface = PhysicsState.Position.Z + Simulation.Physics.CollisionHalfHeight >= Simulation.WaterSurfaceZ;
            bool IsSkimming = PhysicsState.LinearVelocity.LengthSquared() >= WakeSpeed * WakeSpeed && Simulation.IsInWater && !Simulation.IsAllInWater && IsAboveSurface;
            Vector3 LevelVelocity = new Vector3(PhysicsState.LinearVelocity.X, PhysicsState.LinearVelocity.Y, 0f);
            Vector3 SurfacePoint = BodyToSimulation.Translation + BodyToSimulation.Backward * (Simulation.WaterSurfaceZ - PhysicsState.Position.Z);
            Matrix WakeToSimulation = RaceEffects.GetFrameAlong(LevelVelocity, SurfacePoint);
            if (WakeSystem == null)
            {
                if (IsSkimming)
                {
                    WakeSystem = Effects.StartSystem(Settings.WaterWakeEffect, WakeToSimulation);
                }

                return;
            }

            if (!IsSkimming)
            {
                if (WakeSystem.IsActive)
                {
                    WakeSystem.Deactivate();
                }
            }
            else if (!WakeSystem.IsActive)
            {
                WakeSystem.Activate();
            }

            WakeSystem.MoveTo(WakeToSimulation, DeltaTime);
        }

        private void UpdateBubbles(RaceEffects Effects, ShipSimulation Simulation, Matrix BodyToSimulation, float DeltaTime)
        {
            Matrix BubbleToSimulation = Matrix.CreateTranslation(0f, 0f, BubbleHeight) * BodyToSimulation;
            if (Simulation.IsAllInWater)
            {
                if (IsBubbleStartReady)
                {
                    if (BubbleSystem == null)
                    {
                        BubbleSystem = Effects.StartSystem(Settings.WaterBubbleEffect, BubbleToSimulation);
                    }
                    else
                    {
                        BubbleSystem.Activate();
                    }

                    IsBubbleStartReady = false;
                }
            }
            else
            {
                if (BubbleSystem != null && !IsBubbleStartReady)
                {
                    BubbleSystem.Deactivate();
                }

                IsBubbleStartReady = true;
            }

            if (BubbleSystem == null)
            {
                return;
            }

            if (BubbleSystem.IsFinished())
            {
                Effects.RemoveSystem(BubbleSystem);
                BubbleSystem = null;
                return;
            }

            BubbleSystem.MoveTo(BubbleToSimulation, DeltaTime);
            RemoveBubblesAboveWater(BubbleSystem.ListEmitterInstance[0], Simulation.WaterSurfaceZ, DeltaTime);
        }

        /// <summary>
        /// Removes the bubbles of the emitter whose next step would take them to the water's surface or above it, as the original does on its first emitter.
        /// </summary>
        private static void RemoveBubblesAboveWater(SceneryParticleEmitterInstance BubbleEmitter, float WaterSurfaceZ, float DeltaTime)
        {
            for (int P = BubbleEmitter.ListParticle.Count - 1; P >= 0; --P)
            {
                SceneryParticle ActiveBubble = BubbleEmitter.ListParticle[P];
                if (ActiveBubble.Location.Z + ActiveBubble.Velocity.Z * DeltaTime >= WaterSurfaceZ)
                {
                    BubbleEmitter.ListParticle.RemoveAt(P);
                }
            }
        }
    }
}
