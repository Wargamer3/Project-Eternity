using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Microsoft.Xna.Framework.Graphics;
using Drawing = System.Drawing;
using Imaging = System.Drawing.Imaging;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class TownTexture : IDisposable
    {
        public const int DefaultSize = 256;
        // Every town texture is resampled to this square size, so each can also fill one slice of the towns' texture array. A world whose far
        // walls need finer stones sets it before its towns are read, and gives the default back when it closes.
        public static int Size = DefaultSize;
        // An image larger than this many times the size is halved first, because one resampling skips most of its pixels.
        private const int LargestReduction = 4;
        private readonly List<byte[]> ListLevels;
        private readonly int TextureSize;
        // The texture's slice in the towns' texture array. Slice 0 is the white of the surfaces without a texture.
        public readonly int Slice;
        private Texture2D Texture;

        private TownTexture(int Slice)
        {
            ListLevels = new List<byte[]>();
            this.Slice = Slice;
            TextureSize = Size;
        }

        private void ReadLevels(ReadOnlyMemory<byte> Source)
        {
            using MemoryStream Stream = new MemoryStream(Source.ToArray(), false);
            using Drawing.Bitmap Original = new Drawing.Bitmap(Stream);
            Drawing.Bitmap Previous = Original;
            int W = TextureSize;
            int H = TextureSize;
            try
            {
                while (Math.Max(Previous.Width, Previous.Height) > TextureSize * LargestReduction)
                {
                    Drawing.Bitmap Half = new Drawing.Bitmap(Previous, Math.Max(1, Previous.Width / 2), Math.Max(1, Previous.Height / 2));
                    if (Previous != Original)
                    {
                        Previous.Dispose();
                    }
                    Previous = Half;
                }
                while (true)
                {
                    Drawing.Bitmap Level = new Drawing.Bitmap(Previous, W, H);
                    if (Previous != Original)
                    {
                        Previous.Dispose();
                    }
                    Previous = Level;
                    Drawing.Rectangle Bounds = new Drawing.Rectangle(0, 0, W, H);
                    Imaging.BitmapData Pixels = Level.LockBits(Bounds, Imaging.ImageLockMode.ReadOnly, Imaging.PixelFormat.Format32bppArgb);
                    byte[] ArrayPixels = new byte[W * H * 4];
                    try
                    {
                        for (int R = 0; R < H; R++)
                        {
                            Marshal.Copy(IntPtr.Add(Pixels.Scan0, R * Pixels.Stride), ArrayPixels, R * W * 4, W * 4);
                        }
                    }
                    finally
                    {
                        Level.UnlockBits(Pixels);
                    }
                    for (int P = 0; P < ArrayPixels.Length; P += 4)
                    {
                        byte Blue = ArrayPixels[P];
                        ArrayPixels[P] = ArrayPixels[P + 2];
                        ArrayPixels[P + 2] = Blue;
                    }
                    ListLevels.Add(ArrayPixels);
                    if (W == 1 && H == 1)
                    {
                        break;
                    }
                    W = Math.Max(1, W / 2);
                    H = Math.Max(1, H / 2);
                }
            }
            finally
            {
                if (Previous != Original)
                {
                    Previous.Dispose();
                }
            }
        }

        public static TownTexture GetTexture(Dictionary<string, TownTexture> DicTextures, ReadOnlyMemory<byte> Source)
        {
            string Key = Convert.ToHexString(SHA256.HashData(Source.Span));
            TownTexture MaterialTexture;
            // Models read at the same time share their images: the first one that needs an image reads it, and the others wait for it.
            lock (DicTextures)
            {
                if (!DicTextures.TryGetValue(Key, out MaterialTexture))
                {
                    MaterialTexture = new TownTexture(DicTextures.Count + 1);
                    DicTextures.Add(Key, MaterialTexture);
                }
            }

            lock (MaterialTexture.ListLevels)
            {
                if (MaterialTexture.ListLevels.Count == 0)
                {
                    MaterialTexture.ReadLevels(Source);
                }
            }

            return MaterialTexture;
        }

        public Texture2D Upload(GraphicsDevice Device)
        {
            if (Texture == null || Texture.IsDisposed || Texture.GraphicsDevice != Device)
            {
                Dispose();
                Texture = new Texture2D(Device, TextureSize, TextureSize, true, SurfaceFormat.Color);
                for (int L = 0; L < ListLevels.Count; L++)
                {
                    byte[] ArrayPixels = ListLevels[L];
                    Texture.SetData(L, null, ArrayPixels, 0, ArrayPixels.Length);
                }
            }
            return Texture;
        }

        // Copies the texture's levels into its slice of the towns' texture array.
        public void UploadSlice(Texture2D AlbedoArray)
        {
            for (int L = 0; L < ListLevels.Count; L++)
            {
                byte[] ArrayPixels = ListLevels[L];
                AlbedoArray.SetData(L, Slice, null, ArrayPixels, 0, ArrayPixels.Length);
            }
        }

        public void Dispose()
        {
            if (Texture != null)
            {
                Texture.Dispose();
                Texture = null;
            }
        }
    }
}
