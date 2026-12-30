using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace ProjectEternity.Core.Graphics.Importing
{
    // A Mixamo file that a worker reads once, for every body that plays it.
    public sealed class MixamoClipFile
    {
        // A crowd that arrives asks for dozens of clips at once. A third of the processors read them, so the game keeps its own.
        private static readonly TaskScheduler ReadingScheduler = new ConcurrentExclusiveSchedulerPair(TaskScheduler.Default, System.Math.Max(1, System.Environment.ProcessorCount / 3)).ConcurrentScheduler;

        private readonly string FilePath;
        private readonly object ReadingLock;
        private Task<MixamoMotion> Reading;
        private MixamoMotion Motion;
        private float Duration;
        private bool HasDuration;

        public MixamoClipFile(string FilePath)
        {
            this.FilePath = FilePath;
            ReadingLock = new object();
        }

        public void StartReading()
        {
            if (Reading == null)
            {
                Reading = Task.Factory.StartNew(Read, CancellationToken.None, TaskCreationOptions.None, ReadingScheduler);
            }
        }

        public bool HasRead()
        {
            // A reading that failed counts too: GetMotion then shows why.
            return Motion != null || (Reading != null && Reading.IsCompleted);
        }

        // The motion right away. The file is read here when no worker has reached it, rather than after all those that wait before it.
        public MixamoMotion GetMotion()
        {
            if (Motion != null)
            {
                return Motion;
            }

            lock (ReadingLock)
            {
                if (Motion == null)
                {
                    Motion = MixamoClips.ReadMotion(FilePath);
                }

                return Motion;
            }
        }

        private MixamoMotion Read()
        {
            // The pool gives the thread its usual priority back once this ends.
            Thread.CurrentThread.Priority = ThreadPriority.BelowNormal;
            return GetMotion();
        }

        public float GetDuration()
        {
            if (!HasDuration)
            {
                Duration = ReadDuration();
                HasDuration = true;
            }

            return Duration;
        }

        private float ReadDuration()
        {
            if (HasRead())
            {
                return GetReadDuration();
            }

            // FBX stores the take span separately from the keyframes. Seek over the mesh and curve payloads.
            using (BinaryReader Reader = new BinaryReader(File.OpenRead(FilePath)))
            {
                if (Encoding.ASCII.GetString(Reader.ReadBytes(23)) == "Kaydara FBX Binary  \0\u001a\0")
                {
                    bool Wide = Reader.ReadInt32() >= 7500;
                    if (FindNode(Reader, Wide, "Takes") && FindNode(Reader, Wide, "Take") && FindNode(Reader, Wide, "LocalTime", true) && Reader.ReadByte() == 'L')
                    {
                        long Start = Reader.ReadInt64();
                        if (Reader.ReadByte() == 'L')
                        {
                            long End = Reader.ReadInt64();
                            if (End > Start)
                            {
                                return (float)((End - (double)Start) / 46186158000d);
                            }
                        }
                    }
                }
            }
            return GetReadDuration();
        }

        private float GetReadDuration()
        {
            MixamoMotion ReadMotion = GetMotion();
            return ReadMotion.GetSeconds(ReadMotion.LastFrame);
        }

        private static bool FindNode(BinaryReader Reader, bool Wide, string Wanted, bool Properties = false)
        {
            Stream Stream = Reader.BaseStream;
            while (Stream.Position + 25 < Stream.Length)
            {
                long End;
                long Size;
                if (Wide)
                {
                    End = Reader.ReadInt64();
                    Reader.ReadInt64();
                    Size = Reader.ReadInt64();
                }
                else
                {
                    End = Reader.ReadUInt32();
                    Reader.ReadUInt32();
                    Size = Reader.ReadUInt32();
                }
                int Length = Reader.ReadByte();
                string Name = Encoding.ASCII.GetString(Reader.ReadBytes(Length));
                if (End <= Stream.Position || End > Stream.Length || Size < 0 || Size > End - Stream.Position)
                {
                    return false;
                }
                if (Name == Wanted)
                {
                    if (!Properties)
                    {
                        Stream.Position += Size;
                    }
                    return true;
                }
                Stream.Position = End;
            }
            return false;
        }
    }
}
