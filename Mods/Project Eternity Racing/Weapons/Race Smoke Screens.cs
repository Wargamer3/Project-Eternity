using System;
using System.Numerics;
using System.Collections.Generic;
using BepuPhysics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The smoke bombs fired during a race and the smoke screens they leave. Each update marks the ships inside a smoke screen;
    /// a bot there takes no combat actions.
    /// </summary>
    public class RaceSmokeScreens
    {
        public readonly SmokeScreenSettings Settings;
        private readonly ShipWorld World;
        private readonly RaceStandings Standings;
        private readonly Random SmokeRandom;
        private readonly RaceMiniMapBlasts MiniMapBlasts;
        public readonly List<SmokeBomb> ListSmokeBomb;
        public readonly List<SmokeScreen> ListSmokeScreen;

        public RaceSmokeScreens(SmokeScreenSettings Settings, ShipWorld World, RaceStandings Standings, RaceMiniMapBlasts MiniMapBlasts)
        {
            this.Settings = Settings;
            this.World = World;
            this.Standings = Standings;
            this.MiniMapBlasts = MiniMapBlasts;

            SmokeRandom = new Random();
            ListSmokeBomb = new List<SmokeBomb>();
            ListSmokeScreen = new List<SmokeScreen>();
        }

        /// <summary>
        /// The bomb leaves the front of the hull along its nose at the muzzle velocity on top of the ship's velocity.
        /// </summary>
        public void LaunchSmokeBomb(Vehicule BombOwner)
        {
            BodyReference OwnerBody = World.GetBody(BombOwner.Simulation.Body);
            Vector3 LocalLaunchAxis = ShipSimulationSpace.ToWorldAxes(Vector3.UnitX);
            float HullHalfLength = MathF.Abs(Vector3.Dot(BombOwner.Simulation.WorldHullSize, LocalLaunchAxis)) * 0.5f;
            Vector3 LaunchOffset = Vector3.Transform(BombOwner.Simulation.WorldHullCenter + LocalLaunchAxis * HullHalfLength, OwnerBody.Pose.Orientation);
            Vector3 LaunchDirection = Vector3.Transform(LocalLaunchAxis, OwnerBody.Pose.Orientation);
            Vector3 LaunchVelocity = OwnerBody.Velocity.Linear + LaunchDirection * (Settings.MuzzleVelocity / ShipSimulationSpace.UnitsPerWorldUnit);

            ListSmokeBomb.Add(new SmokeBomb(Settings, BombOwner, OwnerBody.Pose.Position + LaunchOffset, LaunchVelocity));
        }

        /// <summary>
        /// The bomb takes the ship's place and velocity and smokes at once.
        /// </summary>
        public void DropSmokeBomb(Vehicule BombOwner)
        {
            BodyReference OwnerBody = World.GetBody(BombOwner.Simulation.Body);
            SmokeBomb DroppedBomb = new SmokeBomb(Settings, BombOwner, OwnerBody.Pose.Position, OwnerBody.Velocity.Linear);
            DroppedBomb.StartSmoking();
            ListSmokeBomb.Add(DroppedBomb);
            AddSmokeScreen(DroppedBomb);
        }

        /// <summary>
        /// Pushes the particles of each smoke screen whose radius reaches the blast, in simulation units.
        /// </summary>
        public void PushSmokeFromBlast(Vector3 BlastLocation)
        {
            foreach (SmokeScreen BlastedSmokeScreen in ListSmokeScreen)
            {
                BlastedSmokeScreen.PushFromBlast(BlastLocation);
            }
        }

        public void Update(float DeltaTime)
        {
            for (int B = ListSmokeBomb.Count - 1; B >= 0; --B)
            {
                SmokeBomb ActiveSmokeBomb = ListSmokeBomb[B];
                SmokeBomb.SmokeBombStates PreviousState = ActiveSmokeBomb.State;
                ActiveSmokeBomb.Update(DeltaTime, Standings, World);
                if (PreviousState == SmokeBomb.SmokeBombStates.Flying && ActiveSmokeBomb.State == SmokeBomb.SmokeBombStates.Smoking)
                {
                    AddSmokeScreen(ActiveSmokeBomb);
                }
                else if (ActiveSmokeBomb.State == SmokeBomb.SmokeBombStates.Finished)
                {
                    ListSmokeBomb.RemoveAt(B);
                }
            }

            for (int S = ListSmokeScreen.Count - 1; S >= 0; --S)
            {
                SmokeScreen ActiveSmokeScreen = ListSmokeScreen[S];
                ActiveSmokeScreen.Update(DeltaTime);
                if (ActiveSmokeScreen.IsFinished)
                {
                    ListSmokeScreen.RemoveAt(S);
                }
            }

            foreach (RaceProgress ShipProgress in Standings.ListRaceProgress)
            {
                Vehicule Ship = ShipProgress.Ship;
                Ship.IsInSmoke = IsInAnySmoke(Ship.Simulation.PhysicsState.Position);
            }
        }

        private void AddSmokeScreen(SmokeBomb SmokingBomb)
        {
            Vector3 SmokeLocation = ShipSimulationSpace.ToSimulationUnits(SmokingBomb.Position);
            ListSmokeScreen.Add(new SmokeScreen(SmokeLocation, SmokeRandom));
            MiniMapBlasts.AddSmoke(SmokeLocation);
        }

        private bool IsInAnySmoke(Vector3 ShipPosition)
        {
            foreach (SmokeScreen NearbySmokeScreen in ListSmokeScreen)
            {
                if (NearbySmokeScreen.IsInSmoke(ShipPosition))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
