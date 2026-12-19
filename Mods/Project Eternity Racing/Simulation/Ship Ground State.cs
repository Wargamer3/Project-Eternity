using System.Numerics;
using ProjectEternity.Core.Scenery;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Plane through the three ground ray hits, and the ship's vertical height above it. The front ray's hit and the physical material it hit,
    /// null when it has none, are kept with a valid plane, as the original's FISimGround keeps vLoc1 and pShape1.
    /// </summary>
    public class ShipGroundState
    {
        public Vector3 PlaneNormal;
        public float PlaneDistance;
        public bool IsPlaneValid;
        public float Height;
        public Vector3 FrontHitPosition;
        public SceneryPhysicalMaterial FrontHitMaterial;
    }
}
