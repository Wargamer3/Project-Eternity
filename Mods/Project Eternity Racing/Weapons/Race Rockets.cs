using System;
using System.Numerics;
using System.Collections.Generic;
using BepuPhysics;
using BepuPhysics.Collidables;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The rockets and boost rockets fired during a race, each until it is gone. A hooked rocket waits an ignite delay set by the race difficulty.
    /// </summary>
    public class RaceRockets
    {
        public readonly RocketSettings Settings;
        private readonly ShipWorld World;
        private readonly RaceStandings Standings;
        private readonly float IgniteDelay;
        /// <summary>
        /// The rockets' collision hull, shared by every rocket, and its center from a rocket's origin.
        /// </summary>
        private readonly ConvexHull RocketCollisionHull;
        private readonly Vector3 RocketCollisionHullCenter;
        public readonly List<Rocket> ListRocket;
        public readonly List<BoostRocket> ListBoostRocket;

        public RaceRockets(RocketSettings Settings, ShipWorld World, RaceStandings Standings, BotDifficultyConstants.Difficulties Difficulty)
        {
            this.Settings = Settings;
            this.World = World;
            this.Standings = Standings;

            IgniteDelay = GetIgniteDelay(Settings, Difficulty);
            RocketCollisionHull = World.CreateConvexHull(Rocket.GetListCollisionHullPoint(), out RocketCollisionHullCenter);
            ListRocket = new List<Rocket>();
            ListBoostRocket = new List<BoostRocket>();
        }

        /// <summary>
        /// The original game shortens the delay for its expert and master races only.
        /// </summary>
        private static float GetIgniteDelay(RocketSettings Settings, BotDifficultyConstants.Difficulties Difficulty)
        {
            switch (Difficulty)
            {
                case BotDifficultyConstants.Difficulties.Expert:
                    return Settings.ExpertIgniteDelay;

                case BotDifficultyConstants.Difficulties.Master:
                    return Settings.MasterIgniteDelay;

                default:
                    return Settings.StandardIgniteDelay;
            }
        }

        /// <summary>
        /// The rocket leaves the front of the ship's hull along its nose, at the muzzle velocity on top of the ship's velocity.
        /// </summary>
        public Rocket LaunchRocket(Vehicule RocketOwner)
        {
            BodyReference OwnerBody = World.GetBody(RocketOwner.Simulation.Body);
            Vector3 LocalLaunchAxis = ShipSimulationSpace.ToWorldAxes(Vector3.UnitX);
            float HullHalfLength = MathF.Abs(Vector3.Dot(RocketOwner.Simulation.WorldHullSize, LocalLaunchAxis)) * 0.5f;
            Vector3 LaunchOffset = Vector3.Transform(RocketOwner.Simulation.WorldHullCenter + LocalLaunchAxis * HullHalfLength, OwnerBody.Pose.Orientation);
            Vector3 LaunchDirection = Vector3.Transform(LocalLaunchAxis, OwnerBody.Pose.Orientation);
            Vector3 LaunchVelocity = OwnerBody.Velocity.Linear + LaunchDirection * (Settings.MuzzleVelocity / ShipSimulationSpace.UnitsPerWorldUnit);

            Rocket LaunchedRocket = new Rocket(Settings, RocketOwner, IgniteDelay, RocketCollisionHull, RocketCollisionHullCenter, OwnerBody.Pose.Position + LaunchOffset, LaunchVelocity);
            ListRocket.Add(LaunchedRocket);

            return LaunchedRocket;
        }

        public BoostRocket LaunchBoostRocket(Vehicule RocketOwner)
        {
            BoostRocket LaunchedBoostRocket = new BoostRocket(Settings, RocketOwner);
            ListBoostRocket.Add(LaunchedBoostRocket);

            return LaunchedBoostRocket;
        }

        public bool HasAttachedBoostRocket(Vehicule RocketOwner)
        {
            foreach (BoostRocket ActiveBoostRocket in ListBoostRocket)
            {
                if (ActiveBoostRocket.RocketOwner == RocketOwner)
                {
                    return true;
                }
            }

            return false;
        }

        public void Update(float DeltaTime)
        {
            for (int R = ListRocket.Count - 1; R >= 0; --R)
            {
                Rocket ActiveRocket = ListRocket[R];
                ActiveRocket.Update(DeltaTime, Standings, World);
                if (ActiveRocket.IsFinished)
                {
                    ListRocket.RemoveAt(R);
                }
            }

            for (int B = ListBoostRocket.Count - 1; B >= 0; --B)
            {
                BoostRocket ActiveBoostRocket = ListBoostRocket[B];
                ActiveBoostRocket.Update(DeltaTime, World);
                if (ActiveBoostRocket.IsFinished)
                {
                    ListBoostRocket.RemoveAt(B);
                }
            }
        }
    }
}
