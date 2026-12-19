using System;
using System.Numerics;
using System.Collections.Generic;
using BepuPhysics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The cannon balls fired during a race, each until its blast is over. A ball's explosion blows away the smoke screens it reaches.
    /// </summary>
    public class RaceCannonBalls
    {
        public readonly CannonBallSettings Settings;
        private readonly ShipWorld World;
        private readonly RaceStandings Standings;
        private readonly RaceSmokeScreens SmokeScreens;
        private readonly RaceMiniMapBlasts MiniMapBlasts;
        public readonly List<CannonBall> ListCannonBall;

        public RaceCannonBalls(CannonBallSettings Settings, ShipWorld World, RaceStandings Standings, RaceSmokeScreens SmokeScreens, RaceMiniMapBlasts MiniMapBlasts)
        {
            this.Settings = Settings;
            this.World = World;
            this.Standings = Standings;
            this.SmokeScreens = SmokeScreens;
            this.MiniMapBlasts = MiniMapBlasts;

            ListCannonBall = new List<CannonBall>();
        }

        /// <summary>
        /// The ball leaves the front of the ship's hull along its nose, at the muzzle velocity on top of the ship's velocity.
        /// The muzzle velocity is in simulation units.
        /// </summary>
        public void LaunchCannonBall(Vehicule CannonBallOwner, float MuzzleVelocity)
        {
            BodyReference OwnerBody = World.GetBody(CannonBallOwner.Simulation.Body);
            Vector3 LocalLaunchAxis = ShipSimulationSpace.ToWorldAxes(Vector3.UnitX);
            float HullHalfLength = MathF.Abs(Vector3.Dot(CannonBallOwner.Simulation.WorldHullSize, LocalLaunchAxis)) * 0.5f;
            Vector3 LaunchOffset = Vector3.Transform(CannonBallOwner.Simulation.WorldHullCenter + LocalLaunchAxis * HullHalfLength, OwnerBody.Pose.Orientation);
            Vector3 LaunchDirection = Vector3.Transform(LocalLaunchAxis, OwnerBody.Pose.Orientation);
            Vector3 LaunchVelocity = OwnerBody.Velocity.Linear + LaunchDirection * (MuzzleVelocity / ShipSimulationSpace.UnitsPerWorldUnit);

            ListCannonBall.Add(new CannonBall(Settings, CannonBallOwner, OwnerBody.Pose.Position + LaunchOffset, LaunchVelocity));
        }

        public void Update(float DeltaTime)
        {
            for (int C = ListCannonBall.Count - 1; C >= 0; --C)
            {
                CannonBall ActiveCannonBall = ListCannonBall[C];
                CannonBall.CannonBallStates PreviousState = ActiveCannonBall.State;
                ActiveCannonBall.Update(DeltaTime, Standings, World);
                if (PreviousState != CannonBall.CannonBallStates.Blasting && ActiveCannonBall.State == CannonBall.CannonBallStates.Blasting)
                {
                    SmokeScreens.PushSmokeFromBlast(ActiveCannonBall.BlastCenter);
                    MiniMapBlasts.AddAirBlast(ActiveCannonBall.BlastCenter);
                }

                if (ActiveCannonBall.IsFinished)
                {
                    ListCannonBall.RemoveAt(C);
                }
            }
        }
    }
}
