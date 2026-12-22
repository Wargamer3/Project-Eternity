using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// The JSON of a binary glTF file, read without its meshes or textures, for a game to read and edit the data its own extensions keep there.
    /// Save writes the edited JSON with the file's binary chunk copied byte for byte, so every accessor keeps its data. The binary chunk is read
    /// from the file only when an accessor or Save needs it.
    /// </summary>
    public sealed class SceneryGlbDocument
    {
        private const uint GlbMagic = 0x46546C67;
        private const uint GlbVersion = 2;
        private const uint JsonChunkType = 0x4E4F534A;
        private const uint BinaryChunkType = 0x004E4942;
        private const int HeaderByteCount = 12;
        private const int ChunkHeaderByteCount = 8;
        private const int ChunkAlignment = 4;
        private const byte JsonPadding = 0x20;
        private const int FloatComponentType = 5126;
        private const int Vector3ByteCount = 12;

        public readonly string FilePath;
        public readonly JsonObject Root;

        /// <summary>
        /// Where the binary chunk's data starts in the file and how long it is; a length of -1 when the file has none.
        /// </summary>
        private long BinaryChunkStart;
        private readonly int BinaryChunkLength;

        public SceneryGlbDocument(string FilePath)
        {
            this.FilePath = FilePath;
            BinaryChunkLength = -1;
            FileStream FS = new FileStream(FilePath, FileMode.Open, FileAccess.Read);
            BinaryReader BR = new BinaryReader(FS);
            BR.ReadUInt32();
            BR.ReadUInt32();
            uint FileLength = BR.ReadUInt32();
            int JsonLength = BR.ReadInt32();
            BR.ReadUInt32();
            Root = JsonNode.Parse(Encoding.UTF8.GetString(BR.ReadBytes(JsonLength))).AsObject();
            long ChunkStart = HeaderByteCount + ChunkHeaderByteCount + JsonLength;
            if (ChunkStart + ChunkHeaderByteCount <= FileLength)
            {
                FS.Seek(ChunkStart, SeekOrigin.Begin);
                BinaryChunkLength = BR.ReadInt32();
                BR.ReadUInt32();
                BinaryChunkStart = ChunkStart + ChunkHeaderByteCount;
            }

            BR.Close();
            FS.Close();
        }

        /// <summary>
        /// The named extension of the default scene, or null when the scene has none.
        /// </summary>
        public JsonObject GetSceneExtension(string ExtensionName)
        {
            int SceneIndex = 0;
            if (Root.ContainsKey("scene"))
            {
                SceneIndex = Root["scene"].GetValue<int>();
            }

            return GetExtension(Root["scenes"][SceneIndex].AsObject(), ExtensionName);
        }

        /// <summary>
        /// The named extension of the document itself, or null when it has none.
        /// </summary>
        public JsonObject GetRootExtension(string ExtensionName)
        {
            return GetExtension(Root, ExtensionName);
        }

        /// <summary>
        /// The named extension of a JSON object of the document, such as a node, or null when it has none.
        /// </summary>
        public static JsonObject GetExtension(JsonObject Owner, string ExtensionName)
        {
            if (!Owner.ContainsKey("extensions"))
            {
                return null;
            }

            JsonObject Extensions = Owner["extensions"].AsObject();
            if (!Extensions.ContainsKey(ExtensionName))
            {
                return null;
            }

            return Extensions[ExtensionName].AsObject();
        }

        /// <summary>
        /// The nodes of the default scene and their descendants, with the matrix taking each one's space to the scene's. A scene may hold no node,
        /// as one that only carries a race track.
        /// </summary>
        public void GetSceneNodes(List<JsonObject> ListNode, List<Matrix> ListNodeToScene)
        {
            int SceneIndex = 0;
            if (Root.ContainsKey("scene"))
            {
                SceneIndex = Root["scene"].GetValue<int>();
            }

            JsonObject DefaultScene = Root["scenes"][SceneIndex].AsObject();
            if (!DefaultScene.ContainsKey("nodes"))
            {
                return;
            }

            JsonArray ArrayNode = Root["nodes"].AsArray();
            foreach (JsonNode ChildIndex in DefaultScene["nodes"].AsArray())
            {
                AddNode(ArrayNode, ChildIndex.GetValue<int>(), Matrix.Identity, ListNode, ListNodeToScene);
            }
        }

        private static void AddNode(JsonArray ArrayNode, int NodeIndex, Matrix ParentToScene, List<JsonObject> ListNode, List<Matrix> ListNodeToScene)
        {
            JsonObject SceneNode = ArrayNode[NodeIndex].AsObject();
            Matrix NodeToScene = GetLocalMatrix(SceneNode) * ParentToScene;
            ListNode.Add(SceneNode);
            ListNodeToScene.Add(NodeToScene);
            if (SceneNode.ContainsKey("children"))
            {
                foreach (JsonNode ChildIndex in SceneNode["children"].AsArray())
                {
                    AddNode(ArrayNode, ChildIndex.GetValue<int>(), NodeToScene, ListNode, ListNodeToScene);
                }
            }
        }

        /// <summary>
        /// A node's matrix, or its scale, rotation and translation, for row vectors as XNA multiplies them.
        /// </summary>
        public static Matrix GetLocalMatrix(JsonObject SceneNode)
        {
            if (SceneNode.ContainsKey("matrix"))
            {
                JsonArray ArrayValue = SceneNode["matrix"].AsArray();
                float[] ArrayNumber = new float[16];
                for (int V = 0; V < 16; V++)
                {
                    ArrayNumber[V] = ArrayValue[V].GetValue<float>();
                }

                return new Matrix(ArrayNumber[0], ArrayNumber[1], ArrayNumber[2], ArrayNumber[3], ArrayNumber[4], ArrayNumber[5], ArrayNumber[6], ArrayNumber[7],
                    ArrayNumber[8], ArrayNumber[9], ArrayNumber[10], ArrayNumber[11], ArrayNumber[12], ArrayNumber[13], ArrayNumber[14], ArrayNumber[15]);
            }

            Matrix LocalMatrix = Matrix.Identity;
            if (SceneNode.ContainsKey("scale"))
            {
                LocalMatrix = Matrix.CreateScale(ReadVector3(SceneNode["scale"].AsArray()));
            }

            if (SceneNode.ContainsKey("rotation"))
            {
                JsonArray ArrayRotation = SceneNode["rotation"].AsArray();
                Quaternion Rotation = new Quaternion(ArrayRotation[0].GetValue<float>(), ArrayRotation[1].GetValue<float>(), ArrayRotation[2].GetValue<float>(), ArrayRotation[3].GetValue<float>());
                LocalMatrix = LocalMatrix * Matrix.CreateFromQuaternion(Rotation);
            }

            if (SceneNode.ContainsKey("translation"))
            {
                LocalMatrix = LocalMatrix * Matrix.CreateTranslation(ReadVector3(SceneNode["translation"].AsArray()));
            }

            return LocalMatrix;
        }

        public static Vector3 ReadVector3(JsonArray ArrayValue)
        {
            return new Vector3(ArrayValue[0].GetValue<float>(), ArrayValue[1].GetValue<float>(), ArrayValue[2].GetValue<float>());
        }

        /// <summary>
        /// The values of an accessor of float VEC3, read from the binary chunk.
        /// </summary>
        public Vector3[] ReadVector3Accessor(int AccessorIndex)
        {
            JsonObject Accessor = Root["accessors"][AccessorIndex].AsObject();
            if (Accessor["componentType"].GetValue<int>() != FloatComponentType)
            {
                return new Vector3[0];
            }

            JsonObject View = Root["bufferViews"][Accessor["bufferView"].GetValue<int>()].AsObject();
            int Count = Accessor["count"].GetValue<int>();
            int Stride = Vector3ByteCount;
            if (View.ContainsKey("byteStride"))
            {
                Stride = View["byteStride"].GetValue<int>();
            }

            long ValueStart = BinaryChunkStart + GetOffset(View) + GetOffset(Accessor);
            FileStream FS = new FileStream(FilePath, FileMode.Open, FileAccess.Read);
            BinaryReader BR = new BinaryReader(FS);
            Vector3[] ArrayValue = new Vector3[Count];
            for (int V = 0; V < Count; V++)
            {
                FS.Seek(ValueStart, SeekOrigin.Begin);
                ArrayValue[V] = new Vector3(BR.ReadSingle(), BR.ReadSingle(), BR.ReadSingle());
                ValueStart += Stride;
            }

            BR.Close();
            FS.Close();
            return ArrayValue;
        }

        /// <summary>
        /// The bytes of an image the binary chunk stores, as its file holds them, such as a PNG.
        /// </summary>
        public byte[] ReadImageBytes(int ImageIndex)
        {
            JsonObject Image = Root["images"][ImageIndex].AsObject();
            JsonObject View = Root["bufferViews"][Image["bufferView"].GetValue<int>()].AsObject();
            FileStream FS = new FileStream(FilePath, FileMode.Open, FileAccess.Read);
            BinaryReader BR = new BinaryReader(FS);
            FS.Seek(BinaryChunkStart + GetOffset(View), SeekOrigin.Begin);
            byte[] ArrayImageByte = BR.ReadBytes(View["byteLength"].GetValue<int>());
            BR.Close();
            FS.Close();
            return ArrayImageByte;
        }

        private static long GetOffset(JsonObject Owner)
        {
            if (Owner.ContainsKey("byteOffset"))
            {
                return Owner["byteOffset"].GetValue<long>();
            }

            return 0;
        }

        /// <summary>
        /// Writes the JSON as it is now, padded with spaces, and the binary chunk as the file read held it. The chunk is read before the file
        /// is written, so the document may be saved over its own file.
        /// </summary>
        public void Save()
        {
            byte[] ArrayBinary = new byte[0];
            if (BinaryChunkLength >= 0)
            {
                FileStream SourceStream = new FileStream(FilePath, FileMode.Open, FileAccess.Read);
                SourceStream.Seek(BinaryChunkStart, SeekOrigin.Begin);
                ArrayBinary = new byte[BinaryChunkLength];
                int ReadCount = 0;
                while (ReadCount < BinaryChunkLength)
                {
                    ReadCount += SourceStream.Read(ArrayBinary, ReadCount, BinaryChunkLength - ReadCount);
                }

                SourceStream.Close();
            }

            byte[] ArrayJson = Encoding.UTF8.GetBytes(Root.ToJsonString());
            int JsonLength = GetAlignedLength(ArrayJson.Length);
            int FileLength = HeaderByteCount + ChunkHeaderByteCount + JsonLength;
            if (BinaryChunkLength >= 0)
            {
                FileLength += ChunkHeaderByteCount + ArrayBinary.Length;
            }

            FileStream FS = new FileStream(FilePath, FileMode.Create, FileAccess.Write);
            BinaryWriter BW = new BinaryWriter(FS);
            BW.Write(GlbMagic);
            BW.Write(GlbVersion);
            BW.Write(FileLength);
            BW.Write(JsonLength);
            BW.Write(JsonChunkType);
            BW.Write(ArrayJson);
            for (int P = ArrayJson.Length; P < JsonLength; P++)
            {
                BW.Write(JsonPadding);
            }

            if (BinaryChunkLength >= 0)
            {
                BW.Write(ArrayBinary.Length);
                BW.Write(BinaryChunkType);
                BW.Write(ArrayBinary);
                // The edited JSON's length moved the data, which the next image read or Save looks for in the new file.
                BinaryChunkStart = FileLength - ArrayBinary.Length;
            }

            BW.Close();
            FS.Close();
        }

        private static int GetAlignedLength(int Length)
        {
            return (Length + ChunkAlignment - 1) / ChunkAlignment * ChunkAlignment;
        }
    }
}
