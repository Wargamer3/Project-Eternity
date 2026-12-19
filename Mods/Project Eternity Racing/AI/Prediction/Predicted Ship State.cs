using System;
using System.Collections.Generic;
using System.Numerics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Planar copy of a ship that the bot steps forward to test an input. Height stays at the start height
    /// and the ground height is the one under the ship when the prediction starts.
    /// </summary>
    public class PredictedShipState
    {
        public Vector2 Position;
        public Vector2 Forward;
        /// <summary>
        /// Radians, never wrapped.
        /// </summary>
        public float Heading;
        public Vector2 Velocity;
        public Vector2 VelocityDirection;
        public float Speed;
        public float YawRate;
        public bool IsReversing;
        public float BrakeBoostTime;
        public float GroundHeight;
        public Vector3 StartLocation;
        /// <summary>
        /// Start location followed by one location per step, all at the start height.
        /// </summary>
        public readonly List<Vector3> ListTrajectoryLocation;

        public PredictedShipState()
        {
            ListTrajectoryLocation = new List<Vector3>();
        }

        public void Initialize(ShipSimulation Simulation)
        {
            ShipPhysicsState PhysicsState = Simulation.PhysicsState;

            Position = new Vector2(PhysicsState.Position.X, PhysicsState.Position.Y);
            SetVelocity(new Vector2(PhysicsState.LinearVelocity.X, PhysicsState.LinearVelocity.Y));

            Vector2 HorizontalForward = new Vector2(PhysicsState.LocalX.X, PhysicsState.LocalX.Y);
            float HorizontalForwardLength = HorizontalForward.Length();
            Forward = Vector2.Zero;
            if (HorizontalForwardLength >= 1e-8f)
            {
                Forward = HorizontalForward / HorizontalForwardLength;
            }

            Heading = MathF.Atan2(Forward.Y, Forward.X);
            YawRate = PhysicsState.AngularVelocity.Z;
            IsReversing = Simulation.IsReversing;
            BrakeBoostTime = Simulation.BrakeBoost.BrakeBoostTime;
            GroundHeight = Simulation.Ground.Height;
            StartLocation = PhysicsState.Position;

            ListTrajectoryLocation.Clear();
            ListTrajectoryLocation.Add(StartLocation);
        }

        /// <summary>
        /// Speed and direction follow the velocity. A velocity of length one is kept as its own direction.
        /// </summary>
        public void SetVelocity(Vector2 NewVelocity)
        {
            Velocity = NewVelocity;

            float LengthSquared = NewVelocity.LengthSquared();
            if (LengthSquared == 1f)
            {
                Speed = 1f;
                VelocityDirection = NewVelocity;
            }
            else if (LengthSquared < 1e-8f)
            {
                Speed = 0f;
                VelocityDirection = Vector2.Zero;
            }
            else
            {
                Speed = MathF.Sqrt(LengthSquared);
                VelocityDirection = NewVelocity / Speed;
            }
        }

        public Vector3 GetLastLocation()
        {
            return ListTrajectoryLocation[ListTrajectoryLocation.Count - 1];
        }
    }
}
