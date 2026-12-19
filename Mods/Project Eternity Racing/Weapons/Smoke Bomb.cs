using System.Numerics;
using System.Collections.Generic;
using BepuPhysics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A bomb that flies under gravity and smokes when it touches the track or a ship other than its owner.
    /// A bomb that touches nothing during its flight time goes away without smoke. A smoking bomb rests on the track for its smoking time.
    /// The cloud it leaves is a smoke screen of its own. While it smokes, its owner earns combat points once for each other ship that comes near it.
    /// </summary>
    public class SmokeBomb
    {
        public enum SmokeBombStates { Flying, Smoking, Finished }

        /// <summary>
        /// A bomb stopped by the track sits this far back along its path, in world units, so that its next path starts above the track.
        /// </summary>
        private const float GroundClearance = 0.01f;

        private readonly SmokeScreenSettings Settings;
        public readonly Vehicule BombOwner;
        /// <summary>
        /// In world units.
        /// </summary>
        private readonly Vector3 Gravity;
        public SmokeBombStates State { get; private set; }
        /// <summary>
        /// In world units.
        /// </summary>
        public Vector3 Position { get; private set; }
        /// <summary>
        /// In world units.
        /// </summary>
        private Vector3 Velocity;
        /// <summary>
        /// The time since the launch, then since the smoke started.
        /// </summary>
        private float StateTimer = 0f;
        /// <summary>
        /// The ships that earned the owner combat points by coming near this bomb's smoke.
        /// </summary>
        private readonly List<Vehicule> ListSmokedShip;

        public SmokeBomb(SmokeScreenSettings Settings, Vehicule BombOwner, Vector3 StartPosition, Vector3 StartVelocity)
        {
            this.Settings = Settings;
            this.BombOwner = BombOwner;

            Gravity = ShipSimulationSpace.ToWorldUnits(new Vector3(0f, 0f, ShipWorld.GravityZ));
            State = SmokeBombStates.Flying;
            Position = StartPosition;
            Velocity = StartVelocity;
            ListSmokedShip = new List<Vehicule>();
        }

        public void StartSmoking()
        {
            State = SmokeBombStates.Smoking;
            StateTimer = 0f;
        }

        public void Update(float DeltaTime, RaceStandings Standings, ShipWorld World)
        {
            StateTimer += DeltaTime;

            switch (State)
            {
                case SmokeBombStates.Flying:
                    if (Fly(DeltaTime, World) || HasTouchedShip(Standings, World))
                    {
                        StartSmoking();
                    }
                    else if (StateTimer > Settings.FlightTime)
                    {
                        State = SmokeBombStates.Finished;
                    }
                    break;

                case SmokeBombStates.Smoking:
                    Fly(DeltaTime, World);
                    CreditSmokedShips(Standings);
                    if (StateTimer >= Settings.SmokingTime)
                    {
                        State = SmokeBombStates.Finished;
                    }
                    break;
            }
        }

        /// <summary>
        /// Moves the bomb along its path. True when the path reached the track, the bomb then rests there.
        /// </summary>
        private bool Fly(float DeltaTime, ShipWorld World)
        {
            Vector3 PreviousPosition = Position;
            Velocity += Gravity * DeltaTime;
            Position += Velocity * DeltaTime;

            Vector3 Path = Position - PreviousPosition;
            float PathLength = Path.Length();
            Vector3 GroundPosition;
            if (PathLength > 0f && World.CastGroundRay(PreviousPosition, Path / PathLength, PathLength, out GroundPosition))
            {
                Position = GroundPosition - Path / PathLength * GroundClearance;
                Velocity = Vector3.Zero;

                return true;
            }

            return false;
        }

        /// <summary>
        /// Kinematic ships, from a reset's teleport to its end, are not counted.
        /// </summary>
        private void CreditSmokedShips(RaceStandings Standings)
        {
            Vector3 SimulationPosition = ShipSimulationSpace.ToSimulationUnits(Position);
            foreach (RaceProgress ShipProgress in Standings.ListRaceProgress)
            {
                Vehicule SmokedShip = ShipProgress.Ship;
                if (SmokedShip == BombOwner || SmokedShip.Simulation.IsKinematic() || ListSmokedShip.Contains(SmokedShip))
                {
                    continue;
                }

                if (Vector3.DistanceSquared(SmokedShip.Simulation.PhysicsState.Position, SimulationPosition) <= Settings.SmokingRadiusSquared)
                {
                    ListSmokedShip.Add(SmokedShip);
                    Standings.AddWeaponHit(BombOwner, SmokedShip, RacingWeapon.WeaponTypes.SmokeScreen, Settings.CombatPoints);
                }
            }
        }

        /// <summary>
        /// The bomb touches a ship other than its owner when it is inside the ship's hull box.
        /// </summary>
        private bool HasTouchedShip(RaceStandings Standings, ShipWorld World)
        {
            foreach (RaceProgress ShipProgress in Standings.ListRaceProgress)
            {
                Vehicule TouchedShip = ShipProgress.Ship;
                if (TouchedShip == BombOwner)
                {
                    continue;
                }

                BodyReference TouchedBody = World.GetBody(TouchedShip.Simulation.Body);
                Vector3 HullOffset = Vector3.Transform(Position - TouchedBody.Pose.Position, Quaternion.Conjugate(TouchedBody.Pose.Orientation)) - TouchedShip.Simulation.WorldHullCenter;
                Vector3 HullHalfSize = TouchedShip.Simulation.WorldHullSize * 0.5f;
                Vector3 OutsideOffset = Vector3.Abs(HullOffset) - HullHalfSize;
                if (OutsideOffset.X <= 0f && OutsideOffset.Y <= 0f && OutsideOffset.Z <= 0f)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
