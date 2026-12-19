using System;
using System.Numerics;
using BepuPhysics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The motion of a loose rocket or magnet, which the original runs as a PhysX rigid body with its own physical material.
    /// The body loses its material's linear damping share of its velocity each second. A contact with the track takes away the speed into the track
    /// and sends back that speed times the material's restitution, and friction against the sliding takes the material's friction times the contact's push.
    /// The track and the hulls have no restitution and a low friction, and a contact takes the higher of the two materials' values, so the projectile's own values hold.
    /// A projectile's shape is swept against a ship in the ship's place at the start of the frame, after taking the ship's own move over the frame,
    /// from the ship's velocities, off the projectile's.
    /// </summary>
    public static class ProjectileMotion
    {
        /// <summary>
        /// Distance kept from the track after a contact, in world units, so that the next sweep starts apart from it.
        /// </summary>
        public const float TrackSeparation = 0.01f;

        public static Vector3 GetDampedVelocity(Vector3 Velocity, float LinearDamping, float DeltaTime)
        {
            return Velocity * MathF.Max(1f - LinearDamping * DeltaTime, 0f);
        }

        /// <summary>
        /// The velocity after a contact with the track, whose normal points out of the track.
        /// </summary>
        public static Vector3 GetBouncedVelocity(Vector3 Velocity, Vector3 TrackNormal, float Restitution, float Friction)
        {
            float SpeedIntoTrack = -Vector3.Dot(Velocity, TrackNormal);
            if (SpeedIntoTrack <= 0f)
            {
                return Velocity;
            }

            Vector3 SlidingVelocity = Velocity + TrackNormal * SpeedIntoTrack;
            float SlidingSpeed = SlidingVelocity.Length();
            float FrictionSpeedLoss = Friction * SpeedIntoTrack * (1f + Restitution);
            Vector3 BouncedVelocity = TrackNormal * (SpeedIntoTrack * Restitution);
            if (SlidingSpeed > FrictionSpeedLoss)
            {
                BouncedVelocity += SlidingVelocity * (1f - FrictionSpeedLoss / SlidingSpeed);
            }

            return BouncedVelocity;
        }

        /// <summary>
        /// The normal of the track at a hit, facing against the sweep's velocity. A shape that touched the track at the start of its sweep has no normal,
        /// and the world's up is taken.
        /// </summary>
        public static Vector3 GetTrackNormal(ProjectileSweepHitHandler TrackHit, Vector3 SweepVelocity)
        {
            if (TrackHit.IsAtStart || TrackHit.HitNormal == Vector3.Zero)
            {
                return ShipSimulationSpace.ToWorldAxes(Vector3.UnitZ);
            }

            Vector3 TrackNormal = Vector3.Normalize(TrackHit.HitNormal);
            if (Vector3.Dot(TrackNormal, SweepVelocity) > 0f)
            {
                return -TrackNormal;
            }

            return TrackNormal;
        }

        /// <summary>
        /// The constant velocities that take a shape from the start pose to the end pose over the duration, turning about the world's axes as Bepu's sweep does.
        /// </summary>
        public static BodyVelocity GetSweepVelocity(RigidPose StartPose, RigidPose EndPose, float Duration)
        {
            Vector3 LinearVelocity = (EndPose.Position - StartPose.Position) / Duration;
            Quaternion Turn = Quaternion.Concatenate(Quaternion.Conjugate(StartPose.Orientation), EndPose.Orientation);
            if (Turn.W < 0f)
            {
                Turn = Quaternion.Negate(Turn);
            }

            Vector3 TurnAxis = new Vector3(Turn.X, Turn.Y, Turn.Z);
            float HalfTurnSine = TurnAxis.Length();
            if (HalfTurnSine <= 0f)
            {
                return new BodyVelocity(LinearVelocity);
            }

            float TurnAngle = 2f * MathF.Atan2(HalfTurnSine, Turn.W);

            return new BodyVelocity(LinearVelocity, TurnAxis / HalfTurnSine * (TurnAngle / Duration));
        }

        /// <summary>
        /// The pose a shape moving at the velocities from the start pose reaches after the time.
        /// </summary>
        public static RigidPose GetPoseAtTime(RigidPose StartPose, BodyVelocity Velocity, float Time)
        {
            Quaternion Orientation = StartPose.Orientation;
            float AngularSpeed = Velocity.Angular.Length();
            if (AngularSpeed > 0f)
            {
                Quaternion Turn = Quaternion.CreateFromAxisAngle(Velocity.Angular / AngularSpeed, AngularSpeed * Time);
                Orientation = Quaternion.Normalize(Quaternion.Concatenate(StartPose.Orientation, Turn));
            }

            return new RigidPose(StartPose.Position + Velocity.Linear * Time, Orientation);
        }

        /// <summary>
        /// The pose a projectile ends the frame in, seen from the ship's place at the start of the frame: the ship's move over the frame at its velocities is undone,
        /// so that a sweep against the still ship meets it where the moving ship would.
        /// </summary>
        public static RigidPose GetShipRelativePose(RigidPose ProjectilePose, RigidPose ShipStartPose, BodyVelocity ShipVelocity, float Duration)
        {
            RigidPose ShipEndPose = GetPoseAtTime(ShipStartPose, ShipVelocity, Duration);
            Quaternion EndToStartTurn = Quaternion.Concatenate(Quaternion.Conjugate(ShipEndPose.Orientation), ShipStartPose.Orientation);
            Vector3 RelativePosition = ShipStartPose.Position + Vector3.Transform(ProjectilePose.Position - ShipEndPose.Position, EndToStartTurn);
            Quaternion RelativeOrientation = Quaternion.Normalize(Quaternion.Concatenate(ProjectilePose.Orientation, EndToStartTurn));

            return new RigidPose(RelativePosition, RelativeOrientation);
        }

        /// <summary>
        /// Whether a projectile bounded by its radius around its start position can reach the ship's hull over its move relative to the ship, so that the ships
        /// out of reach are not swept. The hull box is bounded by a sphere around the ship's origin. Positions, radius and velocity are in world units.
        /// </summary>
        public static bool IsShipWithinReach(Vector3 ProjectileStartPosition, float ProjectileBoundingRadius, Vector3 RelativeVelocity, float Duration, Vector3 ShipPosition, Vehicule TargetShip)
        {
            float ShipBoundingRadius = TargetShip.Simulation.WorldHullCenter.Length() + TargetShip.Simulation.WorldHullSize.Length() * 0.5f;
            float ReachDistance = ShipBoundingRadius + ProjectileBoundingRadius + RelativeVelocity.Length() * Duration;

            return Vector3.DistanceSquared(ProjectileStartPosition, ShipPosition) <= ReachDistance * ReachDistance;
        }
    }
}
