using System;
using System.Numerics;
using System.Collections.Generic;
using BepuPhysics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The magnets fired during a race, each until it is gone.
    /// </summary>
    public class RaceMagnets
    {
        public readonly MagnetSettings Settings;
        private readonly ShipWorld World;
        private readonly RaceStandings Standings;
        private readonly Random MagnetRandom;
        public readonly List<Magnet> ListMagnet;

        public RaceMagnets(MagnetSettings Settings, ShipWorld World, RaceStandings Standings)
        {
            this.Settings = Settings;
            this.World = World;
            this.Standings = Standings;

            MagnetRandom = new Random();
            ListMagnet = new List<Magnet>();
        }

        /// <summary>
        /// The owner's magnet launcher sets how many magnets leave together and the yaw each one is turned by around the ship's up.
        /// Fired magnets leave the front of the hull along its nose at the muzzle velocity on top of the ship's velocity.
        /// Mines leave the back of the hull at the drop velocity on top of a share of the ship's velocity.
        /// Each magnet picks at random which of a ship's four weapon points draws it in.
        /// Each magnet draws its attached time with its variation.
        /// </summary>
        public void LaunchMagnets(Vehicule MagnetOwner, bool IsMine, List<Magnet> ListLaunchedMagnet)
        {
            BodyReference OwnerBody = World.GetBody(MagnetOwner.Simulation.Body);
            MagnetLauncherConstants OwnerLauncher = MagnetOwner.Simulation.MagnetLauncher;
            Vector3 LocalLaunchAxis = ShipSimulationSpace.ToWorldAxes(Vector3.UnitX);
            Vector3 OwnerVelocity = OwnerBody.Velocity.Linear;
            float LaunchSpeed = Settings.MuzzleVelocity / ShipSimulationSpace.UnitsPerWorldUnit;
            if (IsMine)
            {
                LocalLaunchAxis = -LocalLaunchAxis;
                OwnerVelocity *= Settings.DropOwnerVelocityMultiplier;
                LaunchSpeed = Settings.DropVelocity / ShipSimulationSpace.UnitsPerWorldUnit;
            }

            float HullHalfLength = MathF.Abs(Vector3.Dot(MagnetOwner.Simulation.WorldHullSize, LocalLaunchAxis)) * 0.5f;
            Vector3 LaunchOffset = Vector3.Transform(MagnetOwner.Simulation.WorldHullCenter + LocalLaunchAxis * HullHalfLength, OwnerBody.Pose.Orientation);
            Vector3 OwnerLaunchDirection = Vector3.Transform(LocalLaunchAxis, OwnerBody.Pose.Orientation);
            Vector3 OwnerUp = Vector3.Transform(ShipSimulationSpace.ToWorldAxes(Vector3.UnitZ), OwnerBody.Pose.Orientation);

            for (int M = 0; M < OwnerLauncher.BurstCount; ++M)
            {
                float SpreadAngle = OwnerLauncher.GetSpreadAngle(M) * MathF.PI / 180f;
                Vector3 LaunchDirection = Vector3.Transform(OwnerLaunchDirection, Quaternion.CreateFromAxisAngle(OwnerUp, SpreadAngle));
                float AttachedTime = Settings.AttachedTime + Settings.AttachedTimeVariation * MagnetRandom.NextSingle();

                int AttractPointIndex = MagnetRandom.Next(ShipSimulation.WeaponPointCount);
                Magnet LaunchedMagnet = new Magnet(Settings, MagnetOwner, IsMine, AttachedTime, AttractPointIndex, OwnerBody.Pose.Position + LaunchOffset, OwnerVelocity + LaunchDirection * LaunchSpeed);
                ListMagnet.Add(LaunchedMagnet);
                ListLaunchedMagnet.Add(LaunchedMagnet);
            }
        }

        /// <summary>
        /// A magnet released by a cluster bomb leaves armed, owned by the bomb's owner. It draws its attached time with its variation and its weapon point.
        /// </summary>
        public void LaunchClusterMagnet(Vehicule MagnetOwner, bool IsOwnerTriggered, Vector3 StartPosition, Vector3 StartVelocity)
        {
            float AttachedTime = Settings.AttachedTime + Settings.AttachedTimeVariation * MagnetRandom.NextSingle();
            int AttractPointIndex = MagnetRandom.Next(ShipSimulation.WeaponPointCount);
            Magnet ReleasedMagnet = new Magnet(Settings, MagnetOwner, false, AttachedTime, AttractPointIndex, StartPosition, StartVelocity);
            ReleasedMagnet.ArmFromCluster(IsOwnerTriggered);
            ListMagnet.Add(ReleasedMagnet);
        }

        public void Update(float DeltaTime)
        {
            for (int M = ListMagnet.Count - 1; M >= 0; --M)
            {
                Magnet ActiveMagnet = ListMagnet[M];
                ActiveMagnet.Update(DeltaTime, Standings, World);
                if (ActiveMagnet.IsFinished)
                {
                    ListMagnet.RemoveAt(M);
                }
            }
        }
    }
}
