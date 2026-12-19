using Microsoft.Xna.Framework;
using BepuPhysics;
using ProjectEternity.Core.Scenery;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A boost rocket's mesh, thruster and boost trail in the race effects, with the rocket's look. The original fixes it at the weapon's alternate socket;
    /// it sits behind the owner's hull, its front against the back of the hull, along the nose. The boost trail plays while it pushes and the thruster
    /// shows while it has a size, its glow losing a unit per second of the ramp up.
    /// </summary>
    public class BoostRocketEffect
    {
        private readonly RocketSettings Settings;
        /// <summary>
        /// From the rocket's origin to its front, in world units.
        /// </summary>
        private readonly float RocketFrontLength;
        private readonly SceneryInstance RocketMeshInstance;
        private SceneryInstance ThrusterMeshInstance;
        private SceneryParticleSystem BoostSystem;
        private float ThrusterGlowStrength;

        public BoostRocketEffect(RocketSettings Settings, BoostRocket EffectRocket, RaceEffects Effects)
        {
            this.Settings = Settings;

            RocketFrontLength = 0f;
            foreach (System.Numerics.Vector3 CollisionHullPoint in Rocket.GetListCollisionHullPoint())
            {
                RocketFrontLength = System.MathF.Max(RocketFrontLength, CollisionHullPoint.X);
            }

            Matrix RocketToSimulation = GetRocketToSimulation(EffectRocket);
            RocketMeshInstance = Effects.PlaceMesh(Settings.RocketMesh, RocketToSimulation);
            BoostSystem = Effects.StartSystem(Settings.BoostEffect, GetSocketToSimulation(RocketToSimulation, new Vector3(Settings.BoostEffectScale)));
            ThrusterGlowStrength = Settings.ThrusterGlowStrength;
        }

        public void Update(BoostRocket EffectRocket, RaceEffects Effects, float DeltaTime)
        {
            Matrix RocketToSimulation = GetRocketToSimulation(EffectRocket);
            if (RocketMeshInstance != null)
            {
                RaceEffects.MoveMesh(RocketMeshInstance, RocketToSimulation);
            }

            bool IsPushing = EffectRocket.State == BoostRocket.BoostRocketStates.RampUp || EffectRocket.State == BoostRocket.BoostRocketStates.FullThrust;
            if (BoostSystem != null && !IsPushing)
            {
                Effects.ReleaseSystem(BoostSystem);
                BoostSystem = null;
            }
            else if (BoostSystem == null && IsPushing)
            {
                BoostSystem = Effects.StartSystem(Settings.BoostEffect, GetSocketToSimulation(RocketToSimulation, new Vector3(Settings.BoostEffectScale)));
            }

            if (BoostSystem != null)
            {
                BoostSystem.MoveTo(GetSocketToSimulation(RocketToSimulation, new Vector3(Settings.BoostEffectScale)), DeltaTime);
            }

            if (EffectRocket.State == BoostRocket.BoostRocketStates.RampUp)
            {
                ThrusterGlowStrength = Settings.ThrusterGlowStrength - EffectRocket.BoostTimer;
            }

            UpdateThruster(EffectRocket, Effects, RocketToSimulation);
        }

        private void UpdateThruster(BoostRocket EffectRocket, RaceEffects Effects, Matrix RocketToSimulation)
        {
            if (EffectRocket.ThrusterScale <= 0f)
            {
                RemoveThruster(Effects);
                return;
            }

            Vector3 ThrusterScale = new Vector3(EffectRocket.ThrusterScale, EffectRocket.ThrusterScale * Settings.ThrusterScaleY, EffectRocket.ThrusterScale);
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

        public void Remove(RaceEffects Effects)
        {
            if (RocketMeshInstance != null)
            {
                Effects.RemoveMesh(RocketMeshInstance);
            }

            RemoveThruster(Effects);
            if (BoostSystem != null)
            {
                Effects.ReleaseSystem(BoostSystem);
                BoostSystem = null;
            }
        }

        private Matrix GetRocketToSimulation(BoostRocket EffectRocket)
        {
            RigidPose OwnerPose = EffectRocket.RocketOwner.Simulation.GetBodyPose();
            ShipSimulation OwnerSimulation = EffectRocket.RocketOwner.Simulation;
            System.Numerics.Vector3 LocalNoseAxis = ShipSimulationSpace.ToWorldAxes(System.Numerics.Vector3.UnitX);
            float HullHalfLength = System.MathF.Abs(System.Numerics.Vector3.Dot(OwnerSimulation.WorldHullSize, LocalNoseAxis)) * 0.5f;
            System.Numerics.Vector3 LocalOrigin = OwnerSimulation.WorldHullCenter - LocalNoseAxis * (HullHalfLength + RocketFrontLength);
            System.Numerics.Vector3 WorldOrigin = OwnerPose.Position + System.Numerics.Vector3.Transform(LocalOrigin, OwnerPose.Orientation);
            System.Numerics.Vector3 WorldNose = System.Numerics.Vector3.Transform(LocalNoseAxis, OwnerPose.Orientation);
            return RaceEffects.GetActorToSimulation(WorldOrigin, WorldNose, new Vector3(Settings.DrawScale));
        }

        private Matrix GetSocketToSimulation(Matrix RocketToSimulation, Vector3 ComponentScale)
        {
            return RaceEffects.GetComponentToSimulation(RocketToSimulation, Settings.ThrusterSocket, ComponentScale);
        }
    }
}
