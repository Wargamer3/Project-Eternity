using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A picture taken with Max's camera (USER_PICTURE_INFO): 64 by 64 pixels of 16 bits, where it was taken, and who or what is on it. An idea for the
    /// inventions goes before the monster, the monster before the person.
    /// </summary>
    public class Photo
    {
        public const int Size = 64;
        public const int NoSubject = -1;
        private const int ChannelBits = 5;
        private const int ChannelLoss = 8 - ChannelBits;
        private const int ChannelMask = (1 << ChannelBits) - 1;

        public readonly int MapNumber;
        public readonly PhotoSubject Subject;
        private readonly ushort[] ArrayPixel;
        private Texture2D Picture;

        /// <summary>
        /// The photo was not seen in the menu yet.
        /// </summary>
        public bool IsNew;

        public Photo(int MapNumber, PhotoSubject Subject, Color[] ArrayColor)
        {
            this.MapNumber = MapNumber;
            this.Subject = Subject;
            ArrayPixel = new ushort[Size * Size];
            for (int P = 0; P < ArrayPixel.Length; ++P)
            {
                Color PixelColor = ArrayColor[P];
                ArrayPixel[P] = (ushort)((PixelColor.R >> ChannelLoss) | ((PixelColor.G >> ChannelLoss) << ChannelBits)
                    | ((PixelColor.B >> ChannelLoss) << (ChannelBits * 2)));
            }

            Picture = null;
            IsNew = true;
        }

        public Photo(BinaryReader BR)
        {
            MapNumber = BR.ReadInt32();
            int IdeaNumber = BR.ReadInt32();
            int MonsterNumber = BR.ReadInt32();
            Subject = new PhotoSubject(IdeaNumber, MonsterNumber, BR.ReadInt32());
            IsNew = BR.ReadBoolean();
            ArrayPixel = new ushort[Size * Size];
            for (int P = 0; P < ArrayPixel.Length; ++P)
            {
                ArrayPixel[P] = BR.ReadUInt16();
            }

            Picture = null;
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(MapNumber);
            BW.Write(Subject.IdeaNumber);
            BW.Write(Subject.MonsterNumber);
            BW.Write(Subject.PersonNumber);
            BW.Write(IsNew);
            foreach (ushort ActivePixel in ArrayPixel)
            {
                BW.Write(ActivePixel);
            }
        }

        public Texture2D GetPicture(GraphicsDevice Device)
        {
            if (Picture == null)
            {
                Color[] ArrayColor = new Color[ArrayPixel.Length];
                for (int P = 0; P < ArrayPixel.Length; ++P)
                {
                    ArrayColor[P] = new Color(GetChannel(ArrayPixel[P], 0), GetChannel(ArrayPixel[P], 1), GetChannel(ArrayPixel[P], 2));
                }

                Picture = new Texture2D(Device, Size, Size);
                Picture.SetData(ArrayColor);
            }

            return Picture;
        }

        private static int GetChannel(ushort Pixel, int Channel)
        {
            return ((Pixel >> (Channel * ChannelBits)) & ChannelMask) * byte.MaxValue / ChannelMask;
        }

        /// <summary>
        /// The photo was thrown away, or the game left.
        /// </summary>
        public void Dispose()
        {
            if (Picture != null)
            {
                Picture.Dispose();
                Picture = null;
            }
        }
    }
}
