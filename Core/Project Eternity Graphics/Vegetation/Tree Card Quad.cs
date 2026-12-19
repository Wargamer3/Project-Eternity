using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Graphics
{
    // One textured quad of a spray: the plane through the spray's middle that its pieces are drawn onto, seen from the side Normal
    // points to, and its tile in the atlas. A tile texel covers Texel in the tree's space along both sides: the atlas's texel times
    // TexelScale, larger for the coarser card level.
    public sealed class TreeCardQuad
    {
        public readonly TreeCardSpray Spray;
        public readonly Vector3 AxisU;
        public readonly Vector3 AxisV;
        public readonly Vector3 Normal;
        public Vector3 Corner;
        public readonly float HalfU;
        public readonly float HalfV;
        public readonly float TexelScale;
        public float Texel;
        public int Width;
        public int Height;
        public int TileX;
        public int TileY;

        public TreeCardQuad(TreeCardSpray Spray, Vector3 AxisU, Vector3 AxisV, float HalfU, float HalfV, float TexelScale)
        {
            this.TexelScale = TexelScale;
            this.Spray = Spray;
            this.AxisU = AxisU;
            this.AxisV = AxisV;
            Normal = Vector3.Normalize(Vector3.Cross(AxisU, AxisV));
            this.HalfU = HalfU;
            this.HalfV = HalfV;
        }

        // Sizes the tile for the atlas's texel and puts the quad's corner so the tile's texels center on the spray.
        public void SetTexel(float AtlasTexel)
        {
            Texel = AtlasTexel * TexelScale;
            Width = System.Math.Max(4, System.Convert.ToInt32(System.Math.Ceiling(HalfU * 2f / Texel)));
            Height = System.Math.Max(4, System.Convert.ToInt32(System.Math.Ceiling(HalfV * 2f / Texel)));
            Corner = Spray.Frame.Middle - AxisU * (Width * Texel * 0.5f) - AxisV * (Height * Texel * 0.5f);
        }
    }
}
