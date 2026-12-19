using System.Numerics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A small mass of the rope between the two spears, in world units.
    /// </summary>
    public class CableNode
    {
        public Vector3 Position;
        public Vector3 Velocity;

        public CableNode(Vector3 Position, Vector3 Velocity)
        {
            this.Position = Position;
            this.Velocity = Velocity;
        }
    }
}
