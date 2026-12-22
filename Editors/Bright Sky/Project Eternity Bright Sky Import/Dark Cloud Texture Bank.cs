using System;
using System.Text;
using System.Collections.Generic;

namespace ProjectEternity.Editors.BrightSkyImport
{
    /// <summary>
    /// The game's texture banks (.img): a directory of named TIM2 pictures. The magic is IMG, IM2 or IM3 followed by a zero byte, then the count
    /// (at 4, or at 8 for IM3) and entries of a 32-byte name and the picture offset (48 bytes each, 64 for IM3). IM2 banks store 8-bit pixels
    /// in the swizzled layout the game's Conv8to32 makes; an IM3 entry says so itself, with 1 at its byte 40 (Dark Cloud 2),
    /// and a number other than 0 at its byte 48 marks a picture without pixels, which only a texture animation fills.
    /// Colours use the PS2 alpha, where 0x80 is opaque.
    /// </summary>
    public static class DarkCloudTextureBank
    {
        private const int BankHeaderSize = 16;
        private const int NameLength = 32;
        private const int ShiftJisCodePage = 932;
        private const int ThirdVersionSwizzlePosition = 40;
        private const int ThirdVersionNoImagePosition = 48;

        private static readonly byte[] ArraySwizzleOrder;
        private static readonly byte[,] ArrayUnswizzleOrder;

        static DarkCloudTextureBank()
        {
            ArraySwizzleOrder = new byte[]
            {
                0, 36, 8, 44, 1, 37, 9, 45, 2, 38, 10, 46, 3, 39, 11, 47, 4, 32, 12, 40, 5, 33, 13, 41,
                6, 34, 14, 42, 7, 35, 15, 43, 16, 52, 24, 60, 17, 53, 25, 61, 18, 54, 26, 62, 19, 55, 27, 63,
                20, 48, 28, 56, 21, 49, 29, 57, 22, 50, 30, 58, 23, 51, 31, 59, 4, 32, 12, 40, 5, 33, 13, 41,
                6, 34, 14, 42, 7, 35, 15, 43, 0, 36, 8, 44, 1, 37, 9, 45, 2, 38, 10, 46, 3, 39, 11, 47,
                20, 48, 28, 56, 21, 49, 29, 57, 22, 50, 30, 58, 23, 51, 31, 59, 16, 52, 24, 60, 17, 53, 25, 61,
                18, 54, 26, 62, 19, 55, 27, 63,
            };

            ArrayUnswizzleOrder = new byte[2, 64];
            for (int P = 0; P < 2; ++P)
            {
                for (int M = 0; M < 64; ++M)
                {
                    ArrayUnswizzleOrder[P, ArraySwizzleOrder[P * 64 + M]] = (byte)M;
                }
            }
        }

        public static bool IsBank(byte[] ArrayData)
        {
            return HasMagic(ArrayData, 0, "IMG\0") || HasMagic(ArrayData, 0, "IM2\0") || HasMagic(ArrayData, 0, "IM3\0");
        }

        /// <summary>
        /// Every picture of the bank that decodes. A damaged or unknown picture is left out.
        /// </summary>
        public static List<DarkCloudPicture> ReadBank(byte[] ArrayData)
        {
            List<DarkCloudPicture> ListPicture = new List<DarkCloudPicture>();
            if (!IsBank(ArrayData))
            {
                return ListPicture;
            }

            bool IsThirdVersion = HasMagic(ArrayData, 0, "IM3\0");
            bool IsSwizzled = HasMagic(ArrayData, 0, "IM2\0");
            int CountOffset = 4;
            int EntrySize = 48;
            int PictureOffsetPosition = NameLength;
            if (IsThirdVersion)
            {
                CountOffset = 8;
                EntrySize = 64;
                PictureOffsetPosition = NameLength + 4;
            }

            int PictureCount = BitConverter.ToInt32(ArrayData, CountOffset);
            if (PictureCount <= 0 || BankHeaderSize + PictureCount * EntrySize > ArrayData.Length)
            {
                return ListPicture;
            }

            for (int P = 0; P < PictureCount; ++P)
            {
                int EntryOffset = BankHeaderSize + P * EntrySize;
                string PictureName = ReadName(ArrayData, EntryOffset);
                int PictureOffset = BitConverter.ToInt32(ArrayData, EntryOffset + PictureOffsetPosition);
                if (PictureOffset <= 0 || PictureOffset + 64 > ArrayData.Length)
                {
                    continue;
                }

                bool IsPictureSwizzled = IsSwizzled;
                if (IsThirdVersion)
                {
                    if (BitConverter.ToInt16(ArrayData, EntryOffset + ThirdVersionNoImagePosition) != 0)
                    {
                        ListPicture.Add(CreateBlankPicture(ArrayData, PictureOffset, PictureName));
                        continue;
                    }

                    IsPictureSwizzled = BitConverter.ToInt32(ArrayData, EntryOffset + ThirdVersionSwizzlePosition) == 1;
                }

                DarkCloudPicture NewPicture = DecodeTim2(ArrayData, PictureOffset, PictureName, IsPictureSwizzled);
                if (NewPicture != null)
                {
                    ListPicture.Add(NewPicture);
                }
            }

            return ListPicture;
        }

