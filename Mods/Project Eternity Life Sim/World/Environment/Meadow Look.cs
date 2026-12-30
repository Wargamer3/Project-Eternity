using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How the ground is at one place: the color and height of its grass next to the common grass, and how much of it is moss, sand or earth instead.
    public struct MeadowLook
    {
        // Multiplies the color of the grass.
        public Vector3 Tint;
        // Multiplies the height of the blades. 0 leaves none.
        public float BladeHeight;
        // From 0, all grass, to 1, all earth.
        public float BareShare;
        // From 0 to 1 each: old moss in X, over the grass and over the stones under its waters, and the sand in the grass's place in Y.
        public Vector2 GroundShares;

        public MeadowLook(Vector3 Tint, float BladeHeight, float BareShare)
        {
            this.Tint = Tint;
            this.BladeHeight = BladeHeight;
            this.BareShare = BareShare;
            GroundShares = Vector2.Zero;
        }

        public static MeadowLook Blend(MeadowLook From, MeadowLook To, float Share)
        {
            MeadowLook Mixed = new MeadowLook(Vector3.Lerp(From.Tint, To.Tint, Share), MathHelper.Lerp(From.BladeHeight, To.BladeHeight, Share), MathHelper.Lerp(From.BareShare, To.BareShare, Share));
            Mixed.GroundShares = Vector2.Lerp(From.GroundShares, To.GroundShares, Share);
            return Mixed;
        }
    }
}
