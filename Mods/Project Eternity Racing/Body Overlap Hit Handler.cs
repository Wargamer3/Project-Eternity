using System.Numerics;
using BepuPhysics;
using BepuPhysics.Collidables;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Sweeps a box without moving it against one body only: any hit means the box overlaps that body.
    /// </summary>
    public struct BodyOverlapHitHandler : ISweepHitHandler
    {
        public bool IsOverlapping;
        private readonly BodyHandle TargetBody;

        public BodyOverlapHitHandler(BodyHandle TargetBody)
        {
            this.TargetBody = TargetBody;
            IsOverlapping = false;
        }

        public bool AllowTest(CollidableReference Collidable)
        {
            if (Collidable.Mobility == CollidableMobility.Static)
            {
                return false;
            }

            return Collidable.BodyHandle.Value == TargetBody.Value;
        }

        public bool AllowTest(CollidableReference Collidable, int ChildIndex)
        {
            return true;
        }

        public void OnHit(ref float MaximumT, float T, in Vector3 HitLocation, in Vector3 HitNormal, CollidableReference Collidable)
        {
            IsOverlapping = true;
        }

        public void OnHitAtZeroT(ref float MaximumT, CollidableReference Collidable)
        {
            IsOverlapping = true;
        }
    }
}
