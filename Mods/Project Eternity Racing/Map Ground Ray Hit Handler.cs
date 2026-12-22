using System.Collections.Generic;
using System.Numerics;
using BepuPhysics;
using BepuPhysics.Collidables;
using BepuPhysics.Trees;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Keeps the closest hit on the ground the map's objects stand on, the track's statics without those the track objects block the ships with.
    /// </summary>
    public struct MapGroundRayHitHandler : IRayHitHandler
    {
        private readonly List<StaticHandle> ListTrackObjectStatic;
        public bool HasHit;
        public float Distance;

        public MapGroundRayHitHandler(List<StaticHandle> ListTrackObjectStatic)
        {
            this.ListTrackObjectStatic = ListTrackObjectStatic;
            HasHit = false;
            Distance = 0f;
        }

        public bool AllowTest(CollidableReference Collidable)
        {
            return Collidable.Mobility == CollidableMobility.Static && !ListTrackObjectStatic.Contains(Collidable.StaticHandle);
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
        }
    }
}
