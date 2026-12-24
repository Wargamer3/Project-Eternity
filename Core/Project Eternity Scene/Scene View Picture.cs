using System;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// The picture that comes after a SceneViewAnswer, pixel by pixel: nothing is encoded, since it never leaves the computer. The same one is filled again for each answer.
    /// </summary>
    public sealed class SceneViewPicture
    {
        private const int HeaderSize = 8;

        public int Width;
        public int Height;
        // Holds at least the pixels of the picture, row by row from the top.
        public Color[] ArrayPixel;

        public SceneViewPicture()
        {
            ArrayPixel = Array.Empty<Color>();
        }

        public void SetSize(int Width, int Height)
        {
            this.Width = Width;
            this.Height = Height;
            if (ArrayPixel.Length < Width * Height)
            {
                ArrayPixel = new Color[Width * Height];
            }
        }

        public int GetByteCount()
        {
            return HeaderSize + GetPixelBytes().Length;
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(Width);
            BW.Write(Height);
            BW.Write(GetPixelBytes());
        }

        public void Read(BinaryReader BR)
        {
            int PictureWidth = BR.ReadInt32();
            SetSize(PictureWidth, BR.ReadInt32());
            Span<byte> PixelBytes = GetPixelBytes();
            int ReadCount = 0;
            while (ReadCount < PixelBytes.Length)
            {
                ReadCount += BR.Read(PixelBytes.Slice(ReadCount));
            }
        }

        private Span<byte> GetPixelBytes()
        {
            return MemoryMarshal.AsBytes(ArrayPixel.AsSpan(0, Width * Height));
        }
    }
}
