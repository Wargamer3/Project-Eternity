using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    static class Png
    {
        public static void Write(string PathName, int Width, int Height, Color[] Pixels)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(PathName));
            byte[] ArrayRaw = new byte[Height * (1 + Width * 3)];
            for (int Y = 0; Y < Height; Y++)
            {
                int Row = Y * (1 + Width * 3);
                ArrayRaw[Row] = 0;
                for (int X = 0; X < Width; X++)
                {
                    Color Pixel = Pixels[Y * Width + X];
                    int At = Row + 1 + X * 3;
                    ArrayRaw[At] = Pixel.R;
                    ArrayRaw[At + 1] = Pixel.G;
                    ArrayRaw[At + 2] = Pixel.B;
                }
            }
        
        
            using (FileStream Stream = new FileStream(PathName, FileMode.Create, FileAccess.Write))
            {
                using (BinaryWriter BW = new BinaryWriter(Stream))
                {
                    BW.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
                    WriteChunk(BW, "IHDR", Header(Width, Height));
                    WriteChunk(BW, "IDAT", Zlib(ArrayRaw));
                    WriteChunk(BW, "IEND", Array.Empty<byte>());
                }
            }
        }

        static byte[] Header(int Width, int Height)
        {
            byte[] ArrayBytes = new byte[13];
            WriteInt(ArrayBytes, 0, Width);
            WriteInt(ArrayBytes, 4, Height);
            ArrayBytes[8] = 8;
            ArrayBytes[9] = 2;
            return ArrayBytes;
        }

        static byte[] Zlib(byte[] Raw)
        {
            using (MemoryStream Stream = new MemoryStream())
            {
                Stream.WriteByte(0x78);
                Stream.WriteByte(0x9C);
                using (DeflateStream Deflate = new DeflateStream(Stream, CompressionLevel.Fastest, true))
                {
                    Deflate.Write(Raw, 0, Raw.Length);
                }

                uint Adler = Adler32(Raw);
                Stream.WriteByte((byte)(Adler >> 24));
                Stream.WriteByte((byte)(Adler >> 16));
                Stream.WriteByte((byte)(Adler >> 8));
                Stream.WriteByte((byte)Adler);
                return Stream.ToArray();
            }
        }

        static uint Adler32(byte[] Data)
        {
            uint A = 1;
            uint B = 0;
            for (int D = 0; D < Data.Length; D++)
            {
                A = (A + Data[D]) % 65521;
                B = (B + A) % 65521;
            }

            return (B << 16) | A;
        }

        static void WriteChunk(BinaryWriter BW, string Type, byte[] Data)
        {
            byte[] ArrayName = System.Text.Encoding.ASCII.GetBytes(Type);
            byte[] ArrayLength = new byte[4];
            WriteInt(ArrayLength, 0, Data.Length);
            BW.Write(ArrayLength);
            BW.Write(ArrayName);
            BW.Write(Data);
            uint Crc = Crc32(ArrayName, Data);
            byte[] ArraySum = new byte[4];
            WriteInt(ArraySum, 0, (int)Crc);
            BW.Write(ArraySum);
        }

        static void WriteInt(byte[] Bytes, int At, int Value)
        {
            Bytes[At] = (byte)(Value >> 24);
            Bytes[At + 1] = (byte)(Value >> 16);
            Bytes[At + 2] = (byte)(Value >> 8);
            Bytes[At + 3] = (byte)Value;
        }

        static uint Crc32(byte[] Name, byte[] Data)
        {
            uint Crc = 0xFFFFFFFF;
            for (int N = 0; N < Name.Length; N++)
            {
                Crc = Step(Crc, Name[N]);
            }

            for (int D = 0; D < Data.Length; D++)
            {
                Crc = Step(Crc, Data[D]);
            }

            return Crc ^ 0xFFFFFFFF;
        }

        static uint Step(uint Crc, byte Value)
        {
            Crc ^= Value;
            for (int I = 0; I < 8; I++)
            {
                uint Mask;
                if ((Crc & 1) == 1)
                {
                    Mask = 0xEDB88320;
                }
                else
                {
                    Mask = 0;
                }
                Crc = (Crc >> 1) ^ Mask;
            }

            return Crc;
        }
    }
}
