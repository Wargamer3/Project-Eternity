using System.Collections.Generic;
using System.Numerics;
using BepuPhysics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The wrecks of the sploded ships. As in the original, a ship that splodes leaves its broken body where it was two frames earlier,
    /// with the ship's orientation and eight tenths of its velocity and no spin, and the wreck tumbles on as a loose body that collides with the track and the ships.
    /// It stays for the rest of the race. A ship type without a broken body leaves nothing.
    /// As the original's wreck (82D56D40 in the Xbox 360 executable), it shows the ship's broken body where the ship's origin was, and plays there
    /// the ship's explosion once and the ship's damage smoke for the rest of the race, the smoke's spawn and color parameters set to the ship's wreck values.
    /// </summary>
    public class RaceWrecks
    {
        /// <summary>
        /// Share of the ship's velocity the wreck leaves with.
        /// </summary>
        private const float WreckVelocityShare = 0.8f;
        /// <summary>
        /// Frames of the ship's travel the wreck is moved back by.
        /// </summary>
        private const float FramesBack = 2f;

        private readonly ShipWorld World;
        public readonly List<ShipWreck> ListWreck;

        public RaceWrecks(ShipWorld World)
        {
            this.World = World;
            ListWreck = new List<ShipWreck>();
        }

        public void LeaveWreck(Vehicule SplodedShip, float DeltaTime)
        {
            ShipSimulation Simulation = SplodedShip.Simulation;
            WreckConstants Wreck = Simulation.Wreck;
            if (!Wreck.HasWreck)
            {
                return;
            }

            BodyReference ShipBody = World.GetBody(Simulation.Body);
            Quaternion Orientation = ShipBody.Pose.Orientation;
            Vector3 WorldOffset = Vector3.Transform(ShipSimulationSpace.ToWorldUnits(new Vector3(Wreck.ForwardOffset, 0f, Wreck.UpOffset)), Orientation);
            Vector3 WreckCenter = ShipBody.Pose.Position + WorldOffset - ShipBody.Velocity.Linear * DeltaTime * FramesBack;
            Vector3 WorldSize = Vector3.Abs(ShipSimulationSpace.ToWorldUnits(new Vector3(Wreck.Length, Wreck.Width, Wreck.Height)));

            BodyHandle WreckBody = World.AddWreckBody(new RigidPose(WreckCenter, Orientation), WorldSize, Wreck.Mass, ShipBody.Velocity.Linear * WreckVelocityShare);
            Microsoft.Xna.Framework.Vector3 ShipOriginOffset = new Microsoft.Xna.Framework.Vector3(-Wreck.ForwardOffset, 0f, -Wreck.UpOffset);
            ListWreck.Add(new ShipWreck(WreckBody, SplodedShip.EffectSettings, ShipOriginOffset));
        }

        /// <summary>
        /// Shows each new wreck's broken body and starts its explosion and smoke, and moves those of every wreck with it.
        /// </summary>
        public void UpdateEffects(RaceEffects Effects, float DeltaTime)
        {
            foreach (ShipWreck ActiveWreck in ListWreck)
            {
                RigidPose WreckPose = World.GetBody(ActiveWreck.Body).Pose;
                Microsoft.Xna.Framework.Matrix WreckToSimulation = RaceEffects.GetActorToSimulation(WreckPose.Position, WreckPose.Orientation, Microsoft.Xna.Framework.Vector3.One);
                Microsoft.Xna.Framework.Matrix ShipOriginToSimulation = RaceEffects.GetComponentToSimulation(WreckToSimulation, ActiveWreck.ShipOriginOffset, Microsoft.Xna.Framework.Vector3.One);
                if (!ActiveWreck.HasStartedEffects)
                {
                    StartEffects(Effects, ActiveWreck, ShipOriginToSimulation);
                    continue;
                }

                if (ActiveWreck.BrokenBodyInstance != null)
                {
                    RaceEffects.MoveMesh(ActiveWreck.BrokenBodyInstance, ShipOriginToSimulation);
                }

                if (ActiveWreck.ExplosionSystem != null)
                {
                    if (ActiveWreck.ExplosionSystem.IsFinished())
                    {
                        ActiveWreck.ExplosionSystem = null;
                    }
                    else
                    {
                        ActiveWreck.ExplosionSystem.MoveTo(ShipOriginToSimulation, DeltaTime);
                    }
                }

                if (ActiveWreck.SmokeSystem != null)
                {
                    ActiveWreck.SmokeSystem.MoveTo(ShipOriginToSimulation, DeltaTime);
                }
            }
        }

        private static void StartEffects(RaceEffects Effects, ShipWreck StartedWreck, Microsoft.Xna.Framework.Matrix ShipOriginToSimulation)
        {
            ShipEffectSettings Settings = StartedWreck.EffectSettings;
            StartedWreck.HasStartedEffects = true;
            StartedWreck.BrokenBodyInstance = Effects.PlaceMesh(Settings.WreckMesh, ShipOriginToSimulation);
            StartedWreck.ExplosionSystem = Effects.PlaySystem(Settings.ExplosionEffect, ShipOriginToSimulation);
            StartedWreck.SmokeSystem = Effects.StartSystem(Settings.DamageSmokeEffect, ShipOriginToSimulation);
            if (StartedWreck.SmokeSystem == null)
            {
                return;
            }

            if (!string.IsNullOrEmpty(Settings.WreckSmokeSpawnParameter))
            {
                StartedWreck.SmokeSystem.SetParameter(Settings.WreckSmokeSpawnParameter, Settings.WreckSmokeSpawn);
            }

            if (!string.IsNullOrEmpty(Settings.WreckSmokeColorParameter))
            {
                StartedWreck.SmokeSystem.SetParameter(Settings.WreckSmokeColorParameter, Settings.WreckSmokeColor);
            }
        }
    }
}
