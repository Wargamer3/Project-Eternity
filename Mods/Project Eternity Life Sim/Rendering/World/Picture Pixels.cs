using System;
using System.Collections.Generic;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The texels of a picture, read from the file the content project makes of it. A picture that goes into an array and whose heights the game reads would
    // otherwise come back from the graphics card, which waits for all it was drawing each time.
    public sealed class PicturePixels
    {
        public const int BytesPerTexel = 4;
        // The file starts with its mark, its platform, its version, its flags and its length.
        private const int HeaderLength = 10;

        public readonly string Asset;
        public readonly int Side;
        // From the picture itself down to a single texel, each half the size of the one before it.
        public readonly List<byte[]> ListLevel;

        // The picture must be a square, not compressed.
        public PicturePixels(string Asset)
        {
            this.Asset = Asset;
            ListLevel = new List<byte[]>();
            string PathName = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Content", Asset + ".xnb");
            using (BinaryReader BR = new BinaryReader(File.OpenRead(PathName)))
            {
                BR.BaseStream.Position = HeaderLength;
                int ReaderCount = BR.Read7BitEncodedInt();
                for (int R = 0; R < ReaderCount; R++)
                {
                    BR.ReadString();
                    BR.ReadInt32();
                }

                // How many resources it shares, its type and its texel format.
                BR.Read7BitEncodedInt();
                BR.Read7BitEncodedInt();
                BR.ReadInt32();
                Side = BR.ReadInt32();
                BR.ReadInt32();
                int LevelCount = BR.ReadInt32();
                for (int L = 0; L < LevelCount; L++)
                {
                    ListLevel.Add(BR.ReadBytes(BR.ReadInt32()));
                }
            }
        }

        // The place in ListLevel of the picture reduced to a side.
        public int GetLevel(int LevelSide)
        {
            int Level = 0;
            while (Side >> Level > LevelSide)
            {
                Level++;
            }

            return Level;
        }
    }
}
