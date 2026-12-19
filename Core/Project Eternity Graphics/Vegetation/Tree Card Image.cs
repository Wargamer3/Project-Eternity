using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.Core.Graphics
{
    // A material's base color image read into memory, straight-alpha RGBA, for the card bake to sample.
    public sealed class TreeCardImage
    {
        public readonly int Width;
        public readonly int Height;
        readonly byte[] ArrayPixels;

        public TreeCardImage(byte[] ArrayEncoded)
        {
            using (MemoryStream Stream = new MemoryStream(ArrayEncoded, false))
            {
                ArrayPixels = Texture2D.DecodeImage(Stream, out Width, out Height);
            }
        }

        // The texel under Uv, the image repeating past its edges as a wrapped sampler does.
        public Color GetTexel(Vector2 Uv)
        {
            int X = Convert.ToInt32(Math.Floor((Uv.X - Math.Floor(Uv.X)) * Width));
            int Y = Convert.ToInt32(Math.Floor((Uv.Y - Math.Floor(Uv.Y)) * Height));
            X = Math.Clamp(X, 0, Width - 1);
            Y = Math.Clamp(Y, 0, Height - 1);
            int Start = (Y * Width + X) * 4;
            return new Color(ArrayPixels[Start], ArrayPixels[Start + 1], ArrayPixels[Start + 2], ArrayPixels[Start + 3]);
        }
    }
}
