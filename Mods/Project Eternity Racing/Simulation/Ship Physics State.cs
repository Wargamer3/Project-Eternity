using System.Numerics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Body state read at the start of the frame, in simulation space.
    /// LocalAngleUp holds the angle between each local axis and the world's up.
    /// </summary>
    public class ShipPhysicsState
    {
        public Vector3 Position;
        public Vector3 LinearVelocity;
        public float LinearVelocityMagnitude;
        public Vector3 LinearVelocityDirection;
        public Vector3 LinearVelocityHorizontalDirection;
        public Vector3 AngularVelocity;
        public Vector3 LocalX;
        public Vector3 LocalY;
        public Vector3 LocalZ;
        public Vector3 LocalHorizontalX;
        public Vector3 LocalHorizontalY;
        public Vector3 LocalAngleUp;
    }
}
