using System.Collections.Generic;
using System.Numerics;
using BepuPhysics.Collidables;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The pairs that touched during a step of the world, each with its first contact that is not speculative, as the original's collision
    /// notifications give their first contact. The world steps on one thread, so the narrow phase adds to the log in order.
    /// </summary>
    public class ShipContactLog
    {
        public readonly List<ShipContact> ListContact;

        public ShipContactLog()
        {
            ListContact = new List<ShipContact>();
        }

        public void Clear()
        {
            ListContact.Clear();
        }

        public void Add(CollidableReference A, CollidableReference B, Vector3 OffsetFromA, Vector3 Normal)
        {
            ListContact.Add(new ShipContact(A, B, OffsetFromA, Normal));
        }
    }
}
