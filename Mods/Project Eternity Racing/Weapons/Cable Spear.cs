using System;
using System.Numerics;
using System.Collections.Generic;
using BepuPhysics;
using BepuPhysics.Collidables;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// One end of a cable, in world units. A free spear's collision sphere is swept against the ships' hulls, the other spears and the track:
    /// it hooks the first ship it touches, or the ship held by the first spear it touches that has hooked one, and slides on the track without bouncing,
    /// as the original's rigid body with the magnet's physical material. An earth spear hooks the track only, planted where it touched it.
    /// A spear keeps the orientation it was launched with, its owner's; an attached spear follows its ship, turning with it, and passes the rope's pull on to it.
    /// A spear stays attached for a limited time, then falls dead.
    /// A vampire spear never stops flying, stays in its owner's grip, cannot hook its owner nor a vampire, and drains the ship it hooks.
    /// </summary>
    public class CableSpear
    {
        public enum SpearStates { OwnerAttached, OwnerBuffer, Flying, ShipAttached, GroundAttached, Dead }

        /// <summary>
        /// Radius of the spear's collision sphere in simulation units, from the original spear mesh, and the height of its center above the spear's origin,
        /// along the spear's up.
        /// </summary>
        private const float CollisionRadius = 42.859f;
        private const float CollisionSphereHeight = 41.187f;
        /// <summary>
        /// The original spear's physical material, the magnet's. Its linear damping is applied by the cable's rope.
        /// </summary>
        public const float LinearDamping = 0.2f;
        private const float Restitution = 0f;
        private const float Friction = 0.7f;

        private readonly Sphere CollisionSphere;
        /// <summary>
        /// The sphere's center from the spear's origin on the spear's axes, in world units.
        /// </summary>
        private readonly Vector3 LocalCollisionSphereOffset;
        public readonly Vehicule CableOwner;
        public readonly bool IsVampireSpear;
        public SpearStates State { get; private set; }
        public Vector3 Position;
        public Vector3 Velocity;
        public Quaternion Orientation;
        /// <summary>
        /// The ship the spear is fixed to, its owner or a hooked ship, none when free or in the ground.
        /// </summary>
        public Vehicule AttachedShip { get; private set; }
        /// <summary>
        /// The ship the spear was last fixed to. It cannot hook that ship again.
        /// </summary>
        public Vehicule LastParentShip { get; private set; }
        public bool IsEarthSpear { get; private set; }
        private Vector3 AttachedLocalOffset;
        private Quaternion AttachedLocalOrientation;
        private Vector3 AttachedWorldOffset;
        private float StateTimer = 0f;

        /// <summary>
        /// Fixed to the track or to a ship, so that the rope pulls on what holds it.
        /// </summary>
        public bool IsAnchored
        {
            get
            {
                return State == SpearStates.OwnerAttached || State == SpearStates.ShipAttached || State == SpearStates.GroundAttached;
            }
        }

        /// <summary>
        /// Fixed to the track or to a ship other than through its owner's grip.
        /// </summary>
        public bool IsHooked
        {
            get
            {
                return State == SpearStates.ShipAttached || State == SpearStates.GroundAttached;
            }
        }

        public CableSpear(Vehicule CableOwner, bool IsVampireSpear)
        {
            this.CableOwner = CableOwner;
            this.IsVampireSpear = IsVampireSpear;

            CollisionSphere = new Sphere(CollisionRadius / ShipSimulationSpace.UnitsPerWorldUnit);
            LocalCollisionSphereOffset = ShipSimulationSpace.ToWorldUnits(new Vector3(0f, 0f, CollisionSphereHeight));
            Orientation = Quaternion.Identity;
        }

        public void Launch(Vector3 StartPosition, Quaternion StartOrientation, Vector3 StartVelocity)
        {
            Position = StartPosition;
            Orientation = StartOrientation;
            Velocity = StartVelocity;
            SetState(SpearStates.OwnerBuffer);
        }

        /// <summary>
        /// The local offset and orientation are on the ship body's axes, in world units.
        /// </summary>
        public void AttachToShip(Vehicule Ship, Vector3 LocalOffset, Quaternion LocalOrientation, SpearStates AttachedState)
        {
            AttachedShip = Ship;
            AttachedLocalOffset = LocalOffset;
            AttachedLocalOrientation = LocalOrientation;
            SetState(AttachedState);
        }

        /// <summary>
        /// Lets go of the owner. An earth spear then hooks the track and no ship.
        /// </summary>
        public void ReleaseFromOwner(bool IsEarthSpear)
        {
            this.IsEarthSpear = IsEarthSpear;
            LastParentShip = AttachedShip;
            AttachedShip = null;
            SetState(SpearStates.OwnerBuffer);
        }

        public void Detach()
        {
            if (AttachedShip != null)
            {
                LastParentShip = AttachedShip;
            }

            AttachedShip = null;
            SetState(SpearStates.Dead);
        }

        private void SetState(SpearStates NewState)
        {
            State = NewState;
            StateTimer = 0f;
        }

        /// <summary>
        /// The owner's grip lasts the owner attached time. A launched spear cannot hook its owner during the owner buffer time,
        /// then flies until the flight time runs out. A hooked spear lets go after the attached time.
        /// </summary>
        public void UpdateState(float DeltaTime, CableSettings Settings)
        {
            StateTimer += DeltaTime;

            switch (State)
            {
                case SpearStates.OwnerAttached:
                    if (!IsVampireSpear && StateTimer > Settings.OwnerAttachedTime)
                    {
                        Detach();
                    }
                    break;

                case SpearStates.OwnerBuffer:
                    if (!IsVampireSpear && StateTimer > Settings.OwnerBufferTime)
                    {
                        SetState(SpearStates.Flying);
                    }
                    break;

                case SpearStates.Flying:
                    if (StateTimer > Settings.FlightTime)
                    {
                        Detach();
                    }
                    break;

                case SpearStates.ShipAttached:
                case SpearStates.GroundAttached:
                    if (StateTimer > Settings.AttachedTime)
                    {
                        Detach();
                    }
                    break;
            }
        }

        /// <summary>
        /// Moves an attached spear with its ship: the point keeps its place and orientation on the body and takes the body's velocity there.
        /// </summary>
        public void FollowAnchor(ShipWorld World)
        {
            if (State == SpearStates.GroundAttached)
            {
                Velocity = Vector3.Zero;
                return;
            }

            if (AttachedShip == null)
            {
                return;
            }

            BodyReference ShipBody = World.GetBody(AttachedShip.Simulation.Body);
            AttachedWorldOffset = Vector3.Transform(AttachedLocalOffset, ShipBody.Pose.Orientation);
            Position = ShipBody.Pose.Position + AttachedWorldOffset;
            Orientation = Quaternion.Normalize(Quaternion.Concatenate(AttachedLocalOrientation, ShipBody.Pose.Orientation));
            Velocity = ShipBody.Velocity.Linear + Vector3.Cross(ShipBody.Velocity.Angular, AttachedWorldOffset);
        }

        /// <summary>
        /// Passes the rope's pull on the spear to the ship holding it, at the spear's place on the body.
        /// </summary>
        public void ApplyImpulseToAnchor(ShipWorld World, Vector3 Impulse)
        {
            if (AttachedShip == null)
            {
                return;
            }

            BodyReference ShipBody = World.GetBody(AttachedShip.Simulation.Body);
            ShipBody.ApplyImpulse(Impulse, AttachedWorldOffset);
            ShipBody.Awake = true;
        }

        /// <summary>
        /// Sweeps the spear's collision sphere along its path over the frame, from the previous position. A spear that is not an earth spear hooks the first ship
        /// it touched before the track, where it touched it, either the ship's hull or another spear that has hooked a ship. It cannot hook the hull of the ship
        /// it was last fixed to, nor its owner's during the owner buffer time, while a spear it touches passes on its ship whatever that ship is.
        /// Each ship's move over the frame is taken off the spear's. On the track, an earth spear is planted where it touched; another spear stops just off the track
        /// and slides on.
        /// </summary>
        public void HookAlongPath(Vector3 PreviousPosition, float DeltaTime, RaceStandings Standings, List<Cable> ListCable, ShipWorld World)
        {
            if ((State != SpearStates.OwnerBuffer && State != SpearStates.Flying) || DeltaTime <= 0f)
            {
                return;
            }

            Vector3 CollisionSphereOffset = Vector3.Transform(LocalCollisionSphereOffset, Orientation);
            Vector3 StartCenter = PreviousPosition + CollisionSphereOffset;
            BodyVelocity SweepVelocity = new BodyVelocity((Position - PreviousPosition) / DeltaTime);
            ProjectileSweepHitHandler TrackHit = new ProjectileSweepHitHandler(true, new BodyHandle());
            World.SweepSphere(CollisionSphere, new RigidPose(StartCenter), SweepVelocity, DeltaTime, ref TrackHit);

            float TrackHitTime = float.MaxValue;
            if (TrackHit.HasHit)
            {
                TrackHitTime = TrackHit.HitTime;
            }

            if (!IsEarthSpear)
            {
                float HullHitTime;
                Vehicule ShipHitByHull = GetShipHitAlongPath(StartCenter, SweepVelocity.Linear, TrackHitTime, DeltaTime, Standings, World, out HullHitTime);
                float SpearHitTime;
                Vehicule ShipHeldBySpear = GetShipHeldBySpearHitAlongPath(StartCenter, SweepVelocity.Linear, HullHitTime, DeltaTime, ListCable, World, out SpearHitTime);
                if (ShipHeldBySpear != null)
                {
                    HookShip(ShipHeldBySpear, StartCenter + SweepVelocity.Linear * SpearHitTime, SpearHitTime, World);
                    return;
                }

                if (ShipHitByHull != null)
                {
                    HookShip(ShipHitByHull, StartCenter + SweepVelocity.Linear * HullHitTime, HullHitTime, World);
                    return;
                }
            }

            if (!TrackHit.HasHit)
            {
                return;
            }

            Vector3 TrackNormal = ProjectileMotion.GetTrackNormal(TrackHit, SweepVelocity.Linear);
            Vector3 HitCenter = StartCenter + SweepVelocity.Linear * TrackHit.HitTime;
            if (IsEarthSpear)
            {
                Position = HitCenter - TrackNormal * CollisionSphere.Radius;
                if (!TrackHit.IsAtStart)
                {
                    Position = TrackHit.HitLocation;
                }

                Velocity = Vector3.Zero;
                SetState(SpearStates.GroundAttached);
                return;
            }

            Position = HitCenter + TrackNormal * ProjectileMotion.TrackSeparation - CollisionSphereOffset;
            Velocity = ProjectileMotion.GetBouncedVelocity(Velocity, TrackNormal, Restitution, Friction);
        }

        /// <summary>
        /// The ship whose hull the sphere touched first on its way from the start center at the sweep velocity, before the time limit, none when no hull was touched.
        /// The hit time is the limit when no hull was touched. Ships out of reach are not swept.
        /// </summary>
        private Vehicule GetShipHitAlongPath(Vector3 StartCenter, Vector3 SweepVelocity, float HitTimeLimit, float DeltaTime, RaceStandings Standings, ShipWorld World, out float HitTime)
        {
            Vehicule HitShip = null;
            HitTime = HitTimeLimit;
            RigidPose StartPose = new RigidPose(StartCenter);
            RigidPose EndPose = new RigidPose(StartCenter + SweepVelocity * DeltaTime);

            foreach (RaceProgress ShipProgress in Standings.ListRaceProgress)
            {
                Vehicule TargetShip = ShipProgress.Ship;
                if (!CanHookShip(TargetShip))
                {
                    continue;
                }

                BodyReference TargetBody = World.GetBody(TargetShip.Simulation.Body);
                RigidPose RelativeEndPose = ProjectileMotion.GetShipRelativePose(EndPose, TargetBody.Pose, TargetBody.Velocity, DeltaTime);
                BodyVelocity RelativeVelocity = new BodyVelocity((RelativeEndPose.Position - StartCenter) / DeltaTime);
                if (!ProjectileMotion.IsShipWithinReach(StartCenter, CollisionSphere.Radius, RelativeVelocity.Linear, DeltaTime, TargetBody.Pose.Position, TargetShip))
                {
                    continue;
                }

                ProjectileSweepHitHandler ShipHit = new ProjectileSweepHitHandler(false, TargetShip.Simulation.Body);
                World.SweepSphere(CollisionSphere, StartPose, RelativeVelocity, DeltaTime, ref ShipHit);
                if (ShipHit.HasHit && ShipHit.HitTime < HitTime)
                {
                    HitShip = TargetShip;
                    HitTime = ShipHit.HitTime;
                }
            }

            return HitShip;
        }

        /// <summary>
        /// The ship held by the spear that has hooked a ship whose sphere this one's touched first on its way, before the time limit, none when no such spear was touched.
        /// The hit time is the limit when no such spear was touched.
        /// </summary>
        private Vehicule GetShipHeldBySpearHitAlongPath(Vector3 StartCenter, Vector3 SweepVelocity, float HitTimeLimit, float DeltaTime, List<Cable> ListCable, ShipWorld World, out float HitTime)
        {
            Vehicule HeldShip = null;
            HitTime = HitTimeLimit;

            foreach (Cable ActiveCable in ListCable)
            {
                float FrontSpearHitTime = GetHookedSpearHitTime(ActiveCable.FrontSpear, StartCenter, SweepVelocity, DeltaTime, World);
                if (FrontSpearHitTime < HitTime)
                {
                    HeldShip = ActiveCable.FrontSpear.AttachedShip;
                    HitTime = FrontSpearHitTime;
                }

                float BackSpearHitTime = GetHookedSpearHitTime(ActiveCable.BackSpear, StartCenter, SweepVelocity, DeltaTime, World);
                if (BackSpearHitTime < HitTime)
                {
                    HeldShip = ActiveCable.BackSpear.AttachedShip;
                    HitTime = BackSpearHitTime;
                }
            }

            return HeldShip;
        }

        /// <summary>
        /// When this spear's sphere, from the start center at the sweep velocity, touches the sphere of a spear that has hooked a ship, which moves with its ship.
        /// The largest float when it does not touch it over the frame, or when the target has not hooked a ship.
        /// </summary>
        private float GetHookedSpearHitTime(CableSpear TargetSpear, Vector3 StartCenter, Vector3 SweepVelocity, float DeltaTime, ShipWorld World)
        {
            if (TargetSpear == this || TargetSpear.State != SpearStates.ShipAttached)
            {
                return float.MaxValue;
            }

            BodyReference TargetShipBody = World.GetBody(TargetSpear.AttachedShip.Simulation.Body);
            Vector3 TargetWorldOffset = Vector3.Transform(TargetSpear.AttachedLocalOffset, TargetShipBody.Pose.Orientation);
            Quaternion TargetOrientation = Quaternion.Concatenate(TargetSpear.AttachedLocalOrientation, TargetShipBody.Pose.Orientation);
            Vector3 TargetCenterOffset = TargetWorldOffset + Vector3.Transform(TargetSpear.LocalCollisionSphereOffset, TargetOrientation);
            Vector3 TargetCenterVelocity = TargetShipBody.Velocity.Linear + Vector3.Cross(TargetShipBody.Velocity.Angular, TargetCenterOffset);

            Vector3 Gap = StartCenter - (TargetShipBody.Pose.Position + TargetCenterOffset);
            Vector3 ClosingVelocity = SweepVelocity - TargetCenterVelocity;
            float TouchDistance = CollisionSphere.Radius + TargetSpear.CollisionSphere.Radius;
            float GapExcess = Vector3.Dot(Gap, Gap) - TouchDistance * TouchDistance;
            if (GapExcess <= 0f)
            {
                return 0f;
            }

            float ClosingSpeedSquared = Vector3.Dot(ClosingVelocity, ClosingVelocity);
            float HalfGapChange = Vector3.Dot(Gap, ClosingVelocity);
            float Discriminant = HalfGapChange * HalfGapChange - ClosingSpeedSquared * GapExcess;
            if (ClosingSpeedSquared <= 0f || HalfGapChange >= 0f || Discriminant < 0f)
            {
                return float.MaxValue;
            }

            float TouchTime = (-HalfGapChange - MathF.Sqrt(Discriminant)) / ClosingSpeedSquared;
            if (TouchTime > DeltaTime)
            {
                return float.MaxValue;
            }

            return TouchTime;
        }

        /// <summary>
        /// Fixes the spear to the ship where its sphere's center was at the hit time, with the spear's orientation, on the ship's place at that time.
        /// A vampire spear starts draining the ship it hooks, unless that ship is its owner or a vampire.
        /// </summary>
        private void HookShip(Vehicule HookedShip, Vector3 HitCenter, float HitTime, ShipWorld World)
        {
            BodyReference HookedShipBody = World.GetBody(HookedShip.Simulation.Body);
            RigidPose HookedShipPose = ProjectileMotion.GetPoseAtTime(HookedShipBody.Pose, HookedShipBody.Velocity, HitTime);
            Quaternion WorldToShip = Quaternion.Conjugate(HookedShipPose.Orientation);
            Vector3 HitPosition = HitCenter - Vector3.Transform(LocalCollisionSphereOffset, Orientation);
            Vector3 LocalOffset = Vector3.Transform(HitPosition - HookedShipPose.Position, WorldToShip);

            AttachToShip(HookedShip, LocalOffset, Quaternion.Normalize(Quaternion.Concatenate(Orientation, WorldToShip)), SpearStates.ShipAttached);
            FollowAnchor(World);
            if (IsVampireSpear && HookedShip != CableOwner && !HookedShip.IsVampire && !HookedShip.Drain.IsHooked)
            {
                HookedShip.Drain.Start(this, CableOwner);
            }
        }

        /// <summary>
        /// The owner can only be hooked by a spear past its owner buffer time, which a vampire spear never reaches. A vampire spear skips vampires.
        /// No spear hooks a ship behind an active barrier.
        /// </summary>
        private bool CanHookShip(Vehicule TargetShip)
        {
            if (TargetShip == LastParentShip || TargetShip.Simulation.HasActiveBarrier || (State == SpearStates.OwnerBuffer && TargetShip == CableOwner))
            {
                return false;
            }

            return !IsVampireSpear || !TargetShip.IsVampire;
        }
    }
}
