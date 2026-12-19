using System.Numerics;
using BepuPhysics;
using BepuPhysics.Collidables;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Keeps the earliest hit of a projectile's shape swept either against the track's static boxes or against one ship's body.
    /// A shape that already touches at the start of its sweep hits at time zero, without a normal.
    /// </summary>
    public struct ProjectileSweepHitHandler : ISweepHitHandler
    {
        public bool HasHit;
        public bool IsAtStart;
        public float HitTime;
        /// <summary>
        /// The surface's normal at the hit, as Bepu gives it.
        /// </summary>
        public Vector3 HitNormal;
        /// <summary>
        /// Where the shape touched, in world units.
        /// </summary>
        public Vector3 HitLocation;
        private readonly bool IsTrackSwept;
        private readonly BodyHandle TargetBody;

        public ProjectileSweepHitHandler(bool IsTrackSwept, BodyHandle TargetBody)
        {
            this.IsTrackSwept = IsTrackSwept;
            this.TargetBody = TargetBody;
            HasHit = false;
            IsAtStart = false;
            HitTime = 0f;
            HitNormal = Vector3.Zero;
            HitLocation = Vector3.Zero;
        }

        public bool AllowTest(CollidableReference Collidable)
        {
            if (Collidable.Mobility == CollidableMobility.Static)
            {
                return IsTrackSwept;
            }

            return !IsTrackSwept && Collidable.BodyHandle.Value == TargetBody.Value;
        }

        public bool AllowTest(CollidableReference Collidable, int ChildIndex)
        {
            return true;
        }

        public void OnHit(ref float MaximumT, float T, in Vector3 HitLocation, in Vector3 HitNormal, CollidableReference Collidable)
        {
            if (T >= MaximumT)
            {
                return;
            }

            MaximumT = T;
            HasHit = true;
            HitTime = T;
            this.HitNormal = HitNormal;
            this.HitLocation = HitLocation;
        }

        public void OnHitAtZeroT(ref float MaximumT, CollidableReference Collidable)
        {
            MaximumT = 0f;
            HasHit = true;
            IsAtStart = true;
            HitTime = 0f;
        }
    }
}