        /// <summary>
        /// A clear picture of the size the TIM2 header at Offset gives.
        /// </summary>
        private static DarkCloudPicture CreateBlankPicture(byte[] ArrayData, int Offset, string PictureName)
        {
            int PictureHeader = Offset + 16;
            if (ArrayData[Offset + 5] != 0)
            {
                PictureHeader = Offset + 0x80;
            }

            int Width = BitConverter.ToUInt16(ArrayData, PictureHeader + 20);
            int Height = BitConverter.ToUInt16(ArrayData, PictureHeader + 22);
            return new DarkCloudPicture(PictureName, Width, Height, new byte[Width * Height * 4]);
        }

        /// <summary>
        /// A lone TIM2 file (not in a bank), unswizzled, or null when its kind is not one the game uses.
        /// </summary>
        public static DarkCloudPicture ReadPicture(byte[] ArrayData, string PictureName)
        {
            return DecodeTim2(ArrayData, 0, PictureName, false);
        }

        /// <summary>
        /// The first picture of the TIM2 at Offset, or null when its kind is not one the game uses.
        /// </summary>
        private static DarkCloudPicture DecodeTim2(byte[] ArrayData, int Offset, string PictureName, bool IsSwizzled)
        {
            if (!HasMagic(ArrayData, Offset, "TIM2"))
            {
                return null;
            }

            int PictureHeader = Offset + 16;
            if (ArrayData[Offset + 5] != 0)
            {
                PictureHeader = Offset + 0x80;
            }

            int ClutSize = BitConverter.ToInt32(ArrayData, PictureHeader + 4);
            int ImageSize = BitConverter.ToInt32(ArrayData, PictureHeader + 8);
            int HeaderSize = BitConverter.ToUInt16(ArrayData, PictureHeader + 12);
            int ClutColorCount = BitConverter.ToUInt16(ArrayData, PictureHeader + 14);
            int ClutType = ArrayData[PictureHeader + 18];
            int ImageType = ArrayData[PictureHeader + 19];
            int Width = BitConverter.ToUInt16(ArrayData, PictureHeader + 20);
            int Height = BitConverter.ToUInt16(ArrayData, PictureHeader + 22);

            int ImageOffset = PictureHeader + HeaderSize;
            int ClutOffset = ImageOffset + ImageSize;
            if (HeaderSize < 0x30 || Width == 0 || Height == 0 || ImageOffset + ImageSize > ArrayData.Length || ClutOffset + ClutSize > ArrayData.Length)
            {
                return null;
            }

            int TexelCount = Width * Height;
            byte[] ArrayRgba = new byte[TexelCount * 4];

            if (ImageType == 1)
            {
                for (int T = 0; T < TexelCount; ++T)
                {
                    WriteTexel(ArrayRgba, T, GetColor16(BitConverter.ToUInt16(ArrayData, ImageOffset + T * 2)));
                }
            }
            else if (ImageType == 2)
            {
                for (int T = 0; T < TexelCount; ++T)
                {
                    int TexelOffset = ImageOffset + T * 3;
                    WriteTexel(ArrayRgba, T, ArrayData[TexelOffset] | (uint)ArrayData[TexelOffset + 1] << 8 | (uint)ArrayData[TexelOffset + 2] << 16 | 0xFF000000u);
                }
            }
            else if (ImageType == 3)
            {
                for (int T = 0; T < TexelCount; ++T)
                {
                    WriteTexel(ArrayRgba, T, GetColor32(BitConverter.ToUInt32(ArrayData, ImageOffset + T * 4)));
                }
            }
            else if (ImageType == 4)
            {
                uint[] ArrayPalette = ReadPalette(ArrayData, ClutOffset, ClutType, ClutColorCount, 16);
                for (int T = 0; T < TexelCount; ++T)
                {
                    int TexelPair = ArrayData[ImageOffset + (T >> 1)];
                    int PaletteIndex = TexelPair & 0xF;
                    if ((T & 1) != 0)
                    {
                        PaletteIndex = TexelPair >> 4;
                    }

                    WriteTexel(ArrayRgba, T, ArrayPalette[PaletteIndex]);
                }
            }
            else if (ImageType == 5)
            {
                uint[] ArrayPalette = ReadPalette(ArrayData, ClutOffset, ClutType, ClutColorCount, 256);
                byte[] ArrayIndex = new byte[TexelCount];
                if (IsSwizzled)
                {
                    Unswizzle8(Width, Height, ArrayData, ImageOffset, ArrayIndex);
                }
                else
                {
                    Array.Copy(ArrayData, ImageOffset, ArrayIndex, 0, TexelCount);
                }

                for (int T = 0; T < TexelCount; ++T)
                {
                    WriteTexel(ArrayRgba, T, ArrayPalette[ArrayIndex[T]]);
                }
            }
            else
            {
                return null;
            }

            //A picture with no alpha at all is drawn opaque.
            bool HasVisibleTexel = false;
            for (int A = 3; A < ArrayRgba.Length; A += 4)
            {
                if (ArrayRgba[A] > 0)
                {
                    HasVisibleTexel = true;
                    break;
                }
            }

            if (!HasVisibleTexel)
            {
                for (int A = 3; A < ArrayRgba.Length; A += 4)
                {
                    ArrayRgba[A] = 255;
                }
            }

            return new DarkCloudPicture(PictureName, Width, Height, ArrayRgba);
        }

