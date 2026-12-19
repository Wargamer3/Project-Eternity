using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A body of water of the scenery, a node with a PE_race_volume of type water. Its convex pieces are the shapes of the volume's brush,
    /// and their tops are the water's surface. A ship whose hull touches a piece flies through the water instead of hovering,
    /// and a ship whose center is inside one is lifted by its buoyancy and slowed by the damping. The damping and its cap are the volume's own physics volume settings.
    /// Its effects are names of systems of the race's effects file, empty for none: the ripple as a ship's center enters it, and the splashes
    /// as a ship's hull drops into it and leaves it.
    /// </summary>
    public class WaterVolume
    {
        public readonly List<TriggerHull> ListHull;
        /// <summary>
        /// Share of its velocity per second the water takes from a ship whose center is inside the volume.
        /// </summary>
        public readonly float RigidBodyDamping;
        /// <summary>
        /// Cap of the water's push on a ship, buoyancy and damping together, in world units of force, each worth fifty simulation units.
        /// </summary>
        public readonly float MaxDampingForce;
        /// <summary>
        /// Ships whose hull touches the volume, so that each enters the water once and leaves it once.
        /// </summary>
        public readonly List<Vehicule> ListShipTouching;
        /// <summary>
        /// Ships whose center is inside the volume, so that each center enters it once.
        /// </summary>
        public readonly List<Vehicule> ListShipInside;
        public readonly string EntryEffect;
        public readonly string SplashEffect;
        public readonly string OutSplashEffect;
        /// <summary>
        /// Seconds since the volume last played its ripple, the original's m_fLastEntryEffectTime, the largest float before its first.
        /// </summary>
        public float TimeSinceEntryEffect;

        public WaterVolume(List<TriggerHull> ListHull, float RigidBodyDamping, float MaxDampingForce, string EntryEffect, string SplashEffect, string OutSplashEffect)
        {
            this.ListHull = ListHull;
            this.RigidBodyDamping = RigidBodyDamping;
            this.MaxDampingForce = MaxDampingForce;
            this.EntryEffect = EntryEffect;
            this.SplashEffect = SplashEffect;
            this.OutSplashEffect = OutSplashEffect;

            ListShipTouching = new List<Vehicule>();
            ListShipInside = new List<Vehicule>();
            TimeSinceEntryEffect = float.MaxValue;
        }

        /// <summary>
        /// Whether the place, in world units, is inside one of the volume's pieces.
        /// </summary>
        public bool IsInside(Vector3 WorldPosition)
        {
            foreach (TriggerHull ActiveHull in ListHull)
            {
                if (ActiveHull.IsInside(WorldPosition))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The highest point of the volume on the vertical line through the place, in world units. False when the line misses every piece.
        /// </summary>
        public bool GetSurfacePoint(Vector3 WorldPosition, out Vector3 SurfacePoint)
        {
            Vector3 WorldUp = new Vector3(0f, -1f, 0f);
            bool HasSurface = false;

            SurfacePoint = WorldPosition;
            foreach (TriggerHull ActiveHull in ListHull)
            {
                Vector3 TopPoint;
                if (ActiveHull.GetTopPoint(WorldPosition, WorldUp, out TopPoint) && (!HasSurface || Vector3.Dot(TopPoint - SurfacePoint, WorldUp) > 0f))
                {
                    SurfacePoint = TopPoint;
                    HasSurface = true;
                }
            }

            return HasSurface;
        }
    }
}
