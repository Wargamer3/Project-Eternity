using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace ProjectEternity.Editors.BrightSkyImport
{
    /// <summary>
    /// A picture of a texture bank, decoded to straight RGBA, rows top to bottom.
    /// </summary>
    public class DarkCloudPicture
    {
        public readonly string Name;
        public readonly int Width;
        public readonly int Height;
        public readonly byte[] ArrayRgba;

        public DarkCloudPicture(string Name, int Width, int Height, byte[] ArrayRgba)
        {
            this.Name = Name;
            this.Width = Width;
            this.Height = Height;
            this.ArrayRgba = ArrayRgba;
        }

        public void SavePng(string FilePath)
        {
            byte[] ArrayBgra = new byte[ArrayRgba.Length];
            for (int P = 0; P < ArrayRgba.Length; P += 4)
            {
                ArrayBgra[P] = ArrayRgba[P + 2];
                ArrayBgra[P + 1] = ArrayRgba[P + 1];
                ArrayBgra[P + 2] = ArrayRgba[P];
                ArrayBgra[P + 3] = ArrayRgba[P + 3];
            }

            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
            Bitmap PictureBitmap = new Bitmap(Width, Height, PixelFormat.Format32bppArgb);
            BitmapData PictureData = PictureBitmap.LockBits(new Rectangle(0, 0, Width, Height), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            for (int Y = 0; Y < Height; ++Y)
            {
                Marshal.Copy(ArrayBgra, Y * Width * 4, PictureData.Scan0 + Y * PictureData.Stride, Width * 4);
            }

            PictureBitmap.UnlockBits(PictureData);
            PictureBitmap.Save(FilePath, ImageFormat.Png);
            PictureBitmap.Dispose();
        }
    }
}