        /// <summary>
        /// Without the CSM2 flag (0x80) an 8-bit palette is stored as the GS reads it: entries 8 to 15 and 16 to 23 of every 32 are swapped.
        /// </summary>
        private static uint[] ReadPalette(byte[] ArrayData, int ClutOffset, int ClutType, int ClutColorCount, int MaximumColorCount)
        {
            uint[] ArrayPalette = new uint[MaximumColorCount];
            int ColorCount = MaximumColorCount;
            if (ClutColorCount > 0 && ClutColorCount < MaximumColorCount)
            {
                ColorCount = ClutColorCount;
            }

            int EntrySize = 4;
            if ((ClutType & 0x1F) == 1)
            {
                EntrySize = 2;
            }
            else if ((ClutType & 0x1F) == 2)
            {
                EntrySize = 3;
            }

            bool IsSwappedOrder = MaximumColorCount == 256 && (ClutType & 0x80) == 0;
            for (int C = 0; C < ColorCount; ++C)
            {
                int EntryOffset = ClutOffset + C * EntrySize;
                if (EntryOffset + EntrySize > ArrayData.Length)
                {
                    break;
                }

                uint Color;
                if (EntrySize == 2)
                {
                    Color = GetColor16(BitConverter.ToUInt16(ArrayData, EntryOffset));
                }
                else if (EntrySize == 3)
                {
                    Color = ArrayData[EntryOffset] | (uint)ArrayData[EntryOffset + 1] << 8 | (uint)ArrayData[EntryOffset + 2] << 16 | 0xFF000000u;
                }
                else
                {
                    Color = GetColor32(BitConverter.ToUInt32(ArrayData, EntryOffset));
                }

                int PaletteIndex = C;
                if (IsSwappedOrder)
                {
                    PaletteIndex = (C & ~0x18) | ((C & 0x08) << 1) | ((C & 0x10) >> 1);
                }

                ArrayPalette[PaletteIndex] = Color;
            }

            return ArrayPalette;
        }

