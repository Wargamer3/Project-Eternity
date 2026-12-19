using System;
using System.Numerics;
using System.Collections.Generic;
using BepuPhysics;
using BepuPhysics.Collidables;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A rocket that flies under gravity, pointing the way it was launched, and hooks the first ship its collision hull touches, then ignites and pushes that ship along its own direction.
    /// Its collision hull is the original's convex of twelve points, held at the rocket's root bone, turned a quarter around its length, and drawn at a scale of 0.4;
    /// it is swept against the ships' hulls and the track. On the track it bounces and slides as the original's rigid body with the engine's default material,
    /// and keeps flying. The original sets the rocket's rotation only at its launch; only contacts could turn it, and here they do not. It cannot hook its owner during the owner buffer time, nor a ship that takes no projectile. It falls dead once it has flown the idle time.
    /// Once armed, which its weapon does when fire is released, every ship within the magnet range draws it in: the rocket loses part of its velocity
    /// and speeds up toward the ship, both more strongly closer to the ship. Its owner draws it only after a delay and a ramp,
    /// and a rocket moving away from a ship is drawn in only as far as the rear ramp allows.
    /// A hooked rocket waits the ignite delay, ramps its thrust up over a second, thrusts until the thrust time from the ignition has passed,
    /// ramps down and stays spent until it lets go of the ship. A rocket that lets go falls dead and disappears after the dead time.
    /// </summary>
    public class Rocket
    {
        public enum RocketStates { Flying, Attached, Dead, Finished }

        public enum ThrustStates { Igniting, RampingUp, Thrusting, RampingDown, Spent }

        /// <summary>
        /// The original game drives the push by the size of the rocket's thruster: it starts at this size when the thrust ramps up
        /// and loses one per second of ramp. A quarter of the size is the thrust amount.
        /// </summary>
        private const float MaxThrusterSize = 5f;
        private const float ThrusterSizeToThrustAmount = 0.25f;
        private const float ThrustRampTime = 1f;
        /// <summary>
        /// The ramp down takes the ramp time so far times the max size off the thruster once per frame of the original game.
        /// Its tick rate is smoothed between 22 and 62 frames per second; 30 is assumed.
        /// </summary>
        private const float RampDownFramesPerSecond = 30f;
        /// <summary>
        /// The owner draws its own rocket in after this delay, over the ramp time. A rocket moving away from a ship is drawn in over the rear ramp time.
        /// </summary>
        private const float OwnerMagnetDelay = 1f;
        private const float OwnerMagnetRampTime = 2f;
        private const float RearMagnetRampTime = 0.5f;
        /// <summary>
        /// Speed toward a ship the magnet draws the rocket to, in world units per second. A ship moving away from the rocket raises it to its own speed
        /// plus the chase margin, fully when it flees within the full chase cosine of the rocket's direction to it, in proportion below.
        /// </summary>
        private const float MagnetApproachSpeed = 200f;
        private const float MagnetChaseMargin = 120f;
        private const float MagnetFullChaseCosine = 0.8f;
        /// <summary>
        /// The original game draws a projectile in once per frame, without the frame's time (0x82CE5930, called from FIGameInfo.Tick).
        /// Its tick rate is smoothed between 22 and 62 frames per second; 30 is assumed, and each frame's shares are compounded over the frames an update covers.
        /// </summary>
        private const float MagnetFramesPerSecond = 30f;
        /// <summary>
        /// The engine's default physical material, which the original rocket's body takes.
        /// </summary>
        private const float Restitution = 0.3f;
        private const float Friction = 0.7f;
        private const float LinearDamping = 0.01f;

        /// <summary>
        /// The points of the rocket's collision hull in simulation units, along its direction, to its right and up from its origin.
        /// </summary>
        private static readonly List<Vector3> ListCollisionPoint = CreateCollisionPoints();

        private readonly RocketSettings Settings;
        /// <summary>
        /// The collision hull in world units on the simulation's axes, centered on the hull's center, which lies at CollisionHullCenter from the rocket's origin.
        /// </summary>
        private readonly ConvexHull CollisionHull;
        private readonly Vector3 CollisionHullCenter;
        /// <summary>
        /// The farthest point of the collision hull from its center, in world units.
        /// </summary>
        private readonly float CollisionBoundingRadius;
        public readonly Vehicule RocketOwner;
        private readonly float IgniteDelay;
        /// <summary>
        /// In world units.
        /// </summary>
        private readonly Vector3 Gravity;
        public RocketStates State { get; private set; }
        public ThrustStates ThrustState { get; private set; }
        /// <summary>
        /// In world units.
        /// </summary>
        public Vector3 Position { get; private set; }
        /// <summary>
        /// In world units.
        /// </summary>
        private Vector3 Velocity;
        /// <summary>
        /// The way the rocket points, on the world axes. A flying rocket keeps the direction it was launched along; a hooked one keeps its direction on its ship.
        /// </summary>
        public Vector3 Direction { get; private set; }
        /// <summary>
        /// The ship the rocket is hooked to, none otherwise.
        /// </summary>
        public Vehicule AttachedShip { get; private set; }
        /// <summary>
        /// The rocket's place and direction in its ship's body frame, on the world axes, in world units.
        /// </summary>
        private Vector3 AttachedLocalOffset;
        private Vector3 AttachedLocalDirection;
        public bool IsArmed { get; private set; }
        /// <summary>
        /// How strongly ships, the owner and a ship the rocket moves away from draw it in, from 0 to 1.
        /// </summary>
        private float MagnetMultiplier = 0f;
        private float OwnerMagnetMultiplier = 0f;
        private float RearMagnetMultiplier = 0f;
        private float OwnerMagnetTimer = 0f;
        private float RearMagnetTimer = 0f;
        /// <summary>
        /// The size of the thruster that drives the push, which its flame takes, and the time since the ignition or the ramp down.
        /// </summary>
        public float ThrusterSize { get; private set; }
        public float ThrustTimer { get; private set; }
        /// <summary>
        /// The flight time from the launch, the attached time from the hook, then the dead time.
        /// </summary>
        private float StateTimer = 0f;

        /// <summary>
        /// How hard the rocket pushes its ship, 1 while it thrusts.
        /// </summary>
        public float ThrustAmount
        {
            get
            {
                return ThrusterSize * ThrusterSizeToThrustAmount;
            }
        }

        public bool IsFinished
        {
            get
            {
                return State == RocketStates.Finished;
            }
        }

        public Rocket(RocketSettings Settings, Vehicule RocketOwner, float IgniteDelay, ConvexHull CollisionHull, Vector3 CollisionHullCenter, Vector3 StartPosition, Vector3 StartVelocity)
        {
            this.Settings = Settings;
            this.RocketOwner = RocketOwner;
            this.IgniteDelay = IgniteDelay;
            this.CollisionHull = CollisionHull;
            this.CollisionHullCenter = CollisionHullCenter;

            Gravity = ShipSimulationSpace.ToWorldUnits(new Vector3(0f, 0f, ShipWorld.GravityZ));
            State = RocketStates.Flying;
            ThrustState = ThrustStates.Igniting;
            Position = StartPosition;
            Velocity = StartVelocity;
            Direction = ShipSimulation.GetSafeNormal(StartVelocity);
            CollisionBoundingRadius = 0f;
            foreach (Vector3 CollisionPoint in ListCollisionPoint)
            {
                CollisionBoundingRadius = MathF.Max(CollisionBoundingRadius, Vector3.Distance(CollisionPoint / ShipSimulationSpace.UnitsPerWorldUnit, CollisionHullCenter));
            }
        }

        private static List<Vector3> CreateCollisionPoints()
        {
            List<Vector3> ListNewCollisionPoint = new List<Vector3>();
            ListNewCollisionPoint.Add(new Vector3(-3.84f, -32.45f, -18.82f));
            ListNewCollisionPoint.Add(new Vector3(-3.84f, 32.45f, -18.82f));
            ListNewCollisionPoint.Add(new Vector3(97.45f, 0f, -24.06f));
            ListNewCollisionPoint.Add(new Vector3(111.38f, 0f, 24.05f));
            ListNewCollisionPoint.Add(new Vector3(6.54f, 0.02f, 37.53f));
            ListNewCollisionPoint.Add(new Vector3(111.38f, -24.31f, -0.01f));
            ListNewCollisionPoint.Add(new Vector3(111.38f, 24.31f, -0.01f));
            ListNewCollisionPoint.Add(new Vector3(113.21f, 0f, -22.61f));
            ListNewCollisionPoint.Add(new Vector3(-29.75f, 0f, -9.44f));
            ListNewCollisionPoint.Add(new Vector3(-29.75f, 0f, 9.44f));
            ListNewCollisionPoint.Add(new Vector3(-9.42f, -18.89f, 10.91f));
            ListNewCollisionPoint.Add(new Vector3(-9.42f, 18.89f, 10.91f));
            return ListNewCollisionPoint;
        }

        /// <summary>
        /// The points of the collision hull around the rocket's origin in world units, kept on the simulation's axes: along the rocket, to its right and up.
        /// </summary>
        public static List<Vector3> GetListCollisionHullPoint()
        {
            List<Vector3> ListCollisionHullPoint = new List<Vector3>();
            foreach (Vector3 CollisionPoint in ListCollisionPoint)
            {
                ListCollisionHullPoint.Add(CollisionPoint / ShipSimulationSpace.UnitsPerWorldUnit);
            }

            return ListCollisionHullPoint;
        }

        /// <summary>
        /// Lets ships draw the rocket in.
        /// </summary>
        public void Arm()
        {
            if (!IsArmed)
            {
                IsArmed = true;
                MagnetMultiplier = 1f;
            }
        }

        public void Update(float DeltaTime, RaceStandings Standings, ShipWorld World)
        {
            switch (State)
            {
                case RocketStates.Flying:
                    UpdateMagnetRamps(DeltaTime);
                    DrawTowardShips(DeltaTime, Standings, World);
                    Fly(DeltaTime, Standings, World);
                    if (State != RocketStates.Flying)
                    {
                        return;
                    }

                    StateTimer += DeltaTime;
                    if (StateTimer > Settings.IdleTime)
                    {
                        SetState(RocketStates.Dead);
                    }
                    break;

                case RocketStates.Attached:
                    FollowShip(World);
                    UpdateThrust(DeltaTime);
                    StateTimer += DeltaTime;
                    if (StateTimer > IgniteDelay + Settings.ThrustTime + Settings.RemainAttachedTime)
                    {
                        Detach();
                    }
                    break;

                case RocketStates.Dead:
                    Fly(DeltaTime, Standings, World);
                    StateTimer += DeltaTime;
                    if (StateTimer > Settings.DeadTime)
                    {
                        State = RocketStates.Finished;
                    }
                    break;
            }
        }

        /// <summary>
        /// The rocket lets go of its ship, which loses its resistance, and falls dead from the ship's velocity.
        /// </summary>
        public void Detach()
        {
            if (AttachedShip != null)
            {
                AttachedShip.Simulation.RemoveAttachedRocket(this, Settings.AttachResistance);
                AttachedShip = null;
            }

            ThrustState = ThrustStates.Spent;
            SetState(RocketStates.Dead);
        }

        private void SetState(RocketStates NewState)
        {
            State = NewState;
            StateTimer = 0f;
        }

        /// <summary>
        /// The owner's pull starts after its delay and grows over its ramp time; the rear pull grows over its own ramp time from the launch.
        /// </summary>
        private void UpdateMagnetRamps(float DeltaTime)
        {
            OwnerMagnetTimer += DeltaTime;
            if (OwnerMagnetTimer >= OwnerMagnetDelay + OwnerMagnetRampTime)
            {
                OwnerMagnetMultiplier = 1f;
            }
            else if (OwnerMagnetTimer >= OwnerMagnetDelay)
            {
                OwnerMagnetMultiplier = (OwnerMagnetTimer - OwnerMagnetDelay) / OwnerMagnetRampTime;
            }

            RearMagnetTimer += DeltaTime;
            RearMagnetMultiplier = MathF.Min(RearMagnetTimer / RearMagnetRampTime, 1f);
        }

        /// <summary>
        /// Each ship that can take a projectile draws an armed rocket within its magnet range, which its magnet stage widens. The closeness to the ship, 1 at its center,
        /// raised to the damp power is the share of the rocket's velocity taken away each frame of the original game, and raised to the force power weights
        /// the share of the change of the speed toward the ship to the magnet approach speed applied each frame. Only a rise is applied,
        /// scaled down for a rocket moving away from the ship.
        /// </summary>
        private void DrawTowardShips(float DeltaTime, RaceStandings Standings, ShipWorld World)
        {
            if (!IsArmed || MagnetMultiplier <= 0f)
            {
                return;
            }

            float MagnetFrameCount = DeltaTime * MagnetFramesPerSecond;

            foreach (RaceProgress ShipProgress in Standings.ListRaceProgress)
            {
                Vehicule AttractingShip = ShipProgress.Ship;
                float ShipMagnetMultiplier = MagnetMultiplier;
                if (AttractingShip == RocketOwner)
                {
                    ShipMagnetMultiplier = OwnerMagnetMultiplier;
                }

                if (ShipMagnetMultiplier <= 0f || !AttractingShip.CanAttachProjectile())
                {
                    continue;
                }

                BodyReference ShipBody = World.GetBody(AttractingShip.Simulation.Body);
                Vector3 ToShip = ShipBody.Pose.Position - Position;
                float Distance = ToShip.Length();
                float MagnetRange = (Settings.MagnetRange + Settings.MagnetStageRange * AttractingShip.Simulation.MagnetStage) / ShipSimulationSpace.UnitsPerWorldUnit;
                if (Distance > MagnetRange)
                {
                    continue;
                }

                float Closeness = (MagnetRange - Distance) / MagnetRange;
                float PullWeight = ShipMagnetMultiplier * MathF.Pow(Closeness, Settings.MagnetForceCurvePower);
                float PullShare = 1f - MathF.Pow(1f - PullWeight, MagnetFrameCount);
                Velocity *= MathF.Pow(1f - MathF.Pow(Closeness, Settings.MagnetDampCurvePower), MagnetFrameCount);

                Vector3 ShipDirection = ShipSimulation.GetSafeNormal(ToShip);
                float SpeedChange = GetMagnetApproachSpeed(ShipBody.Velocity.Linear, ShipDirection) - Vector3.Dot(ShipDirection, Velocity);
                float MovingTowardShip = Vector3.Dot(ShipSimulation.GetSafeNormal(Velocity), ShipDirection);
                if (MovingTowardShip < 0f)
                {
                    SpeedChange *= (MovingTowardShip + 1f) * RearMagnetMultiplier;
                }

                if (SpeedChange > 0f)
                {
                    Velocity += ShipDirection * (SpeedChange * PullShare);
                }
            }
        }

        /// <summary>
        /// The magnet approach speed, raised for a ship moving away from the rocket fast enough to outrun it.
        /// </summary>
        private static float GetMagnetApproachSpeed(Vector3 ShipVelocity, Vector3 ShipDirection)
        {
            float FleeCosine = Vector3.Dot(ShipSimulation.GetSafeNormal(ShipVelocity), ShipDirection);
            if (FleeCosine <= 0f)
            {
                return MagnetApproachSpeed;
            }

            float ChaseSpeed = ShipVelocity.Length() + MagnetChaseMargin - MagnetApproachSpeed;
            if (ChaseSpeed <= 0f)
            {
                return MagnetApproachSpeed;
            }

            float ChaseWeight = 1f;
            if (FleeCosine <= MagnetFullChaseCosine)
            {
                ChaseWeight = FleeCosine / MagnetFullChaseCosine;
            }

            return MagnetApproachSpeed + ChaseSpeed * ChaseWeight;
        }

        /// <summary>
        /// Moves the rocket along its path for the frame, its collision hull swept from its last place to its new one.
        /// A flying rocket hooks the first ship its hull touches before the track. On the track, the rocket stops where its hull touched, just off the track, and bounces.
        /// </summary>
        private void Fly(float DeltaTime, RaceStandings Standings, ShipWorld World)
        {
            if (DeltaTime <= 0f)
            {
                return;
            }

            Velocity += Gravity * DeltaTime;
            Velocity = ProjectileMotion.GetDampedVelocity(Velocity, LinearDamping, DeltaTime);
            RigidPose StartPose = GetHullPose(Position, Direction);
            RigidPose EndPose = new RigidPose(StartPose.Position + Velocity * DeltaTime, StartPose.Orientation);
            BodyVelocity SweepVelocity = new BodyVelocity(Velocity);
            ProjectileSweepHitHandler TrackHit = new ProjectileSweepHitHandler(true, new BodyHandle());
            World.SweepConvexHull(CollisionHull, StartPose, SweepVelocity, DeltaTime, ref TrackHit);

            float TrackHitTime = float.MaxValue;
            if (TrackHit.HasHit)
            {
                TrackHitTime = TrackHit.HitTime;
            }

            if (State == RocketStates.Flying && HookAlongPath(StartPose, EndPose, TrackHitTime, DeltaTime, Standings, World))
            {
                return;
            }

            if (!TrackHit.HasHit)
            {
                Position += Velocity * DeltaTime;
                return;
            }

            Vector3 TrackNormal = ProjectileMotion.GetTrackNormal(TrackHit, Velocity);
            Position += Velocity * TrackHit.HitTime + TrackNormal * ProjectileMotion.TrackSeparation;
            Velocity = ProjectileMotion.GetBouncedVelocity(Velocity, TrackNormal, Restitution, Friction);
        }

        /// <summary>
        /// The rocket hooks the ship that can take a projectile whose hull its collision hull touched first on its way from the start pose to the end pose,
        /// before the time the track was touched. Each ship's move over the frame is taken off the rocket's, and the rocket stays on the ship where it touched it.
        /// Its owner cannot be hooked during the owner buffer time. Ships out of reach are not swept.
        /// </summary>
        private bool HookAlongPath(RigidPose StartPose, RigidPose EndPose, float TrackHitTime, float DeltaTime, RaceStandings Standings, ShipWorld World)
        {
            Vehicule HookedShip = null;
            float FirstHitTime = TrackHitTime;
            RigidPose HookPose = StartPose;
            RigidPose HookedShipPose = StartPose;

            foreach (RaceProgress ShipProgress in Standings.ListRaceProgress)
            {
                Vehicule TargetShip = ShipProgress.Ship;
                if ((TargetShip == RocketOwner && StateTimer < Settings.OwnerBufferTime) || !TargetShip.CanAttachProjectile())
                {
                    continue;
                }

                BodyReference TargetBody = World.GetBody(TargetShip.Simulation.Body);
                RigidPose TargetPose = TargetBody.Pose;
                RigidPose RelativeEndPose = ProjectileMotion.GetShipRelativePose(EndPose, TargetPose, TargetBody.Velocity, DeltaTime);
                BodyVelocity RelativeVelocity = ProjectileMotion.GetSweepVelocity(StartPose, RelativeEndPose, DeltaTime);
                if (!ProjectileMotion.IsShipWithinReach(StartPose.Position, CollisionBoundingRadius, RelativeVelocity.Linear, DeltaTime, TargetPose.Position, TargetShip))
                {
                    continue;
                }

                ProjectileSweepHitHandler ShipHit = new ProjectileSweepHitHandler(false, TargetShip.Simulation.Body);
                World.SweepConvexHull(CollisionHull, StartPose, RelativeVelocity, DeltaTime, ref ShipHit);
                if (ShipHit.HasHit && ShipHit.HitTime < FirstHitTime)
                {
                    HookedShip = TargetShip;
                    FirstHitTime = ShipHit.HitTime;
                    HookPose = ProjectileMotion.GetPoseAtTime(StartPose, RelativeVelocity, ShipHit.HitTime);
                    HookedShipPose = TargetPose;
                }
            }

            if (HookedShip == null)
            {
                return false;
            }

            Quaternion ToShipSpace = Quaternion.Conjugate(HookedShipPose.Orientation);
            AttachedLocalOffset = Vector3.Transform(GetOrigin(HookPose) - HookedShipPose.Position, ToShipSpace);
            AttachedLocalDirection = Vector3.Transform(GetDirection(HookPose), ToShipSpace);
            AttachToShip(HookedShip, World);
            if (HookedShip != RocketOwner)
            {
                Standings.AddWeaponHit(RocketOwner, HookedShip, RacingWeapon.WeaponTypes.Rockets, Settings.CombatPoints);
            }

            return true;
        }

        /// <summary>
        /// The pose of the collision hull's center for a rocket at the origin pointing along the direction.
        /// The rocket's up is the simulation's up, or the simulation's forward axis for a rocket pointing straight up or down.
        /// </summary>
        private RigidPose GetHullPose(Vector3 Origin, Vector3 RocketDirection)
        {
            Vector3 SimulationForward = ShipSimulationSpace.ToSimulationAxes(RocketDirection);
            Vector3 SimulationUp = ShipSimulation.GetSafeNormal(Vector3.UnitZ - SimulationForward * SimulationForward.Z);
            if (SimulationUp == Vector3.Zero)
            {
                SimulationUp = Vector3.UnitX;
            }

            Vector3 WorldForward = ShipSimulationSpace.ToWorldAxes(SimulationForward);
            Vector3 WorldRight = ShipSimulationSpace.ToWorldAxes(Vector3.Cross(SimulationUp, SimulationForward));
            Vector3 WorldUp = ShipSimulationSpace.ToWorldAxes(SimulationUp);
            Matrix4x4 Rotation = new Matrix4x4(WorldForward.X, WorldForward.Y, WorldForward.Z, 0f, WorldRight.X, WorldRight.Y, WorldRight.Z, 0f, WorldUp.X, WorldUp.Y, WorldUp.Z, 0f, 0f, 0f, 0f, 1f);
            Quaternion Orientation = Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(Rotation));

            return new RigidPose(Origin + Vector3.Transform(CollisionHullCenter, Orientation), Orientation);
        }

        private Vector3 GetOrigin(RigidPose HullPose)
        {
            return HullPose.Position - Vector3.Transform(CollisionHullCenter, HullPose.Orientation);
        }

        private static Vector3 GetDirection(RigidPose HullPose)
        {
            return Vector3.Transform(Vector3.UnitX, HullPose.Orientation);
        }

        /// <summary>
        /// The ship takes the rocket's resistance. The rocket waits its ignite delay before its thrust.
        /// </summary>
        private void AttachToShip(Vehicule TargetShip, ShipWorld World)
        {
            AttachedShip = TargetShip;
            ThrustState = ThrustStates.Igniting;
            ThrustTimer = 0f;
            ThrusterSize = 0f;
            SetState(RocketStates.Attached);
            TargetShip.Simulation.AttachRocket(this, Settings.AttachResistance);
            FollowShip(World);
        }

        /// <summary>
        /// The rocket keeps its place and direction on the ship's body and takes the body's velocity.
        /// </summary>
        private void FollowShip(ShipWorld World)
        {
            BodyReference ShipBody = World.GetBody(AttachedShip.Simulation.Body);
            Vector3 WorldOffset = Vector3.Transform(AttachedLocalOffset, ShipBody.Pose.Orientation);
            Position = ShipBody.Pose.Position + WorldOffset;
            Direction = Vector3.Transform(AttachedLocalDirection, ShipBody.Pose.Orientation);
            Velocity = ShipBody.Velocity.Linear + Vector3.Cross(ShipBody.Velocity.Angular, WorldOffset);
        }

        /// <summary>
        /// The thrust timer starts over at the ignition and at the ramp down. The ramp up takes the thruster from its max size down by one per second,
        /// the thrust keeps the size the ramp ended at, and the ramp down takes it to zero. The rocket is spent once the remaining attached time has passed in the ramp down.
        /// </summary>
        private void UpdateThrust(float DeltaTime)
        {
            ThrustTimer += DeltaTime;

            switch (ThrustState)
            {
                case ThrustStates.Igniting:
                    if (ThrustTimer >= IgniteDelay)
                    {
                        ThrustTimer = 0f;
                        ThrustState = ThrustStates.RampingUp;
                    }
                    break;

                case ThrustStates.RampingUp:
                    ThrusterSize = Math.Clamp(MaxThrusterSize - ThrustTimer, 0f, MaxThrusterSize);
                    if (ThrustTimer > ThrustRampTime)
                    {
                        ThrustState = ThrustStates.Thrusting;
                    }
                    break;

                case ThrustStates.Thrusting:
                    if (ThrustTimer > Settings.ThrustTime)
                    {
                        ThrustTimer = 0f;
                        ThrustState = ThrustStates.RampingDown;
                    }
                    break;

                case ThrustStates.RampingDown:
                    if (ThrustTimer < ThrustRampTime && ThrusterSize > 0f)
                    {
                        ThrusterSize = MathF.Max(ThrusterSize - ThrustTimer * MaxThrusterSize * RampDownFramesPerSecond * DeltaTime, 0f);
                    }
                    else
                    {
                        ThrusterSize = 0f;
                    }

                    if (ThrustTimer > Settings.RemainAttachedTime)
                    {
                        ThrustState = ThrustStates.Spent;
                    }
                    break;
            }
        }
    }
}
