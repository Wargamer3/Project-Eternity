using System;
using System.Numerics;
using System.Collections.Generic;
using BepuPhysics;
using BepuPhysics.Collidables;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A magnet that flies under gravity and hooks the first ship its collision sphere touches, the sphere swept against the ships' hulls and the track.
    /// On the track it slides without bouncing, as the original's rigid body with its own physical material. A magnet fired ahead flies for the flight time;
    /// a mine dropped behind comes to rest on the track and waits for the mine time. Either falls dead once its time runs out.
    /// Once armed, which its weapon does when fire is released and a hook does too, every ship draws it in from its magnet range,
    /// which widens with each magnet already hooked to the ship. The magnet loses part of its velocity and speeds up toward one of the ship's four weapon points,
    /// the same one for every ship, picked at its launch; both are stronger closer to the ship's center.
    /// Its owner draws it only after a delay and a ramp, and cannot be hooked by it before. A fired magnet moving away from a ship is drawn in
    /// only as far as the rear ramp allows, while a mine is drawn in fully.
    /// A magnet released by a cluster bomb leaves armed, but ships draw it in over a short ramp, and its owner after a longer delay,
    /// unless the owner set the bomb off.
    /// A hooked magnet stays for its attached time, which runs faster on a bot that wears its magnets out, then explodes: it pushes its ship toward the ship's center for one frame
    /// of the original game and falls dead.
    /// A magnet shaken or blown off its ship flies again for the flight time, owned by that ship.
    /// </summary>
    public class Magnet
    {
        public enum MagnetStates { Flying, Attached, Dead, Finished }

        /// <summary>
        /// The owner draws its own magnet in after a delay, the cluster delay for a magnet released by a cluster bomb, over the ramp time.
        /// A fired magnet moving away from a ship is drawn in over the rear ramp time. Ships draw a magnet released by a cluster bomb in over the cluster ramp time.
        /// </summary>
        private const float FiredOwnerMagnetDelay = 1f;
        private const float ClusterOwnerMagnetDelay = 2f;
        private const float OwnerMagnetRampTime = 2f;
        private const float RearMagnetRampTime = 0.5f;
        private const float ClusterMagnetRampTime = 0.5f;
        /// <summary>
        /// Speed toward a ship the magnet draws the magnet to, in world units per second. A ship moving away from the magnet raises it to its own speed
        /// plus the chase margin, fully when it flees within the full chase cosine of the magnet's direction to it, in proportion below.
        /// </summary>
        private const float MagnetApproachSpeed = 200f;
        private const float MagnetChaseMargin = 120f;
        private const float MagnetFullChaseCosine = 0.8f;
        /// <summary>
        /// The original game draws a projectile in once per frame, without the frame's time (0x82CE5930, called from FIGameInfo.Tick), and pushes the ship
        /// of an exploding magnet with a PhysX force for one step (0x82C4F7D8). Its tick rate is smoothed between 22 and 62 frames per second; 30 is assumed,
        /// and each frame's shares are compounded over the frames an update covers.
        /// </summary>
        private const float OriginalFramesPerSecond = 30f;
        /// <summary>
        /// Radius of the magnet's collision sphere in simulation units: the original mesh's sphere of 4 at its draw scale of 5.
        /// </summary>
        private const float CollisionRadius = 20f;
        /// <summary>
        /// The original magnet's physical material.
        /// </summary>
        private const float Restitution = 0f;
        private const float Friction = 0.7f;
        private const float LinearDamping = 0.2f;

        private readonly MagnetSettings Settings;
        private readonly Sphere CollisionSphere;
        public readonly bool IsMine;
        /// <summary>
        /// The attached time with its variation, drawn when the magnet is fired.
        /// </summary>
        private readonly float AttachedTime;
        /// <summary>
        /// Which of a ship's weapon points draws the magnet in, picked when the magnet is launched.
        /// </summary>
        private readonly int AttractPointIndex;
        /// <summary>
        /// In world units.
        /// </summary>
        private readonly Vector3 Gravity;
        /// <summary>
        /// The ship that fired the magnet, then the last ship it was hooked to.
        /// </summary>
        public Vehicule MagnetOwner { get; private set; }
        public MagnetStates State { get; private set; }
        /// <summary>
        /// In world units.
        /// </summary>
        public Vector3 Position { get; private set; }
        /// <summary>
        /// In world units.
        /// </summary>
        private Vector3 Velocity;
        /// <summary>
        /// The ship the magnet is hooked to, none otherwise.
        /// </summary>
        public Vehicule AttachedShip { get; private set; }
        /// <summary>
        /// The magnet's place in its ship's body frame, on the world axes, in world units.
        /// </summary>
        private Vector3 AttachedLocalOffset;
        public bool IsArmed { get; private set; }
        /// <summary>
        /// Whether the magnet blew up on the ship it held.
        /// </summary>
        public bool HasExploded { get; private set; }
        /// <summary>
        /// How strongly ships, the owner and a ship the magnet moves away from draw it in, from 0 to 1.
        /// </summary>
        private float MagnetMultiplier = 0f;
        private float OwnerMagnetMultiplier = 0f;
        private float RearMagnetMultiplier = 0f;
        private float MagnetTimer = 0f;
        private float OwnerMagnetTimer = 0f;
        private float RearMagnetTimer = 0f;
        private bool IsMagnetRamping = false;
        private bool IsOwnerMagnetRamping = true;
        private bool IsRearMagnetRamping;
        private float OwnerMagnetDelay = FiredOwnerMagnetDelay;
        /// <summary>
        /// Time the magnet may fly without hooking a ship: the mine time for a mine, the flight time otherwise and once shaken off a ship.
        /// </summary>
        private float FlyingTimeLimit;
        /// <summary>
        /// The flying time from the launch or the last detach, the attached time from the hook, then the dead time.
        /// </summary>
        private float StateTimer = 0f;

        public bool IsFinished
        {
            get
            {
                return State == MagnetStates.Finished;
            }
        }

        public Magnet(MagnetSettings Settings, Vehicule MagnetOwner, bool IsMine, float AttachedTime, int AttractPointIndex, Vector3 StartPosition, Vector3 StartVelocity)
        {
            this.Settings = Settings;
            this.MagnetOwner = MagnetOwner;
            this.IsMine = IsMine;
            this.AttachedTime = AttachedTime;
            this.AttractPointIndex = AttractPointIndex;

            Gravity = ShipSimulationSpace.ToWorldUnits(new Vector3(0f, 0f, ShipWorld.GravityZ));
            CollisionSphere = new Sphere(CollisionRadius / ShipSimulationSpace.UnitsPerWorldUnit);
            State = MagnetStates.Flying;
            Position = StartPosition;
            Velocity = StartVelocity;
            if (IsMine)
            {
                FlyingTimeLimit = Settings.MineTime;
                RearMagnetMultiplier = 1f;
                IsRearMagnetRamping = false;
            }
            else
            {
                FlyingTimeLimit = Settings.FlightTime;
                IsRearMagnetRamping = true;
            }
        }

        /// <summary>
        /// Lets ships draw the magnet in.
        /// </summary>
        public void Arm()
        {
            if (!IsArmed)
            {
                IsArmed = true;
                MagnetMultiplier = 1f;
            }
        }

        /// <summary>
        /// A magnet released by a cluster bomb is armed at once, but ships draw it in over the cluster ramp time and its owner after the cluster delay.
        /// The owner draws it in fully at once when it set the bomb off.
        /// </summary>
        public void ArmFromCluster(bool IsOwnerTriggered)
        {
            IsArmed = true;
            IsMagnetRamping = true;
            OwnerMagnetDelay = ClusterOwnerMagnetDelay;
            if (IsOwnerTriggered)
            {
                OwnerMagnetMultiplier = 1f;
                IsOwnerMagnetRamping = false;
            }
        }

        public void Update(float DeltaTime, RaceStandings Standings, ShipWorld World)
        {
            switch (State)
            {
                case MagnetStates.Flying:
                    UpdateMagnetRamps(DeltaTime);
                    DrawTowardShips(DeltaTime, Standings, World);
                    Fly(DeltaTime, Standings, World);
                    if (State != MagnetStates.Flying)
                    {
                        return;
                    }

                    StateTimer += DeltaTime;
                    if (StateTimer > FlyingTimeLimit)
                    {
                        SetState(MagnetStates.Dead);
                    }
                    break;

                case MagnetStates.Attached:
                    FollowShip(World);
                    StateTimer += DeltaTime * Standings.GetRaceProgress(AttachedShip).MagnetWearMultiplier;
                    if (StateTimer > AttachedTime)
                    {
                        Explode(World);
                    }
                    break;

                case MagnetStates.Dead:
                    Fly(DeltaTime, Standings, World);
                    StateTimer += DeltaTime;
                    if (StateTimer > Settings.DeadTime)
                    {
                        State = MagnetStates.Finished;
                    }
                    break;
            }
        }

        /// <summary>
        /// The magnet lets go of its ship, which loses its resistance, and flies again from the ship's velocity for the flight time.
        /// The ship becomes its owner, which draws it in and can be hooked by it only after the owner delay.
        /// </summary>
        public void Detach()
        {
            AttachedShip.Simulation.RemoveAttachedMagnet(this, Settings.AttachResistance);
            MagnetOwner = AttachedShip;
            AttachedShip = null;
            FlyingTimeLimit = Settings.FlightTime;
            OwnerMagnetMultiplier = 0f;
            OwnerMagnetTimer = 0f;
            IsOwnerMagnetRamping = true;
            SetState(MagnetStates.Flying);
        }

        /// <summary>
        /// An EMP shakes the magnet off its ship and makes it fall dead, restarting its dead time.
        /// </summary>
        public void KillByEMP()
        {
            if (State == MagnetStates.Attached)
            {
                Detach();
            }

            SetState(MagnetStates.Dead);
        }

        private void SetState(MagnetStates NewState)
        {
            State = NewState;
            StateTimer = 0f;
        }

        /// <summary>
        /// The pull of a magnet released by a cluster bomb grows over the cluster ramp time. The owner's pull starts after its delay and grows over its ramp time;
        /// the rear pull of a fired magnet grows over its own ramp time from the launch.
        /// </summary>
        private void UpdateMagnetRamps(float DeltaTime)
        {
            if (IsMagnetRamping)
            {
                MagnetTimer += DeltaTime;
                MagnetMultiplier = MathF.Min(MagnetTimer / ClusterMagnetRampTime, 1f);
                IsMagnetRamping = MagnetMultiplier < 1f;
            }

            if (IsOwnerMagnetRamping)
            {
                OwnerMagnetTimer += DeltaTime;
                if (OwnerMagnetTimer >= OwnerMagnetDelay + OwnerMagnetRampTime)
                {
                    OwnerMagnetMultiplier = 1f;
                    IsOwnerMagnetRamping = false;
                }
                else if (OwnerMagnetTimer >= OwnerMagnetDelay)
                {
                    OwnerMagnetMultiplier = (OwnerMagnetTimer - OwnerMagnetDelay) / OwnerMagnetRampTime;
                }
            }

            if (IsRearMagnetRamping)
            {
                RearMagnetTimer += DeltaTime;
                RearMagnetMultiplier = MathF.Min(RearMagnetTimer / RearMagnetRampTime, 1f);
            }
        }

        /// <summary>
        /// Each ship that can take a projectile draws an armed magnet within its magnet range of its center, which its magnet stage widens, as the original game
        /// only runs its magnetism for those ships (0x82CE7390). The closeness to the ship, 1 at its center, raised to the damp power is the share of the magnet's velocity
        /// taken away each frame of the original game, and raised to the force power weights the share of the change of the speed toward the magnet's weapon point
        /// on the ship to the magnet approach speed applied each frame. Only a rise is applied, scaled down for a magnet moving away from that point.
        /// </summary>
        private void DrawTowardShips(float DeltaTime, RaceStandings Standings, ShipWorld World)
        {
            if (!IsArmed || MagnetMultiplier <= 0f)
            {
                return;
            }

            float MagnetFrameCount = DeltaTime * OriginalFramesPerSecond;

            foreach (RaceProgress ShipProgress in Standings.ListRaceProgress)
            {
                Vehicule AttractingShip = ShipProgress.Ship;
                float ShipMagnetMultiplier = MagnetMultiplier;
                if (AttractingShip == MagnetOwner)
                {
                    ShipMagnetMultiplier = OwnerMagnetMultiplier;
                }

                if (ShipMagnetMultiplier <= 0f || !AttractingShip.CanAttachProjectile())
                {
                    continue;
                }

                BodyReference ShipBody = World.GetBody(AttractingShip.Simulation.Body);
                float Distance = Vector3.Distance(ShipBody.Pose.Position, Position);
                float MagnetRange = (Settings.MagnetRange + Settings.MagnetStageRange * AttractingShip.Simulation.MagnetStage) / ShipSimulationSpace.UnitsPerWorldUnit;
                if (Distance > MagnetRange)
                {
                    continue;
                }

                float Closeness = (MagnetRange - Distance) / MagnetRange;
                float PullWeight = ShipMagnetMultiplier * MathF.Pow(Closeness, Settings.MagnetForceCurvePower);
                float PullShare = 1f - MathF.Pow(1f - PullWeight, MagnetFrameCount);
                Velocity *= MathF.Pow(1f - MathF.Pow(Closeness, Settings.MagnetDampCurvePower), MagnetFrameCount);

                Vector3 LocalAttractPoint = AttractingShip.Simulation.GetListLocalWeaponPoint()[AttractPointIndex];
                Vector3 AttractPoint = ShipBody.Pose.Position + ShipSimulationSpace.ToWorldUnits(AttractingShip.Simulation.GetTurnedOffset(LocalAttractPoint));
                Vector3 AttractDirection = ShipSimulation.GetSafeNormal(AttractPoint - Position);
                float SpeedChange = GetMagnetApproachSpeed(ShipBody.Velocity.Linear, AttractDirection) - Vector3.Dot(AttractDirection, Velocity);
                float MovingTowardAttractPoint = Vector3.Dot(ShipSimulation.GetSafeNormal(Velocity), AttractDirection);
                if (MovingTowardAttractPoint < 0f)
                {
                    SpeedChange *= (MovingTowardAttractPoint + 1f) * RearMagnetMultiplier;
                }

                if (SpeedChange > 0f)
                {
                    Velocity += AttractDirection * (SpeedChange * PullShare);
                }
            }
        }

        /// <summary>
        /// The magnet approach speed, raised for a ship moving away from the magnet fast enough to outrun it.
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
        /// Moves the magnet along its path for the frame, its collision sphere swept from its last place to its new one.
        /// A flying magnet hooks the first ship its sphere touches before the track. On the track, the magnet stops where its sphere touched, just off the track,
        /// and slides on without bouncing.
        /// </summary>
        private void Fly(float DeltaTime, RaceStandings Standings, ShipWorld World)
        {
            if (DeltaTime <= 0f)
            {
                return;
            }

            Velocity += Gravity * DeltaTime;
            Velocity = ProjectileMotion.GetDampedVelocity(Velocity, LinearDamping, DeltaTime);
            RigidPose StartPose = new RigidPose(Position);
            RigidPose EndPose = new RigidPose(Position + Velocity * DeltaTime);
            BodyVelocity SweepVelocity = new BodyVelocity(Velocity);
            ProjectileSweepHitHandler TrackHit = new ProjectileSweepHitHandler(true, new BodyHandle());
            World.SweepSphere(CollisionSphere, StartPose, SweepVelocity, DeltaTime, ref TrackHit);

            float TrackHitTime = float.MaxValue;
            if (TrackHit.HasHit)
            {
                TrackHitTime = TrackHit.HitTime;
            }

            if (State == MagnetStates.Flying && HookAlongPath(StartPose, EndPose, TrackHitTime, DeltaTime, Standings, World))
            {
                return;
            }

            if (!TrackHit.HasHit)
            {
                Position = EndPose.Position;
                return;
            }

            Vector3 TrackNormal = ProjectileMotion.GetTrackNormal(TrackHit, Velocity);
            Position += Velocity * TrackHit.HitTime + TrackNormal * ProjectileMotion.TrackSeparation;
            Velocity = ProjectileMotion.GetBouncedVelocity(Velocity, TrackNormal, Restitution, Friction);
        }

        /// <summary>
        /// The magnet hooks the ship that can take a projectile whose hull its collision sphere touched first on its way from the start pose to the end pose,
        /// before the time the track was touched. Each ship's move over the frame is taken off the magnet's, and the magnet stays on the ship where it touched it.
        /// Its owner cannot be hooked until it draws the magnet in. Ships out of reach are not swept.
        /// </summary>
        private bool HookAlongPath(RigidPose StartPose, RigidPose EndPose, float TrackHitTime, float DeltaTime, RaceStandings Standings, ShipWorld World)
        {
            Vehicule HookedShip = null;
            float FirstHitTime = TrackHitTime;
            Vector3 HookPosition = StartPose.Position;
            RigidPose HookedShipPose = StartPose;

            foreach (RaceProgress ShipProgress in Standings.ListRaceProgress)
            {
                Vehicule TargetShip = ShipProgress.Ship;
                if ((TargetShip == MagnetOwner && OwnerMagnetMultiplier <= 0f) || !TargetShip.CanAttachProjectile())
                {
                    continue;
                }

                BodyReference TargetBody = World.GetBody(TargetShip.Simulation.Body);
                RigidPose TargetPose = TargetBody.Pose;
                RigidPose RelativeEndPose = ProjectileMotion.GetShipRelativePose(EndPose, TargetPose, TargetBody.Velocity, DeltaTime);
                BodyVelocity RelativeVelocity = new BodyVelocity((RelativeEndPose.Position - StartPose.Position) / DeltaTime);
                if (!ProjectileMotion.IsShipWithinReach(StartPose.Position, CollisionSphere.Radius, RelativeVelocity.Linear, DeltaTime, TargetPose.Position, TargetShip))
                {
                    continue;
                }

                ProjectileSweepHitHandler ShipHit = new ProjectileSweepHitHandler(false, TargetShip.Simulation.Body);
                World.SweepSphere(CollisionSphere, StartPose, RelativeVelocity, DeltaTime, ref ShipHit);
                if (ShipHit.HasHit && ShipHit.HitTime < FirstHitTime)
                {
                    HookedShip = TargetShip;
                    FirstHitTime = ShipHit.HitTime;
                    HookPosition = StartPose.Position + RelativeVelocity.Linear * ShipHit.HitTime;
                    HookedShipPose = TargetPose;
                }
            }

            if (HookedShip == null)
            {
                return false;
            }

            AttachedLocalOffset = Vector3.Transform(HookPosition - HookedShipPose.Position, Quaternion.Conjugate(HookedShipPose.Orientation));
            AttachToShip(HookedShip, World);
            if (HookedShip != MagnetOwner)
            {
                Standings.AddWeaponHit(MagnetOwner, HookedShip, RacingWeapon.WeaponTypes.Magnet, Settings.CombatPoints);
            }

            return true;
        }

        /// <summary>
        /// A hook arms the magnet. The ship takes its resistance and its magnet stage rises.
        /// </summary>
        private void AttachToShip(Vehicule TargetShip, ShipWorld World)
        {
            Arm();
            AttachedShip = TargetShip;
            SetState(MagnetStates.Attached);
            TargetShip.Simulation.AttachMagnet(this, Settings.AttachResistance);
            FollowShip(World);
        }

        /// <summary>
        /// The magnet keeps its place on the ship's body and takes the body's velocity there.
        /// </summary>
        private void FollowShip(ShipWorld World)
        {
            BodyReference ShipBody = World.GetBody(AttachedShip.Simulation.Body);
            Vector3 WorldOffset = Vector3.Transform(AttachedLocalOffset, ShipBody.Pose.Orientation);
            Position = ShipBody.Pose.Position + WorldOffset;
            Velocity = ShipBody.Velocity.Linear + Vector3.Cross(ShipBody.Velocity.Angular, WorldOffset);
        }

        /// <summary>
        /// The explosion pushes the ship at the magnet's place for one frame of the original game, down when the magnet sits above the ship's center and up otherwise,
        /// and damages it on behalf of the magnet's owner.
        /// The magnet then lets go of the ship and falls dead.
        /// </summary>
        private void Explode(ShipWorld World)
        {
            BodyReference ShipBody = World.GetBody(AttachedShip.Simulation.Body);
            Vector3 WorldUp = ShipSimulationSpace.ToWorldAxes(Vector3.UnitZ);
            Vector3 WorldOffset = Position - ShipBody.Pose.Position;
            float UpForce = -Settings.ExplosionForce;
            if (Vector3.Dot(WorldOffset, WorldUp) < 0f)
            {
                UpForce = Settings.ExplosionForce;
            }

            ShipBody.ApplyImpulse(WorldUp * (UpForce / OriginalFramesPerSecond), WorldOffset);
            ShipBody.Awake = true;
            AttachedShip.TakeWeaponDamage(Settings.MaxDamageToVehicles, MagnetOwner);

            AttachedShip.Simulation.RemoveAttachedMagnet(this, Settings.AttachResistance);
            AttachedShip = null;
            HasExploded = true;
            SetState(MagnetStates.Dead);
        }
    }
}