        /// <summary>
        /// ABGR with the PS2 alpha (0x80 opaque) to ABGR with 0xFF opaque.
        /// </summary>
        private static uint GetColor32(uint Value)
        {
            uint Alpha = Value >> 24;
            if (Alpha >= 0x80)
            {
                Alpha = 0xFF;
            }
            else
            {
                Alpha = Alpha * 2;
            }

            return (Value & 0x00FFFFFF) | Alpha << 24;
        }

        /// <summary>
        /// The game never sets TEXA for 16-bit colours, so the STP bit is their only alpha.
        /// </summary>
        private static uint GetColor16(ushort Value)
        {
            uint Red = (uint)(Value & 0x1F) << 3;
            uint Green = (uint)((Value >> 5) & 0x1F) << 3;
            uint Blue = (uint)((Value >> 10) & 0x1F) << 3;
            uint Alpha = 0;
            if ((Value & 0x8000) != 0)
            {
                Alpha = 0xFF;
            }

            return Red | Green << 8 | Blue << 16 | Alpha << 24;
        }

        private static void WriteTexel(byte[] ArrayRgba, int TexelIndex, uint Color)
        {
            ArrayRgba[TexelIndex * 4] = (byte)Color;
            ArrayRgba[TexelIndex * 4 + 1] = (byte)(Color >> 8);
            ArrayRgba[TexelIndex * 4 + 2] = (byte)(Color >> 16);
            ArrayRgba[TexelIndex * 4 + 3] = (byte)(Color >> 24);
        }

        /// <summary>
        /// Where the texel at X, Y of an 8-bit IM2 picture is stored: the inverse of the game's Conv8to32, or -1 outside the stored rows.
        /// </summary>
        private static int GetSwizzledOffset(int Width, int Height, int X, int Y)
        {
            int PageCountX = ((Width - 1) >> 7) + 1;
            int PageCountY = ((Height - 1) >> 6) + 1;
            int PageWidth = 128;
            int RowBytes = 256;
            int RowCount = 32;
            if (PageCountX == 1)
            {
                PageWidth = Width;
                RowBytes = Width * 2;
            }

            if (PageCountY == 1)
            {
                RowCount = Height >> 1;
            }

            int PageX = X / PageWidth;
            int PageY = Y >> 6;
            int LocalX = X - PageX * PageWidth;
            int LocalY = Y & 63;
            int BlockX = LocalX >> 4;
            int BlockY = LocalY >> 4;
            int Source = (LocalY & 15) * 16 + (LocalX & 15);
            int Column = Source >> 6;
            int Output = Column * 64 + ArrayUnswizzleOrder[Column & 1, Source & 63];
            int PageRow = BlockY * 8 + (Output >> 5);
            int PageColumn = BlockX * 32 + (Output & 31);
            if (PageRow >= RowCount || PageColumn >= RowBytes)
            {
                return -1;
            }

            return PageY * PageCountX * RowBytes * RowCount + RowBytes * PageX + PageRow * RowBytes * PageCountX + PageColumn;
        }

        private static void Unswizzle8(int Width, int Height, byte[] ArrayData, int ImageOffset, byte[] ArrayIndex)
        {
            for (int Y = 0; Y < Height; ++Y)
            {
                for (int X = 0; X < Width; ++X)
                {
                    int SwizzledOffset = GetSwizzledOffset(Width, Height, X, Y);
                    if (SwizzledOffset >= 0 && ImageOffset + SwizzledOffset < ArrayData.Length)
                    {
                        ArrayIndex[Y * Width + X] = ArrayData[ImageOffset + SwizzledOffset];
                    }
                }
            }
        }

        private static bool HasMagic(byte[] ArrayData, int Offset, string Magic)
        {
            if (Offset + Magic.Length > ArrayData.Length)
            {
                return false;
            }

            for (int M = 0; M < Magic.Length; ++M)
            {
                if (ArrayData[Offset + M] != Magic[M])
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// The games name some pictures in Japanese (Shift-JIS).
        /// </summary>
        private static string ReadName(byte[] ArrayData, int Offset)
        {
            int NameEnd = 0;
            while (NameEnd < NameLength && ArrayData[Offset + NameEnd] != 0)
            {
                ++NameEnd;
            }

            return CodePagesEncodingProvider.Instance.GetEncoding(ShiftJisCodePage).GetString(ArrayData, Offset, NameEnd);
        }
    }
}
