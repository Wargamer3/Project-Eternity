using System;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace ProjectEternity.Editors.BrightSkyImport
{
    /// <summary>
    /// A .PSS movie: an MPEG program stream with an MPEG-2 picture stream and a private stream of plain samples (SShd, SSbd), each channel in blocks of 512
    /// bytes. ffmpeg makes of both an .mp4 the engine's video player reads, and an .xnb beside it tells its size and length.
    /// </summary>
    public class DarkCloud2Movie
    {
        private const string ConverterName = "ffmpeg.exe";
        private const byte PackCode = 0xBA;
        private const byte EndCode = 0xB9;
        private const byte SoundCode = 0xBD;
        private const byte PictureCode = 0xE0;
        private const int PackLength = 14;
        private const int PacketHeadLength = 6;
        private const int PacketFlagLength = 3;
        private const int SoundTagLength = 4;

        /// <summary>
        /// SShd with its six numbers after its size, then SSbd and its size.
        /// </summary>
        private const int SoundHeadLength = 40;
        private const int SampleRatePlace = 12;
        private const int ChannelPlace = 16;
        private const int BlockPlace = 20;
        private const int SampleLength = 2;

        private const int Width = 512;
        private const int Height = 416;
        private const float FrameRate = 30f;
        private const string ReaderStart = "Microsoft.Xna.Framework.Content.";
        private static readonly string[] ArrayReader = { "VideoReader", "StringReader", "Int32Reader", "SingleReader" };

        private readonly MemoryStream Pictures;
        private readonly MemoryStream Sound;

        public DarkCloud2Movie(byte[] ArrayMovie)
        {
            Pictures = new MemoryStream();
            Sound = new MemoryStream();
            int Place = 0;
            while (Place + PacketHeadLength <= ArrayMovie.Length)
            {
                if (ArrayMovie[Place] != 0 || ArrayMovie[Place + 1] != 0 || ArrayMovie[Place + 2] != 1)
                {
                    ++Place;
                    continue;
                }

                byte Code = ArrayMovie[Place + 3];
                if (Code == EndCode)
                {
                    break;
                }

                if (Code == PackCode)
                {
                    Place += PackLength + (ArrayMovie[Place + PackLength - 1] & 7);
                    continue;
                }

                int Length = (ArrayMovie[Place + 4] << 8) | ArrayMovie[Place + 5];
                int DataStart = Place + PacketHeadLength;
                if (Code == PictureCode || Code == SoundCode)
                {
                    int HeadLength = PacketFlagLength + ArrayMovie[DataStart + 2];
                    if (Code == PictureCode)
                    {
                        Pictures.Write(ArrayMovie, DataStart + HeadLength, Length - HeadLength);
                    }
                    else
                    {
                        Sound.Write(ArrayMovie, DataStart + HeadLength + SoundTagLength, Length - HeadLength - SoundTagLength);
                    }
                }

                Place = DataStart + Length;
            }
        }

        /// <summary>
        /// The converter in the folders of the PATH, or null.
        /// </summary>
        public static string GetConverterPath()
        {
            foreach (string ActiveFolder in Environment.GetEnvironmentVariable("PATH").Split(Path.PathSeparator))
            {
                string ConverterPath = Path.Combine(ActiveFolder.Trim('"'), ConverterName);
                if (ActiveFolder.Length > 0 && File.Exists(ConverterPath))
                {
                    return ConverterPath;
                }
            }

            return null;
        }

        /// <summary>
        /// Writes MoviePath with .mp4 and .xnb. False when the converter refused the movie.
        /// </summary>
        public bool Save(string ConverterPath, string MoviePath)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(MoviePath));
            string PicturePath = Path.GetTempFileName();
            string SoundPath = Path.GetTempFileName();
            File.WriteAllBytes(PicturePath, Pictures.ToArray());
            int Milliseconds = WriteSound(SoundPath);

            string VideoPath = MoviePath + ".mp4";
            ProcessStartInfo ConverterStart = new ProcessStartInfo(ConverterPath, "-y -loglevel error -nostdin -f mpegvideo -i \"" + PicturePath + "\" -f wav -i \"" + SoundPath
                + "\" -c:v libx264 -preset slow -crf 20 -pix_fmt yuv420p -c:a aac -b:a 160k -movflags +faststart \"" + VideoPath + "\"");
            ConverterStart.UseShellExecute = false;
            ConverterStart.CreateNoWindow = true;
            bool IsConverted;
            using (Process Converter = Process.Start(ConverterStart))
            {
                Converter.WaitForExit();
                IsConverted = Converter.ExitCode == 0;
            }

            File.Delete(PicturePath);
            File.Delete(SoundPath);
            if (IsConverted)
            {
                WriteDescription(MoviePath + ".xnb", Path.GetFileName(VideoPath), Milliseconds);
            }

            return IsConverted;
        }

        /// <summary>
        /// The samples of both channels in turn, as a .wav file. Returns its length in milliseconds.
        /// </summary>
        private int WriteSound(string SoundPath)
        {
            byte[] ArraySound = Sound.ToArray();
            int SampleRate = BitConverter.ToInt32(ArraySound, SampleRatePlace);
            int ChannelCount = BitConverter.ToInt32(ArraySound, ChannelPlace);
            int BlockLength = BitConverter.ToInt32(ArraySound, BlockPlace);
            int RowLength = BlockLength * ChannelCount;
            int RowCount = (ArraySound.Length - SoundHeadLength) / RowLength;
            byte[] ArrayWoven = new byte[RowCount * RowLength];
            int Target = 0;
            for (int R = 0; R < RowCount; ++R)
            {
                for (int S = 0; S < BlockLength; S += SampleLength)
                {
                    for (int C = 0; C < ChannelCount; ++C)
                    {
                        int Source = SoundHeadLength + R * RowLength + C * BlockLength + S;
                        ArrayWoven[Target] = ArraySound[Source];
                        ArrayWoven[Target + 1] = ArraySound[Source + 1];
                        Target += SampleLength;
                    }
                }
            }

            int FrameLength = ChannelCount * SampleLength;
            using (BinaryWriter BW = new BinaryWriter(File.Create(SoundPath)))
            {
                BW.Write(Encoding.ASCII.GetBytes("RIFF"));
                BW.Write(36 + ArrayWoven.Length);
                BW.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
                BW.Write(16);
                BW.Write((short)1);
                BW.Write((short)ChannelCount);
                BW.Write(SampleRate);
                BW.Write(SampleRate * FrameLength);
                BW.Write((short)FrameLength);
                BW.Write((short)(SampleLength * 8));
                BW.Write(Encoding.ASCII.GetBytes("data"));
                BW.Write(ArrayWoven.Length);
                BW.Write(ArrayWoven);
            }

            return (int)(ArrayWoven.Length * 1000L / (SampleRate * FrameLength));
        }

        /// <summary>
        /// The Video asset the content manager reads: the file's name, its length, its size, its pictures in a second and the kind of its sound.
        /// </summary>
        private static void WriteDescription(string DescriptionPath, string VideoName, int Milliseconds)
        {
            MemoryStream Body = new MemoryStream();
            using (BinaryWriter BW = new BinaryWriter(Body))
            {
                BW.Write((byte)ArrayReader.Length);
                foreach (string ActiveReader in ArrayReader)
                {
                    BW.Write(ReaderStart + ActiveReader);
                    BW.Write(0);
                }

                // No shared resource, then the asset: each value has the number of its reader before it.
                BW.Write((byte)0);
                BW.Write((byte)1);
                BW.Write((byte)2);
                BW.Write(VideoName);
                BW.Write((byte)3);
                BW.Write(Milliseconds);
                BW.Write((byte)3);
                BW.Write(Width);
                BW.Write((byte)3);
                BW.Write(Height);
                BW.Write((byte)4);
                BW.Write(FrameRate);
                BW.Write((byte)3);
                BW.Write(0);
            }

            byte[] ArrayBody = Body.ToArray();
            using (BinaryWriter BW = new BinaryWriter(File.Create(DescriptionPath)))
            {
                BW.Write(Encoding.ASCII.GetBytes("XNBw"));
                BW.Write((byte)5);
                BW.Write((byte)1);
                BW.Write(10 + ArrayBody.Length);
                BW.Write(ArrayBody);
            }
        }
    }
}
