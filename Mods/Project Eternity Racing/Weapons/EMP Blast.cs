using System;
using System.Numerics;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A sphere that grows around the ship that fired it, in simulation units, and stays centered on it for the blast time.
    /// The radius grows along the blast curve. The time a ship caught in it is shut down for shrinks along the disable curve,
    /// and the blast fades along the opacity curve.
    /// </summary>
    public class EMPBlast
    {
        private readonly EMPSettings Settings;
        public readonly Vehicule EMPOwner;
        public Vector3 Location { get; private set; }
        public float BlastRadius { get; private set; }
        public float VehicleDisableTime { get; private set; }
        public float Opacity { get; private set; }
        public bool IsFinished { get; private set; }
        private float BlastTimer = 0f;
        /// <summary>
        /// The ships the blast has shut down, each earning its owner combat points the first time.
        /// </summary>
        public readonly List<Vehicule> ListHitShip;

        public EMPBlast(EMPSettings Settings, Vehicule EMPOwner)
        {
            this.Settings = Settings;
            this.EMPOwner = EMPOwner;

            Location = EMPOwner.Simulation.PhysicsState.Position;
            Opacity = 1f;
            ListHitShip = new List<Vehicule>();
        }

        public void Update(float DeltaTime)
        {
            BlastTimer += DeltaTime;
            if (BlastTimer >= Settings.BlastTime)
            {
                IsFinished = true;
                return;
            }

            Location = EMPOwner.Simulation.PhysicsState.Position;
            float BlastProgress = BlastTimer / Settings.BlastTime;
            BlastRadius = Settings.FinalBlastRadius * MathF.Pow(BlastProgress, Settings.BlastCurvePower);
            float DisableTimeRange = Settings.MaxVehicleDisableTime - Settings.MinVehicleDisableTime;
            VehicleDisableTime = Settings.MinVehicleDisableTime + DisableTimeRange * (1f - MathF.Pow(BlastProgress, Settings.VehicleDisableCurvePower));
            Opacity = 1f - MathF.Pow(BlastProgress, Settings.OpacityCurvePower);
        }

        /// <summary>
        /// The position is in simulation units.
        /// </summary>
        public bool IsInBlast(Vector3 Position)
        {
            return Vector3.DistanceSquared(Location, Position) <= BlastRadius * BlastRadius;
        }
    }
}
