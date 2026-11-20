using System.IO;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.Core.Graphics
{
    public sealed class GltfImage
    {
        public enum ColorProcessings { Straight, Premultiplied, ClearTransparent }

        public readonly Texture2D Texture;
        public readonly bool HasTransparency;
        public readonly bool IsBlack;

        public GltfImage(GraphicsDevice Device, byte[] ArrayImage, string ImageName, ColorProcessings ColorProcessing)
        {
            using MemoryStream Stream = new MemoryStream(ArrayImage, false);
            bool TransparentPixel = false;
            bool BlackPixels = true;
            Texture = Texture2D.FromStream(Device, Stream, ArrayPixels =>
            {
                for (int P = 3; P < ArrayPixels.Length; P += 4)
                {
                    TransparentPixel |= ArrayPixels[P] != 255;
                    BlackPixels &= ArrayPixels[P] == 0 || (ArrayPixels[P - 3] | ArrayPixels[P - 2] | ArrayPixels[P - 1]) == 0;
                }
                if (ColorProcessing == ColorProcessings.Premultiplied)
                {
                    // Process decoded pixels before upload, without reading the texture back from the GPU.
                    DefaultColorProcessors.PremultiplyAlpha(ArrayPixels);
                }
                else if (ColorProcessing == ColorProcessings.ClearTransparent)
                {
                    DefaultColorProcessors.ZeroTransparentPixels(ArrayPixels);
                }
            });
            Texture.Name = ImageName;
            HasTransparency = TransparentPixel;
            IsBlack = BlackPixels;
        }
    }
}
