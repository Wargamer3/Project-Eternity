using System.IO;

namespace ProjectEternity.Core.Graphics
{
    // The two chunks of a binary glTF file: its JSON text and its binary buffer.
    public sealed class TreeGlbChunks
    {
        public readonly byte[] ArrayJson;
        public readonly byte[] ArrayBinary;

        public TreeGlbChunks(string FilePath)
        {
            using (FileStream Stream = File.OpenRead(FilePath))
            {
                using (BinaryReader Reader = new BinaryReader(Stream))
                {
                    Stream.Position = 12;
                    int JsonLength = Reader.ReadInt32();
                    Reader.ReadUInt32();
                    ArrayJson = Reader.ReadBytes(JsonLength);
                    ArrayBinary = new byte[0];
                    if (Stream.Position + 8 <= Stream.Length)
                    {
                        int BinaryLength = Reader.ReadInt32();
                        Reader.ReadUInt32();
                        ArrayBinary = Reader.ReadBytes(BinaryLength);
                    }
                }
            }
        }
    }
}
