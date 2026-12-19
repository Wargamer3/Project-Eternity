using Microsoft.Xna.Framework;
using ProjectEternity.Core.Scenery;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A rocket's mesh, thruster and trails in the race effects, as the original's rocket shows them (0x82C4D418 builds them, 0x82C4D330 launches,
    /// 0x82C4D0F0 hooks, 0x82C4C3D0 thrusts). The trail starts with the launch and stops when the rocket hooks a ship, which starts the boost trail;
    /// the boost trail stops with the ramp down. The thruster shows while it has a size, and its glow loses a unit per second of the ramp up.
    /// A stopped trail lets its particles live out their lives.
    /// </summary>
    public class RocketEffect
    {
        private readonly RocketSettings Settings;
        private readonly SceneryInstance RocketMeshInstance;
        private SceneryInstance ThrusterMeshInstance;
        private SceneryParticleSystem TrailSystem;
        private SceneryParticleSystem BoostSystem;
        private bool HasStartedBoost;
        private float ThrusterGlowStrength;

        public RocketEffect(RocketSettings Settings, Rocket EffectRocket, RaceEffects Effects)
        {
            this.Settings = Settings;

            Matrix RocketToSimulation = GetRocketToSimulation(EffectRocket);
            RocketMeshInstance = Effects.PlaceMesh(Settings.RocketMesh, RocketToSimulation);
            TrailSystem = Effects.StartSystem(Settings.TrailEffect, GetSocketToSimulation(RocketToSimulation, Vector3.One));
            HasStartedBoost = false;
            ThrusterGlowStrength = Settings.ThrusterGlowStrength;
        }

        public void Update(Rocket EffectRocket, RaceEffects Effects, float DeltaTime)
        {
            Matrix RocketToSimulation = GetRocketToSimulation(EffectRocket);
            if (RocketMeshInstance != null)
            {
                RaceEffects.MoveMesh(RocketMeshInstance, RocketToSimulation);
            }

            if (TrailSystem != null && EffectRocket.State != Rocket.RocketStates.Flying)
            {
                Effects.ReleaseSystem(TrailSystem);
                TrailSystem = null;
            }

            if (!HasStartedBoost && EffectRocket.State == Rocket.RocketStates.Attached)
            {
                HasStartedBoost = true;
                BoostSystem = Effects.StartSystem(Settings.BoostEffect, GetSocketToSimulation(RocketToSimulation, new Vector3(Settings.BoostEffectScale)));
            }

            if (BoostSystem != null && (EffectRocket.State != Rocket.RocketStates.Attached || EffectRocket.ThrustState == Rocket.ThrustStates.RampingDown
                || EffectRocket.ThrustState == Rocket.ThrustStates.Spent))
            {
                Effects.ReleaseSystem(BoostSystem);
                BoostSystem = null;
            }

            if (TrailSystem != null)
            {
                TrailSystem.MoveTo(GetSocketToSimulation(RocketToSimulation, Vector3.One), DeltaTime);
            }

            if (BoostSystem != null)
            {
                BoostSystem.MoveTo(GetSocketToSimulation(RocketToSimulation, new Vector3(Settings.BoostEffectScale)), DeltaTime);
            }

            UpdateThruster(EffectRocket, Effects, RocketToSimulation);
        }

        /// <summary>
        /// The thruster takes its size on all its axes, squeezed on the rocket's right.
        /// </summary>
        private void UpdateThruster(Rocket EffectRocket, RaceEffects Effects, Matrix RocketToSimulation)
        {
            if (EffectRocket.ThrustState == Rocket.ThrustStates.RampingUp)
            {
                ThrusterGlowStrength = Settings.ThrusterGlowStrength - EffectRocket.ThrustTimer;
            }

            if (EffectRocket.State != Rocket.RocketStates.Attached || EffectRocket.ThrusterSize <= 0f)
            {
                RemoveThruster(Effects);
                return;
            }

            Vector3 ThrusterScale = new Vector3(EffectRocket.ThrusterSize, EffectRocket.ThrusterSize * Settings.ThrusterScaleY, EffectRocket.ThrusterSize);
            Matrix ThrusterToSimulation = GetSocketToSimulation(RocketToSimulation, ThrusterScale);
            if (ThrusterMeshInstance == null)
            {
                ThrusterMeshInstance = Effects.PlaceMesh(Settings.ThrusterMesh, ThrusterToSimulation);
                if (ThrusterMeshInstance == null)
                {
                    return;
                }
            }

            RaceEffects.MoveMesh(ThrusterMeshInstance, ThrusterToSimulation);
            ThrusterMeshInstance.SetMaterialParameter(Settings.ThrusterGlowParameter, new Vector4(Settings.ThrusterGlowColour, ThrusterGlowStrength));
        }

        private void RemoveThruster(RaceEffects Effects)
        {
            if (ThrusterMeshInstance != null)
            {
                Effects.RemoveMesh(ThrusterMeshInstance);
                ThrusterMeshInstance = null;
            }
        }

        /// <summary>
        /// Takes the rocket's meshes away and lets its trails die out.
        /// </summary>
        public void Remove(RaceEffects Effects)
        {
            if (RocketMeshInstance != null)
            {
                Effects.RemoveMesh(RocketMeshInstance);
            }

            RemoveThruster(Effects);
            if (TrailSystem != null)
            {
                Effects.ReleaseSystem(TrailSystem);
                TrailSystem = null;
            }

            if (BoostSystem != null)
            {
                Effects.ReleaseSystem(BoostSystem);
                BoostSystem = null;
            }
        }

        private Matrix GetRocketToSimulation(Rocket EffectRocket)
        {
            return RaceEffects.GetActorToSimulation(EffectRocket.Position, EffectRocket.Direction, new Vector3(Settings.DrawScale));
        }

        private Matrix GetSocketToSimulation(Matrix RocketToSimulation, Vector3 ComponentScale)
        {
            return RaceEffects.GetComponentToSimulation(RocketToSimulation, Settings.ThrusterSocket, ComponentScale);
        }
    }
}
