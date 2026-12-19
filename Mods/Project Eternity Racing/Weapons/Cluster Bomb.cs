using System.Numerics;
using System.Collections.Generic;
using BepuPhysics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A bomb that flies under gravity and rests on the track, armed when its weapon's fire is released.
    /// An armed bomb explodes when a ship, a magnet or a rocket comes within the mine trigger distance, or once the mine time has passed since its launch.
    /// Its owner sets it off only after the owner buffer time, and the magnets released then can hook the owner at once.
    /// </summary>
    public class ClusterBomb
    {
        public enum ClusterBombStates { OwnerBuffer, Mine, Exploded }

        /// <summary>
        /// A bomb stopped by the track sits this far back along its path, in world units, so that its next path starts above the track.
        /// </summary>
        private const float GroundClearance = 0.01f;

        private readonly ClusterBombSettings Settings;
        public readonly Vehicule BombOwner;
        /// <summary>
        /// In world units.
        /// </summary>
        private readonly Vector3 Gravity;
        public ClusterBombStates State { get; private set; }
        /// <summary>
        /// In world units.
        /// </summary>
        public Vector3 Position { get; private set; }
        /// <summary>
        /// In world units.
        /// </summary>
        public Vector3 Velocity { get; private set; }
        public bool IsArmed { get; private set; }
        /// <summary>
        /// Set when the owner alone was within the mine trigger distance once it could set the bomb off.
        /// </summary>
        public bool IsOwnerTriggered { get; private set; }
        /// <summary>
        /// The time since the launch.
        /// </summary>
        private float LaunchTimer = 0f;

        public ClusterBomb(ClusterBombSettings Settings, Vehicule BombOwner, Vector3 StartPosition, Vector3 StartVelocity)
        {
            this.Settings = Settings;
            this.BombOwner = BombOwner;

            Gravity = ShipSimulationSpace.ToWorldUnits(new Vector3(0f, 0f, ShipWorld.GravityZ));
            State = ClusterBombStates.OwnerBuffer;
            Position = StartPosition;
            Velocity = StartVelocity;
        }

        public void Arm()
        {
            IsArmed = true;
        }

        /// <summary>
        /// The owner buffer ends after its time. From then the mine time is checked, after the trigger distance, against the time since the launch.
        /// </summary>
        public void Update(float DeltaTime, List<RaceProgress> ListRaceProgress, List<Magnet> ListMagnet, List<Rocket> ListRocket, ShipWorld World)
        {
            Fly(DeltaTime, World);

            switch (State)
            {
                case ClusterBombStates.OwnerBuffer:
                    LaunchTimer += DeltaTime;
                    if (LaunchTimer > Settings.OwnerBufferTime)
                    {
                        State = ClusterBombStates.Mine;
                    }

                    if (IsArmed && HasTriggerInRange(ListRaceProgress, ListMagnet, ListRocket, World))
                    {
                        State = ClusterBombStates.Exploded;
                    }
                    break;

                case ClusterBombStates.Mine:
                    LaunchTimer += DeltaTime;
                    if (IsArmed && (HasTriggerInRange(ListRaceProgress, ListMagnet, ListRocket, World) || LaunchTimer >= Settings.MineTime))
                    {
                        State = ClusterBombStates.Exploded;
                    }
                    break;
            }
        }

        /// <summary>
        /// Moves the bomb along its path. A path that reaches the track stops there, and the bomb rests.
        /// </summary>
        private void Fly(float DeltaTime, ShipWorld World)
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
            }
        }

        /// <summary>
        /// Any ship but the owner, any magnet and any rocket within the mine trigger distance sets the bomb off and clears the owner trigger.
        /// The owner sets it off once past its buffer time, which marks the owner trigger.
        /// </summary>
        private bool HasTriggerInRange(List<RaceProgress> ListRaceProgress, List<Magnet> ListMagnet, List<Rocket> ListRocket, ShipWorld World)
        {
            float MineTriggerDistance = Settings.MineTriggerDistance / ShipSimulationSpace.UnitsPerWorldUnit;
            float MineTriggerDistanceSquared = MineTriggerDistance * MineTriggerDistance;

            foreach (RaceProgress ShipProgress in ListRaceProgress)
            {
                Vehicule NearbyShip = ShipProgress.Ship;
                BodyReference ShipBody = World.GetBody(NearbyShip.Simulation.Body);
                if (Vector3.DistanceSquared(ShipBody.Pose.Position, Position) > MineTriggerDistanceSquared)
                {
                    continue;
                }

                if (NearbyShip != BombOwner)
                {
                    IsOwnerTriggered = false;
                    return true;
                }

                if (State == ClusterBombStates.Mine)
                {
                    IsOwnerTriggered = true;
                }
            }

            foreach (Magnet NearbyMagnet in ListMagnet)
            {
                if (Vector3.DistanceSquared(NearbyMagnet.Position, Position) <= MineTriggerDistanceSquared)
                {
                    IsOwnerTriggered = false;
                    return true;
                }
            }

            foreach (Rocket NearbyRocket in ListRocket)
            {
                if (Vector3.DistanceSquared(NearbyRocket.Position, Position) <= MineTriggerDistanceSquared)
                {
                    IsOwnerTriggered = false;
                    return true;
                }
            }

            return IsOwnerTriggered;
        }
    }
}
