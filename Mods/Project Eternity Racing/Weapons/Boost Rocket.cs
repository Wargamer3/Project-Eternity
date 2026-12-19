using System;
using System.Numerics;
using BepuPhysics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A rocket fixed to its owner that pushes it along its nose, with the boost force scaled by the ship's boost rocket force multiplier.
    /// It ramps up for a second and keeps full thrust until the boost time, both pushing. Its thruster then shrinks, without push, for up to a second,
    /// and the spent rocket stays attached until the attached time runs out: the boost time, the ramp-down second and the remain attached time.
    /// A ship being reset is not pushed. Firing alternate fire again refuels an attached rocket.
    /// </summary>
    public class BoostRocket
    {
        public enum BoostRocketStates { RampUp, FullThrust, RampDown, StillAttached }

        private const float RampUpTime = 1f;
        private const float ThrustRampDownTime = 1f;
        private const float MaxThrusterScale = 5f;
        private const float ThrusterShrinkRate = 5f;
        /// <summary>
        /// The ramp down shrinks the thruster once per frame of the original game. Its tick rate is smoothed between 22 and 62 frames per second; 30 is assumed.
        /// </summary>
        private const float RampDownFramesPerSecond = 30f;

        private readonly RocketSettings Settings;
        public readonly Vehicule RocketOwner;
        private readonly float AttachedTimeLimit;
        public BoostRocketStates State { get; private set; }
        /// <summary>
        /// Size of the thruster flame. It shrinks with the time since the boost time on each frame of the original game in the ramp-down, so it may end it early.
        /// </summary>
        public float ThrusterScale { get; private set; }
        /// <summary>
        /// Time since the rocket was fired or last refuelled.
        /// </summary>
        public float BoostTimer { get; private set; }
        private float AttachedTimer;

        public bool IsFinished
        {
            get
            {
                return AttachedTimer <= 0f;
            }
        }

        public BoostRocket(RocketSettings Settings, Vehicule RocketOwner)
        {
            this.Settings = Settings;
            this.RocketOwner = RocketOwner;

            AttachedTimeLimit = Settings.BoostTime + ThrustRampDownTime + Settings.RemainAttachedTime;
            AttachedTimer = AttachedTimeLimit;
            State = BoostRocketStates.RampUp;
            ThrusterScale = MaxThrusterScale;
        }

        /// <summary>
        /// A rocket still thrusting boosts again for the full boost time. A spent rocket starts over from its ramp-up.
        /// A rocket ramping down returns to full thrust without its boost timer going back, so it ramps down again on its next update,
        /// its thruster grown back to full size.
        /// </summary>
        public void Refuel()
        {
            switch (State)
            {
                case BoostRocketStates.RampUp:
                case BoostRocketStates.FullThrust:
                    AttachedTimer = AttachedTimeLimit;
                    BoostTimer = 0f;
                    break;

                case BoostRocketStates.RampDown:
                    State = BoostRocketStates.FullThrust;
                    AttachedTimer = AttachedTimeLimit - ThrustRampDownTime;
                    ThrusterScale = MaxThrusterScale;
                    break;

                case BoostRocketStates.StillAttached:
                    State = BoostRocketStates.RampUp;
                    AttachedTimer = AttachedTimeLimit;
                    BoostTimer = 0f;
                    break;
            }
        }

        /// <summary>
        /// An EMP ends the boost and the rocket is gone.
        /// </summary>
        public void KillByEMP()
        {
            AttachedTimer = 0f;
        }

        public void Update(float DeltaTime, ShipWorld World)
        {
            BoostTimer += DeltaTime;
            AttachedTimer -= DeltaTime;
            if (AttachedTimer <= 0f)
            {
                return;
            }

            switch (State)
            {
                case BoostRocketStates.RampUp:
                    PushOwner(DeltaTime, World);
                    ThrusterScale = Math.Clamp(MaxThrusterScale - BoostTimer, 0f, MaxThrusterScale);
                    if (BoostTimer > RampUpTime)
                    {
                        State = BoostRocketStates.FullThrust;
                    }

                    break;

                case BoostRocketStates.FullThrust:
                    PushOwner(DeltaTime, World);
                    if (BoostTimer > Settings.BoostTime)
                    {
                        State = BoostRocketStates.RampDown;
                    }

                    break;

                case BoostRocketStates.RampDown:
                    float RampDownTime = BoostTimer - Settings.BoostTime;
                    if (RampDownTime < ThrustRampDownTime && ThrusterScale > 0f)
                    {
                        ThrusterScale = MathF.Max(ThrusterScale - RampDownTime * ThrusterShrinkRate * RampDownFramesPerSecond * DeltaTime, 0f);
                    }
                    else
                    {
                        ThrusterScale = 0f;
                        State = BoostRocketStates.StillAttached;
                    }

                    break;
            }
        }

        private void PushOwner(float DeltaTime, ShipWorld World)
        {
            if (RocketOwner.Simulation.IsKinematic())
            {
                return;
            }

            float BoostForce = Settings.BoostForce * RocketOwner.Simulation.AttachedProjectile.BoostRocketForceMultiplier;
            BodyReference OwnerBody = World.GetBody(RocketOwner.Simulation.Body);
            OwnerBody.ApplyLinearImpulse(ShipSimulationSpace.ToWorldAxes(RocketOwner.Simulation.PhysicsState.LocalX) * (BoostForce * DeltaTime));
            OwnerBody.Awake = true;
        }
    }
}
