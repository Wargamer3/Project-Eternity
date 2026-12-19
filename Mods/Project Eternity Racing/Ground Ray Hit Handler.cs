using System.Numerics;
using BepuPhysics;
using BepuPhysics.Collidables;
using BepuPhysics.Trees;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Keeps the closest hit on the track's static boxes, and the static it hit. Ships are ignored.
    /// </summary>
    public struct GroundRayHitHandler : IRayHitHandler
    {
        public bool HasHit;
        public float Distance;
        public CollidableReference HitCollidable;

        public bool AllowTest(CollidableReference Collidable)
        {
            return Collidable.Mobility == CollidableMobility.Static;
        }

        public bool AllowTest(CollidableReference Collidable, int ChildIndex)
        {
            return true;
        }

        public void OnRayHit(in RayData Ray, ref float MaximumT, float T, in Vector3 Normal, CollidableReference Collidable, int ChildIndex)
        {
            if (T >= MaximumT)
            {
                return;
            }

            MaximumT = T;
            HasHit = true;
            Distance = T;
            HitCollidable = Collidable;
        }
    }
}
