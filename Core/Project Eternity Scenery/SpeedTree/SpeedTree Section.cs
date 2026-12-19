using System.Numerics;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// One cross-section of a grown branch (SpeedTreeRT's 0x54-byte section): where it is, which way the branch runs there,
    /// its radius and frame, how far along the branch it lies and how much the wind moves it.
    /// </summary>
    public sealed class SpeedTreeSection
    {
        public Vector3 Direction;
        public Vector3 Position;
        public float Radius;
        public SpeedTreeMatrix3 Matrix;
        public float Distance;
        public float PrimaryWindWeight;
        public float SecondaryWindWeight;
        public int SnappedChildCount;
        public int SideCount;
    }
}
