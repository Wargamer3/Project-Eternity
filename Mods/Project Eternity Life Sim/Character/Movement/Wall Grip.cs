using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // An edge of a wall that a hand holds from above: the top of a beam, a sill, a stone that juts out, or the end of the wall itself.
    public sealed class WallGrip
    {
        // On the outer side of the edge, on the map.
        public Vector3 Place;
        // How much room the fingers have on its top: none on one as shallow as a trim, where only their tips are, and 1 where they go over it.
        public readonly float FingerRoom;
        // How steep its top is, in radians.
        public readonly float TopSlope;
        // How much farther out than it the wall comes under it, where the wrist and the arm are.
        public readonly float WallOut;

        public WallGrip(Vector3 Place, float FingerRoom, float TopSlope, float WallOut)
        {
            this.WallOut = WallOut;
            this.Place = Place;
            this.FingerRoom = FingerRoom;
            this.TopSlope = TopSlope;
        }
    }
}
