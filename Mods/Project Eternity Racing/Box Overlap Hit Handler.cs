using System.Numerics;
using BepuPhysics;
using BepuPhysics.Collidables;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Sweeps a box without moving it: any hit means the box overlaps the track or a body other than the excluded one.
    /// </summary>
    public struct BoxOverlapHitHandler : ISweepHitHandler
    {
        public bool IsBlocked;
        private readonly BodyHandle ExcludedBody;

        public BoxOverlapHitHandler(BodyHandle ExcludedBody)
        {
            this.ExcludedBody = ExcludedBody;
            IsBlocked = false;
        }

        public bool AllowTest(CollidableReference Collidable)
        {
            if (Collidable.Mobility == CollidableMobility.Static)
            {
                return true;
            }

            return Collidable.BodyHandle.Value != ExcludedBody.Value;
        }

        public bool AllowTest(CollidableReference Collidable, int ChildIndex)
        {
            return true;
        }

        public void OnHit(ref float MaximumT, float T, in Vector3 HitLocation, in Vector3 HitNormal, CollidableReference Collidable)
        {
            IsBlocked = true;
        }

        public void OnHitAtZeroT(ref float MaximumT, CollidableReference Collidable)
        {
            IsBlocked = true;
        }
    }
}
