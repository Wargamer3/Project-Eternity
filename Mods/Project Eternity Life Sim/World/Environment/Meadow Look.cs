using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How the grass is at one place: its color and height next to the common grass, and how much of the ground is earth instead.
    public struct MeadowLook
    {
        // Multiplies the color of the grass.
        public Vector3 Tint;
        // Multiplies the height of the blades. 0 leaves none.
        public float BladeHeight;
        // From 0, all grass, to 1, all earth.
        public float BareShare;

        public MeadowLook(Vector3 Tint, float BladeHeight, float BareShare)
        {
            this.Tint = Tint;
            this.BladeHeight = BladeHeight;
            this.BareShare = BareShare;
        }

        public static MeadowLook Blend(MeadowLook From, MeadowLook To, float Share)
        {
            return new MeadowLook(Vector3.Lerp(From.Tint, To.Tint, Share), MathHelper.Lerp(From.BladeHeight, To.BladeHeight, Share), MathHelper.Lerp(From.BareShare, To.BareShare, Share));
        }
    }
}
