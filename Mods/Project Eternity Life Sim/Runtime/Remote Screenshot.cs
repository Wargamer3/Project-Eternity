using System;
using System.Net;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A /screenshot answer written and sent on a worker thread, so the frame only pays for copying the back buffer.
    // It is an uncompressed 24-bit BMP: nothing to encode, and the back buffer's alpha, which the window ignores, is left out.
    public sealed class RemoteScreenshot
    {
        private const int HeaderSize = 54;

        private readonly HttpListenerContext Request;
        private readonly Color[] ArrayPixel;
        private readonly int Width;
        private readonly int Height;

        public RemoteScreenshot(HttpListenerContext Request, Color[] ArrayPixel, int Width, int Height)
        {
            this.Request = Request;
            this.ArrayPixel = ArrayPixel;
            this.Width = Width;
            this.Height = Height;
        }

        public void Answer()
        {
            byte[] ArrayBody = WriteBitmap();
            Request.Response.StatusCode = 200;
            Request.Response.ContentType = "image/bmp";
            Request.Response.ContentLength64 = ArrayBody.Length;
            Request.Response.OutputStream.Write(ArrayBody, 0, ArrayBody.Length);
            Request.Response.Close();
        }

        byte[] WriteBitmap()
        {
            int RowSize = (Width * 3 + 3) / 4 * 4;
            byte[] ArrayBody = new byte[HeaderSize + RowSize * Height];
            ArrayBody[0] = (byte)'B';
            ArrayBody[1] = (byte)'M';
            WriteLittleEndian(ArrayBody, 2, ArrayBody.Length);
            WriteLittleEndian(ArrayBody, 10, HeaderSize);
            WriteLittleEndian(ArrayBody, 14, 40);
            WriteLittleEndian(ArrayBody, 18, Width);
            // A negative height stores the rows top to bottom, as the back buffer has them.
            WriteLittleEndian(ArrayBody, 22, -Height);
            ArrayBody[26] = 1;
            ArrayBody[28] = 24;
            for (int Y = 0; Y < Height; Y++)
            {
                int RowStart = HeaderSize + Y * RowSize;
                for (int X = 0; X < Width; X++)
                {
                    Color ActivePixel = ArrayPixel[Y * Width + X];
                    ArrayBody[RowStart + X * 3] = ActivePixel.B;
                    ArrayBody[RowStart + X * 3 + 1] = ActivePixel.G;
                    ArrayBody[RowStart + X * 3 + 2] = ActivePixel.R;
                }
            }
            return ArrayBody;
        }

        static void WriteLittleEndian(byte[] ArrayTarget, int Offset, int Value)
        {
            ArrayTarget[Offset] = (byte)Value;
            ArrayTarget[Offset + 1] = (byte)(Value >> 8);
            ArrayTarget[Offset + 2] = (byte)(Value >> 16);
            ArrayTarget[Offset + 3] = (byte)(Value >> 24);
        }
    }
}
