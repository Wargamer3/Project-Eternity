using System;
using System.Numerics;
using System.Collections.Generic;
using BepuPhysics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The cluster bombs fired during a race, each until it explodes into magnets.
    /// </summary>
    public class RaceClusterBombs
    {
        /// <summary>
        /// The released magnets start this far from the bomb's center, in simulation units, and leave at the cluster velocity times the speed multiplier.
        /// </summary>
        private const float ClusterMagnetOffset = 90f;
        private const float ClusterMagnetSpeedMultiplier = 1.5f;
        /// <summary>
        /// Spacing of the original game's spiral of release directions.
        /// </summary>
        private const float ClusterSpiralStep = 3.6f;

        public readonly ClusterBombSettings Settings;
        private readonly ShipWorld World;
        private readonly RaceStandings Standings;
        private readonly RaceMagnets Magnets;
        private readonly RaceRockets Rockets;
        public readonly List<ClusterBomb> ListClusterBomb;

        public RaceClusterBombs(ClusterBombSettings Settings, ShipWorld World, RaceStandings Standings, RaceMagnets Magnets, RaceRockets Rockets)
        {
            this.Settings = Settings;
            this.World = World;
            this.Standings = Standings;
            this.Magnets = Magnets;
            this.Rockets = Rockets;

            ListClusterBomb = new List<ClusterBomb>();
        }

        /// <summary>
        /// A fired bomb leaves the front of the hull along its nose at the muzzle velocity on top of the ship's velocity.
        /// A dropped bomb leaves the back of the hull at the drop velocity on top of a share of the ship's velocity.
        /// </summary>
        public ClusterBomb LaunchClusterBomb(Vehicule BombOwner, bool IsMine)
        {
            BodyReference OwnerBody = World.GetBody(BombOwner.Simulation.Body);
            Vector3 LocalLaunchAxis = ShipSimulationSpace.ToWorldAxes(Vector3.UnitX);
            Vector3 OwnerVelocity = OwnerBody.Velocity.Linear;
            float LaunchSpeed = Settings.MuzzleVelocity / ShipSimulationSpace.UnitsPerWorldUnit;
            if (IsMine)
            {
                LocalLaunchAxis = -LocalLaunchAxis;
                OwnerVelocity *= Settings.DropOwnerVelocityMultiplier;
                LaunchSpeed = Settings.DropVelocity / ShipSimulationSpace.UnitsPerWorldUnit;
            }

            float HullHalfLength = MathF.Abs(Vector3.Dot(BombOwner.Simulation.WorldHullSize, LocalLaunchAxis)) * 0.5f;
            Vector3 LaunchOffset = Vector3.Transform(BombOwner.Simulation.WorldHullCenter + LocalLaunchAxis * HullHalfLength, OwnerBody.Pose.Orientation);
            Vector3 LaunchDirection = Vector3.Transform(LocalLaunchAxis, OwnerBody.Pose.Orientation);

            ClusterBomb LaunchedBomb = new ClusterBomb(Settings, BombOwner, OwnerBody.Pose.Position + LaunchOffset, OwnerVelocity + LaunchDirection * LaunchSpeed);
            ListClusterBomb.Add(LaunchedBomb);

            return LaunchedBomb;
        }

        public void Update(float DeltaTime)
        {
            for (int C = ListClusterBomb.Count - 1; C >= 0; --C)
            {
                ClusterBomb ActiveClusterBomb = ListClusterBomb[C];
                ActiveClusterBomb.Update(DeltaTime, Standings.ListRaceProgress, Magnets.ListMagnet, Rockets.ListRocket, World);
                if (ActiveClusterBomb.State == ClusterBomb.ClusterBombStates.Exploded)
                {
                    ReleaseMagnets(ActiveClusterBomb);
                    ListClusterBomb.RemoveAt(C);
                }
            }
        }

        /// <summary>
        /// The owner's magnet launcher sets how many magnets the bomb releases. Each leaves along its own direction of the spiral
        /// from a little off the bomb's center, on top of the bomb's velocity.
        /// </summary>
        private void ReleaseMagnets(ClusterBomb ExplodedBomb)
        {
            int ClusterMagnetCount = ExplodedBomb.BombOwner.Simulation.MagnetLauncher.ClusterMagnetCount;
            float MagnetOffset = ClusterMagnetOffset / ShipSimulationSpace.UnitsPerWorldUnit;
            float MagnetSpeed = Settings.ClusterVelocity * ClusterMagnetSpeedMultiplier / ShipSimulationSpace.UnitsPerWorldUnit;
            List<Vector3> ListReleaseDirection = GetReleaseDirections(ClusterMagnetCount);

            foreach (Vector3 ReleaseDirection in ListReleaseDirection)
            {
                Vector3 StartPosition = ExplodedBomb.Position + ReleaseDirection * MagnetOffset;
                Vector3 StartVelocity = ExplodedBomb.Velocity + ReleaseDirection * MagnetSpeed;
                Magnets.LaunchClusterMagnet(ExplodedBomb.BombOwner, ExplodedBomb.IsOwnerTriggered, StartPosition, StartVelocity);
            }
        }

        /// <summary>
        /// The original game's spiral, on the world axes: each magnet's height h steps evenly from -1, and its spiral angle grows by
        /// the spiral step over the root of (count + 1)(1 - h^2), wrapped to a turn. The angle of h's arc cosine turns around the up axis
        /// while the spiral angle leans from it. The original computes h^2 through a logarithm, which fails below zero; h * h is used here.
        /// </summary>
        private static List<Vector3> GetReleaseDirections(int ClusterMagnetCount)
        {
            List<Vector3> ListReleaseDirection = new List<Vector3>();
            float SpiralAngle = 0f;

            for (int M = 0; M < ClusterMagnetCount; ++M)
            {
                float Height = Math.Clamp(M * 2f / ClusterMagnetCount - 1f, -1f, 1f);
                float TurnAngle = MathF.Acos(Height);
                if (M > 0)
                {
                    SpiralAngle = (SpiralAngle + ClusterSpiralStep / MathF.Sqrt((ClusterMagnetCount + 1) * (1f - Height * Height))) % (MathF.PI * 2f);
                }

                Vector3 SimulationDirection = new Vector3(MathF.Sin(SpiralAngle) * MathF.Cos(TurnAngle), MathF.Sin(SpiralAngle) * MathF.Sin(TurnAngle), MathF.Cos(SpiralAngle));
                ListReleaseDirection.Add(ShipSimulationSpace.ToWorldAxes(SimulationDirection));
            }

            return ListReleaseDirection;
        }
    }
}
