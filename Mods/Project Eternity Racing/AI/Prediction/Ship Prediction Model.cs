using System;
using System.Numerics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Simplified flight of a ship on the horizontal plane: yaw from the turn torque and its damping,
    /// air drag against the velocity, thrust or braking, the centripetal turn of the velocity toward the nose
    /// and the sideways push of the roll.
    /// It reads the constants of the ship's simulation.
    /// </summary>
    public class ShipPredictionModel
    {
        private const float BrakeSpeedFraction = 0.05f;
        private const float ReverseThrustFraction = 0.9f;

        private readonly ShipSimulation Simulation;
        private readonly float InverseMass;

        public ShipPredictionModel(ShipSimulation Simulation)
        {
            this.Simulation = Simulation;

            InverseMass = 1f / Simulation.Physics.Mass;
        }

        /// <summary>
        /// A negative thrust brakes, or reverses once slow. WeaponBoostForce is the push of a boosting weapon, in simulation units.
        /// The new location is added to the trajectory.
        /// </summary>
        public void Step(PredictedShipState State, float Turn, float Thrust, float Roll, float DeltaTime, Vector2 WeaponBoostForce)
        {
            Vector2 OldForward = State.Forward;
            Vector2 LateralVelocityChange = GetLateralVelocityChange(State, Roll, DeltaTime);
            Vector2 ForceSum = GetAirDrag(State) + GetThrustForce(State, Thrust, DeltaTime) + WeaponBoostForce;
            Vector2 VelocityChange = ForceSum * (InverseMass * DeltaTime) + GetCentripetalVelocityChange(State, DeltaTime) + LateralVelocityChange;

            State.Position += State.Velocity * DeltaTime + VelocityChange * (0.5f * DeltaTime);
            State.SetVelocity(State.Velocity + VelocityChange);
            if (float.IsNaN(State.Speed))
            {
                State.Speed = 0f;
                State.VelocityDirection = OldForward;
            }

            AdvanceHeading(State, Turn, DeltaTime);

            State.ListTrajectoryLocation.Add(new Vector3(State.Position.X, State.Position.Y, State.StartLocation.Z));
        }

        /// <summary>
        /// The roll pushes the velocity toward the right of the nose, more at speed, without making it faster.
        /// </summary>
        private Vector2 GetLateralVelocityChange(PredictedShipState State, float Roll, float DeltaTime)
        {
            Vector2 Velocity = State.Velocity;
            Vector2 Right = new Vector2(-State.Forward.Y, State.Forward.X);
            float SpeedFraction = Math.Clamp(State.Speed / Simulation.MaxSpeed, -1f, 1f);
            float Push = DeltaTime * Roll * SpeedFraction * Simulation.LateralForce.LateralForce * Simulation.LateralForceUpgradeMultiplier;
            Vector2 PushedVelocity = Velocity + Right * Push;

            float PushedSpeedSquared = PushedVelocity.LengthSquared();
            if (PushedSpeedSquared < 1e-8f)
            {
                return -Velocity;
            }

            float PushedSpeed = MathF.Sqrt(PushedSpeedSquared);
            if (PushedSpeed > State.Speed)
            {
                PushedVelocity *= State.Speed / PushedSpeed;
            }

            return PushedVelocity - Velocity;
        }

        /// <summary>
        /// Both drag terms push against the whole velocity, scaled by its forward and sideways parts.
        /// </summary>
        private Vector2 GetAirDrag(PredictedShipState State)
        {
            AirDragConstants AirDrag = Simulation.AirDrag;
            Vector2 Velocity = State.Velocity;
            Vector2 Forward = State.Forward;
            float ForwardSpeed = Vector2.Dot(Forward, Velocity);
            float SidewaysSpeed = Forward.Y * Velocity.X - Forward.X * Velocity.Y;

            float AIDrag = Simulation.AIDragMultiplier;
            Vector2 ForwardDrag = -Velocity * (0.5f * MathF.Abs(ForwardSpeed) * Simulation.GetForwardDragCoefficient() * AIDrag);
            Vector2 SidewaysDrag = -Velocity * (0.5f * MathF.Abs(SidewaysSpeed) * AirDrag.RightDragCoefficient * AIDrag);

            return ForwardDrag + SidewaysDrag;
        }

        /// <summary>
        /// Braking pushes against the velocity. Forward thrust spends the brake boost.
        /// </summary>
        private Vector2 GetThrustForce(PredictedShipState State, float Thrust, float DeltaTime)
        {
            ThrustConstants ThrustConstants = Simulation.Thrust;
            Vector2 Force = Vector2.Zero;
            float ThrustMultiplier = 1f;
            float BrakeBoostMultiplier = 1f;
            bool IsReversing = false;

            if (Thrust < 0f)
            {
                if (!State.IsReversing && State.Speed >= BrakeSpeedFraction * Simulation.MaxSpeed)
                {
                    ThrustMultiplier = 0f;
                    Force = State.VelocityDirection * (ThrustConstants.BrakingForce * Simulation.BrakeUpgradeMultiplier * Thrust);
                }
                else
                {
                    IsReversing = true;
                    ThrustMultiplier = ReverseThrustFraction;
                }
            }
            else if (State.BrakeBoostTime > 0f)
            {
                State.BrakeBoostTime = MathF.Max(State.BrakeBoostTime - DeltaTime, 0f);
                BrakeBoostMultiplier = Simulation.GetBrakeBoostMultiplier();
            }

            float HeightThrust = Thrust;
            if (State.GroundHeight > ThrustConstants.MaxThrustHeight)
            {
                HeightThrust = 0f;
            }

            float BoostFactor = GetBoostFactor(State, IsReversing);
            float FullThrustForce = ThrustConstants.ThrustForce * Simulation.ThrustUpgradeMultiplier * Simulation.AIThrustMultiplier;
            float ThrustMagnitude = FullThrustForce * HeightThrust * ThrustMultiplier * BoostFactor * BoostFactor * BrakeBoostMultiplier;

            return Force + State.Forward * ThrustMagnitude;
        }

        /// <summary>
        /// Extra thrust at low forward speed, MaxBoostFactor at rest down to 1 at BoostVelocityThreshold of the top speed.
        /// </summary>
        private float GetBoostFactor(PredictedShipState State, bool IsReversing)
        {
            ThrustConstants ThrustConstants = Simulation.Thrust;
            float ForwardSpeed = MathF.Max(Vector2.Dot(State.Forward, State.Velocity), 0f);
            float BoostSpeed = ThrustConstants.BoostVelocityThreshold * Simulation.MaxSpeed;

            if (!IsReversing && ForwardSpeed < BoostSpeed)
            {
                return ThrustConstants.MaxBoostFactor + (1f - ThrustConstants.MaxBoostFactor) * ForwardSpeed / BoostSpeed;
            }

            return 1f;
        }

        /// <summary>
        /// Turns the velocity toward the nose, as the full simulation does.
        /// </summary>
        private Vector2 GetCentripetalVelocityChange(PredictedShipState State, float DeltaTime)
        {
            Vector2 VelocityDirection = State.VelocityDirection;
            Vector2 Forward = State.Forward;
            float Cosine = Vector2.Dot(VelocityDirection, Forward);
            float Sine = VelocityDirection.Y * Forward.X - VelocityDirection.X * Forward.Y;
            if (Cosine < 0f)
            {
                Cosine = -Cosine;
                Sine = -Sine;
            }

            float TurnWeight = Simulation.Centripetal.TurningWeight * Simulation.AITurningMultiplier * Simulation.TurningWeightUpgradeMultiplier;
            float TurnSine = Math.Clamp(TurnWeight * Cosine * DeltaTime * Sine, -1f, 1f);
            float TurnCosine = MathF.Sqrt(1f - TurnSine * TurnSine);
            Vector2 Velocity = State.Velocity;

            return new Vector2(TurnCosine * Velocity.X + TurnSine * Velocity.Y - Velocity.X, TurnCosine * Velocity.Y - TurnSine * Velocity.X - Velocity.Y);
        }

        /// <summary>
        /// Exact solution of the yaw rate under a constant turn torque and a damping torque proportional to the rate.
        /// </summary>
        private void AdvanceHeading(PredictedShipState State, float Turn, float DeltaTime)
        {
            UserTorqueConstants UserTorque = Simulation.UserTorque;
            float SpeedFraction = State.Speed / Simulation.MaxSpeed;
            float TurnGain = UserTorque.TurningSpeedFraction * Math.Clamp(1f - SpeedFraction, 0f, 1f) + (1f - UserTorque.TurningSpeedFraction);
            float Torque = Turn * TurnGain * UserTorque.TurningTorque * Simulation.TurningTorqueUpgradeMultiplier;
            float YawDamp = Simulation.AngularDampTorque.AngularVelocityYawDampFactor;
            float YawInertia = Simulation.Physics.YawInertia;

            float SteadyYawRate = Torque / YawDamp;
            float YawRateOffset = (YawDamp * State.YawRate - Torque) * YawInertia / (YawDamp * YawDamp);
            float Decay = MathF.Exp(-YawDamp / YawInertia * DeltaTime);

            State.Heading += SteadyYawRate * DeltaTime + (1f - Decay) * YawRateOffset;
            State.YawRate = SteadyYawRate + Decay * (State.YawRate - SteadyYawRate);
            State.Forward = new Vector2(MathF.Cos(State.Heading), MathF.Sin(State.Heading));
        }
    }
}
