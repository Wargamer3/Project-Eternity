using System;
using System.IO;
using System.Text;
using System.Text.Json.Nodes;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A .glb read as its two parts, the description and the data it points to, so parts of a model can be put in another.
    /// </summary>
    public class GlbFile
    {
        private const uint GlbMagic = 0x46546C67;
        private const uint GlbVersion = 2;
        private const uint JsonChunkType = 0x4E4F534A;
        private const uint BinaryChunkType = 0x004E4942;
        private const int HeaderSize = 12;
        private const int ChunkHeaderSize = 8;
        private const int DataAlignment = 4;

        public readonly JsonObject Document;
        private readonly MemoryStream Data;

        public GlbFile(string FilePath)
        {
            byte[] ArrayFile = File.ReadAllBytes(FilePath);
            int JsonLength = BitConverter.ToInt32(ArrayFile, HeaderSize);
            int JsonStart = HeaderSize + ChunkHeaderSize;
            Document = JsonNode.Parse(Encoding.UTF8.GetString(ArrayFile, JsonStart, JsonLength)).AsObject();
            int DataHeader = JsonStart + JsonLength;
            Data = new MemoryStream();
            Data.Write(ArrayFile, DataHeader + ChunkHeaderSize, BitConverter.ToInt32(ArrayFile, DataHeader));
        }

        /// <summary>
        /// A model with nothing but the nodes of Source, their meshes left out.
        /// </summary>
        public GlbFile(GlbFile Source)
        {
            Document = JsonNode.Parse(Source.Document.ToJsonString()).AsObject();
            string[] ArrayListName = { "accessors", "animations", "bufferViews", "images", "materials", "meshes", "samplers", "skins", "textures" };
            foreach (string ListName in ArrayListName)
            {
                Document.Remove(ListName);
            }

            foreach (JsonNode ActiveNode in Document["nodes"].AsArray())
            {
                ActiveNode.AsObject().Remove("mesh");
                ActiveNode.AsObject().Remove("skin");
            }

            Data = new MemoryStream();
        }

        /// <summary>
        /// One of the lists of the description, made when the model has none.
        /// </summary>
        public JsonArray GetList(string ListName)
        {
            if (Document[ListName] == null)
            {
                Document[ListName] = new JsonArray();
            }

            return Document[ListName].AsArray();
        }

        public byte[] GetData(int Start, int Length)
        {
            byte[] ArrayPart = new byte[Length];
            Array.Copy(Data.GetBuffer(), Start, ArrayPart, 0, Length);
            return ArrayPart;
        }

        /// <summary>
        /// Puts data after the model's own; returns where it starts.
        /// </summary>
        public int AddData(byte[] ArrayPart)
        {
            Data.Position = Data.Length;
            while (Data.Length % DataAlignment != 0)
            {
                Data.WriteByte(0);
            }

            int Start = (int)Data.Length;
            Data.Write(ArrayPart, 0, ArrayPart.Length);
            return Start;
        }

        public void Save(Stream Target)
        {
            Data.Position = Data.Length;
            while (Data.Length % DataAlignment != 0)
            {
                Data.WriteByte(0);
            }

            JsonObject Buffer = new JsonObject();
            Buffer["byteLength"] = (int)Data.Length;
            JsonArray ArrayBuffer = new JsonArray();
            ArrayBuffer.Add(Buffer);
            Document["buffers"] = ArrayBuffer;

            byte[] ArrayJson = Encoding.UTF8.GetBytes(Document.ToJsonString());
            int JsonLength = (ArrayJson.Length + DataAlignment - 1) / DataAlignment * DataAlignment;
            BinaryWriter BW = new BinaryWriter(Target, Encoding.UTF8, true);
            BW.Write(GlbMagic);
            BW.Write(GlbVersion);
            BW.Write((uint)(HeaderSize + ChunkHeaderSize + JsonLength + ChunkHeaderSize + Data.Length));
            BW.Write((uint)JsonLength);
            BW.Write(JsonChunkType);
            BW.Write(ArrayJson);
            for (int P = ArrayJson.Length; P < JsonLength; ++P)
            {
                BW.Write((byte)' ');
            }

            BW.Write((uint)Data.Length);
            BW.Write(BinaryChunkType);
            BW.Flush();
            Data.WriteTo(Target);
        }
    }
}
