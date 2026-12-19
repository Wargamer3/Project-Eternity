using System.Numerics;
using BepuPhysics.Collidables;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A contact between two collidables, placed from A's position in world units, with its normal.
    /// A value, so logging the contacts of a step allocates nothing once the log's list has grown.
    /// </summary>
    public struct ShipContact
    {
        public readonly CollidableReference A;
        public readonly CollidableReference B;
        public readonly Vector3 OffsetFromA;
        public readonly Vector3 Normal;

        public ShipContact(CollidableReference A, CollidableReference B, Vector3 OffsetFromA, Vector3 Normal)
        {
            this.A = A;
            this.B = B;
            this.OffsetFromA = OffsetFromA;
            this.Normal = Normal;
        }
    }
}
