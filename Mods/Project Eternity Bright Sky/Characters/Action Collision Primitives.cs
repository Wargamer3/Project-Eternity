using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The floor's hits (CColPrimMan): 64 slots, taken first free first. CheckHit looks through them in slot order, so the first open hit that
    /// touches a character is the one that lands.
    /// </summary>
    public class ActionCollisionPrimitives
    {
        public const int PrimitiveCount = 64;

        private readonly ActionCollisionPrimitive[] ArrayPrimitive;

        public ActionCollisionPrimitives()
        {
            ArrayPrimitive = new ActionCollisionPrimitive[PrimitiveCount];
        }

        /// <summary>
        /// GetPrim then SetDamage: a hit in the first free slot, or null when all 64 are taken.
        /// </summary>
        public ActionCollisionPrimitive Create(ActionHit Hit, int Owner)
        {
            for (int P = 0; P < PrimitiveCount; ++P)
            {
                if (ArrayPrimitive[P] == null)
                {
                    ArrayPrimitive[P] = new ActionCollisionPrimitive(Hit, Owner);
                    return ArrayPrimitive[P];
                }
            }

            return null;
        }

        /// <summary>
        /// CColPrim::Delete: frees the hit's slot.
        /// </summary>
        public void Delete(ActionCollisionPrimitive DeletedPrimitive)
        {
            if (DeletedPrimitive == null)
            {
                return;
            }

            DeletedPrimitive.IsActive = false;
            for (int P = 0; P < PrimitiveCount; ++P)
            {
                if (ArrayPrimitive[P] == DeletedPrimitive)
                {
                    ArrayPrimitive[P] = null;
                }
            }
        }

        public void Clear()
        {
            for (int P = 0; P < PrimitiveCount; ++P)
            {
                ArrayPrimitive[P] = null;
            }
        }

        /// <summary>
        /// CColPrimMan::Step: every open hit counts one more tick.
        /// </summary>
        public void Step()
        {
            for (int P = 0; P < PrimitiveCount; ++P)
            {
                if (ArrayPrimitive[P] != null)
                {
                    ArrayPrimitive[P].Step();
                }
            }
        }

        /// <summary>
        /// CColPrimMan::IsReversVec: the first other hit the player's blow meets is sent back, which its shot's script reads.
        /// </summary>
        public void SendBack(ActionCollisionPrimitive Blow)
        {
            for (int P = 0; P < PrimitiveCount; ++P)
            {
                if (ArrayPrimitive[P] != null && ArrayPrimitive[P] != Blow && ArrayPrimitive[P].IsMetBy(Blow))
                {
                    ArrayPrimitive[P].SendBack();
                    return;
                }
            }
        }

        /// <summary>
        /// CColPrimMan::CheckHit: the first hit, in slot order, that touches one of the character's hit spheres, or null.
        /// </summary>
        public ActionCollisionPrimitive CheckHit(int CharacterId, List<Vector3> ListSpherePosition, List<float> ListSphereSize)
        {
            for (int P = 0; P < PrimitiveCount; ++P)
            {
                if (ArrayPrimitive[P] != null && ArrayPrimitive[P].IsHit(CharacterId, ListSpherePosition, ListSphereSize))
                {
                    return ArrayPrimitive[P];
                }
            }

            return null;
        }
    }
}
