using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// A DDS picture with its smaller copies, as the graphics card reads it.
    /// </summary>
    public sealed class PictureFile
    {
        private const int PixelFormatOffset = 128;
        private const int PixelsOffset = 148;
        private const int CubeFlag = 4;

        private readonly byte[] ArrayFileByte;
        private readonly int Width;
        private readonly int Height;
        private readonly int LevelCount;
        private readonly bool IsCube;
        private readonly SurfaceFormat Format;

        public PictureFile(string PicturePath)
        {
            ArrayFileByte = File.ReadAllBytes(PicturePath);
            Height = BitConverter.ToInt32(ArrayFileByte, 12);
            Width = BitConverter.ToInt32(ArrayFileByte, 16);
            LevelCount = Math.Max(1, BitConverter.ToInt32(ArrayFileByte, 28));
            Format = GetFormat(BitConverter.ToInt32(ArrayFileByte, PixelFormatOffset));
            IsCube = (BitConverter.ToInt32(ArrayFileByte, PixelFormatOffset + 8) & CubeFlag) != 0;
        }

        public Texture CreateTexture(GraphicsDevice Device)
        {
            int ReadOffset = PixelsOffset;
            if (IsCube)
            {
                TextureCube CubeTexture = new TextureCube(Device, Width, LevelCount > 1, Format);
                for (int F = 0; F < 6; F++)
                {
                    for (int L = 0; L < LevelCount; L++)
                    {
                        int FaceSize = GetLevelSize(L);
                        CubeTexture.SetData(GetFace(F), L, null, ArrayFileByte, ReadOffset, FaceSize);
                        ReadOffset += FaceSize;
                    }
                }

                return CubeTexture;
            }

            Texture2D FlatTexture = new Texture2D(Device, Width, Height, LevelCount > 1, Format);
            for (int L = 0; L < LevelCount; L++)
            {
                int LevelSize = GetLevelSize(L);
                FlatTexture.SetData(L, null, ArrayFileByte, ReadOffset, LevelSize);
                ReadOffset += LevelSize;
            }

            return FlatTexture;
        }

        private int GetLevelSize(int Level)
        {
            int LevelWidth = Math.Max(1, Width >> Level);
            int LevelHeight = Math.Max(1, Height >> Level);
            switch (Format)
            {
                case SurfaceFormat.Dxt1:
                    return (LevelWidth + 3) / 4 * ((LevelHeight + 3) / 4) * 8;

                case SurfaceFormat.Dxt3:
                case SurfaceFormat.Dxt5:
                    return (LevelWidth + 3) / 4 * ((LevelHeight + 3) / 4) * 16;

                default:
                    return LevelWidth * LevelHeight * 4;
            }
        }

        // The numbers are those of DXGI.
        private static SurfaceFormat GetFormat(int FormatNumber)
        {
            switch (FormatNumber)
            {
                case 71:
                    return SurfaceFormat.Dxt1;

                case 74:
                    return SurfaceFormat.Dxt3;

                case 77:
                    return SurfaceFormat.Dxt5;

                default:
                    return SurfaceFormat.Bgra32;
            }
        }

        private static CubeMapFace GetFace(int FaceIndex)
        {
            switch (FaceIndex)
            {
                case 0:
                    return CubeMapFace.PositiveX;

                case 1:
                    return CubeMapFace.NegativeX;

                case 2:
                    return CubeMapFace.PositiveY;

                case 3:
                    return CubeMapFace.NegativeY;

                case 4:
                    return CubeMapFace.PositiveZ;

                default:
                    return CubeMapFace.NegativeZ;
            }
        }
    }
}
