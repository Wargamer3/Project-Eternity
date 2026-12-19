using System.Numerics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Forces, torques and velocity change computed this frame, in simulation space.
    /// </summary>
    public class ShipForces
    {
        public Vector3 AirDragForce;
        public Vector3 ThrustForce;
        public Vector3 NegativeGravityForce;
        public Vector3 AntiGravityForce;
        public Vector3 VerticalVelocityDampForce;
        public Vector3 UprightForce;
        public Vector3 BarrelRollForce;
        public Vector3 ProjectilesForce;
        public Vector3 RollGroundCompensationTorque;
        public Vector3 PitchGroundCompensationTorque;
        public Vector3 HorizontalOrientationTorque;
        public Vector3 AngularDampTorque;
        public Vector3 UserPitchTorque;
        public Vector3 UserRollTorque;
        public Vector3 UserTurnTorque;
        public Vector3 CentripetalRollTorque;
        public Vector3 BarrelRollTorque;
        public Vector3 ProjectilesTorque;
        public Vector3 CentripetalVelocityChange;

        public void Clear()
        {
            AirDragForce = Vector3.Zero;
            ThrustForce = Vector3.Zero;
            NegativeGravityForce = Vector3.Zero;
            AntiGravityForce = Vector3.Zero;
            VerticalVelocityDampForce = Vector3.Zero;
            UprightForce = Vector3.Zero;
            BarrelRollForce = Vector3.Zero;
            ProjectilesForce = Vector3.Zero;
            RollGroundCompensationTorque = Vector3.Zero;
            PitchGroundCompensationTorque = Vector3.Zero;
            HorizontalOrientationTorque = Vector3.Zero;
            AngularDampTorque = Vector3.Zero;
            UserPitchTorque = Vector3.Zero;
            UserRollTorque = Vector3.Zero;
            UserTurnTorque = Vector3.Zero;
            CentripetalRollTorque = Vector3.Zero;
            BarrelRollTorque = Vector3.Zero;
            ProjectilesTorque = Vector3.Zero;
            CentripetalVelocityChange = Vector3.Zero;
        }

        public Vector3 GetForceSum()
        {
            return AirDragForce + ThrustForce + NegativeGravityForce + AntiGravityForce + VerticalVelocityDampForce + UprightForce + BarrelRollForce + ProjectilesForce;
        }

        public Vector3 GetTorqueSum()
        {
            return RollGroundCompensationTorque + PitchGroundCompensationTorque + HorizontalOrientationTorque + AngularDampTorque + UserPitchTorque + UserRollTorque + UserTurnTorque
                + CentripetalRollTorque + BarrelRollTorque + ProjectilesTorque;
        }
    }
}
