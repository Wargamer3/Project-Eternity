using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Writes the levels of detail of a cliff model as a binary glTF file, with the pictures of the cliffs' folder.
    internal sealed class CliffGlbWriter
    {
        // From the folder of a world's cliffs to the pictures.
        private const string PictureFolder = "../../../Textures/Cliffs/";
        private const int FloatComponent = 5126;
        private const int IndexComponent = 5125;
        private const int VertexTarget = 34962;
        private const int IndexTarget = 34963;
        private const int GlbMagic = 0x46546C67;
        private const int JsonChunk = 0x4E4F534A;
        private const int BinaryChunk = 0x004E4942;
        // The share of the screen's height each level needs.
        private static readonly float[] ArrayScreenShare = new float[] { 0.55f, 0.2f, 0.01f };
        private static readonly string[] ArrayMaterialName = new string[] { "Cliff Rock", "Cliff Border" };
        private static readonly string[] ArrayPicture = new string[] { "Earth Cliff.jpg", "Earth Cliff Edge.jpg", "Earth Cliff Normal.jpg" };

        private readonly MemoryStream Binary;
        private readonly BinaryWriter BinaryOutput;
        private readonly List<int> ListViewStart;
        private readonly List<int> ListViewLength;
        // The accessors, written once the data is known. The first of a mesh holds its bounds.
        private readonly List<string> ListAccessor;

        internal CliffGlbWriter()
        {
            Binary = new MemoryStream();
            BinaryOutput = new BinaryWriter(Binary);
            ListViewStart = new List<int>();
            ListViewLength = new List<int>();
            ListAccessor = new List<string>();
        }

        internal void Save(string FilePath, List<List<CliffMesh>> ListLevel)
        {
            string ModelName = Path.GetFileNameWithoutExtension(FilePath);
            MemoryStream Text = new MemoryStream();
            using (Utf8JsonWriter Writer = new Utf8JsonWriter(Text))
            {
                Writer.WriteStartObject();
                Writer.WriteStartObject("asset");
                Writer.WriteString("version", "2.0");
                Writer.WriteString("generator", "Project Eternity cliffs");
                Writer.WriteEndObject();
                Writer.WriteStartArray("extensionsUsed");
                Writer.WriteStringValue("MSFT_lod");
                Writer.WriteEndArray();
                Writer.WriteNumber("scene", 0);
                Writer.WriteStartArray("scenes");
                Writer.WriteStartObject();
                Writer.WriteString("name", "Scene");
                Writer.WriteStartArray("nodes");
                Writer.WriteNumberValue(0);
                Writer.WriteEndArray();
                Writer.WriteEndObject();
                Writer.WriteEndArray();
                WriteNodes(Writer, ModelName, ListLevel.Count);
                WriteMeshes(Writer, ModelName, ListLevel);
                WriteMaterials(Writer);
                WriteData(Writer);
                Writer.WriteEndObject();
            }

            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
            using (BinaryWriter Output = new BinaryWriter(File.Create(FilePath)))
            {
                byte[] ArrayText = Pad(Text.ToArray(), 0x20);
                byte[] ArrayData = Pad(Binary.ToArray(), 0);
                Output.Write(GlbMagic);
                Output.Write(2);
                Output.Write(12 + 8 + ArrayText.Length + 8 + ArrayData.Length);
                Output.Write(ArrayText.Length);
                Output.Write(JsonChunk);
                Output.Write(ArrayText);
                Output.Write(ArrayData.Length);
                Output.Write(BinaryChunk);
                Output.Write(ArrayData);
            }
        }

        // A chunk ends at a multiple of 4 bytes.
        private static byte[] Pad(byte[] ArrayByte, byte Padding)
        {
            byte[] ArrayPadded = new byte[(ArrayByte.Length + 3) / 4 * 4];
            Array.Fill(ArrayPadded, Padding);
            ArrayByte.CopyTo(ArrayPadded, 0);
            return ArrayPadded;
        }

        private static void WriteNodes(Utf8JsonWriter Writer, string ModelName, int LevelCount)
        {
            Writer.WriteStartArray("nodes");
            for (int L = 0; L < LevelCount; L++)
            {
                Writer.WriteStartObject();
                Writer.WriteString("name", GetLevelName(ModelName, L));
                Writer.WriteNumber("mesh", L);
                if (L == 0 && LevelCount > 1)
                {
                    Writer.WriteStartObject("extensions");
                    Writer.WriteStartObject("MSFT_lod");
                    Writer.WriteStartArray("ids");
                    for (int D = 1; D < LevelCount; D++)
                    {
                        Writer.WriteNumberValue(D);
                    }
                    Writer.WriteEndArray();
                    Writer.WriteEndObject();
                    Writer.WriteEndObject();
                    Writer.WriteStartObject("extras");
                    Writer.WriteStartArray("MSFT_screencoverage");
                    foreach (float ScreenShare in ArrayScreenShare)
                    {
                        Writer.WriteNumberValue(ScreenShare);
                    }
                    Writer.WriteEndArray();
                    Writer.WriteEndObject();
                }
                Writer.WriteEndObject();
            }
            Writer.WriteEndArray();
        }

        private static string GetLevelName(string ModelName, int Level)
        {
            if (Level == 0)
            {
                return ModelName;
            }

            return ModelName + " LOD" + Level;
        }

        private void WriteMeshes(Utf8JsonWriter Writer, string ModelName, List<List<CliffMesh>> ListLevel)
        {
            Writer.WriteStartArray("meshes");
            for (int L = 0; L < ListLevel.Count; L++)
            {
                Writer.WriteStartObject();
                Writer.WriteString("name", GetLevelName(ModelName, L));
                Writer.WriteStartArray("primitives");
                foreach (CliffMesh Mesh in ListLevel[L])
                {
                    if (Mesh.ListIndex.Count == 0)
                    {
                        continue;
                    }

                    Writer.WriteStartObject();
                    Writer.WriteStartObject("attributes");
                    Writer.WriteNumber("POSITION", AddVectors(Mesh.ListPosition, true));
                    Writer.WriteNumber("NORMAL", AddVectors(Mesh.ListNormal, false));
                    Writer.WriteNumber("TEXCOORD_0", AddTexcoords(Mesh.ListTexcoord));
                    Writer.WriteNumber("COLOR_0", AddVectors(Mesh.ListColor, false));
                    Writer.WriteEndObject();
                    Writer.WriteNumber("indices", AddIndices(Mesh.ListIndex));
                    Writer.WriteNumber("material", Convert.ToInt32(Mesh.Material));
                    Writer.WriteEndObject();
                }
                Writer.WriteEndArray();
                Writer.WriteEndObject();
            }
            Writer.WriteEndArray();
        }

        private static void WriteMaterials(Utf8JsonWriter Writer)
        {
            Writer.WriteStartArray("materials");
            for (int M = 0; M < ArrayMaterialName.Length; M++)
            {
                Writer.WriteStartObject();
                Writer.WriteString("name", ArrayMaterialName[M]);
                Writer.WriteStartObject("pbrMetallicRoughness");
                WriteTexture(Writer, "baseColorTexture", M);
                Writer.WriteNumber("metallicFactor", 0);
                Writer.WriteNumber("roughnessFactor", 0.9);
                Writer.WriteEndObject();
                if (M == Convert.ToInt32(CliffMesh.Materials.Rock))
                {
                    WriteTexture(Writer, "normalTexture", ArrayMaterialName.Length);
                }
                Writer.WriteEndObject();
            }
            Writer.WriteEndArray();

            Writer.WriteStartArray("textures");
            for (int P = 0; P < ArrayPicture.Length; P++)
            {
                Writer.WriteStartObject();
                Writer.WriteNumber("source", P);
                Writer.WriteNumber("sampler", 0);
                Writer.WriteEndObject();
            }
            Writer.WriteEndArray();
            Writer.WriteStartArray("samplers");
            Writer.WriteStartObject();
            Writer.WriteNumber("magFilter", 9729);
            Writer.WriteNumber("minFilter", 9987);
            Writer.WriteEndObject();
            Writer.WriteEndArray();
            Writer.WriteStartArray("images");
            foreach (string Picture in ArrayPicture)
            {
                Writer.WriteStartObject();
                Writer.WriteString("uri", PictureFolder + Uri.EscapeDataString(Picture));
                Writer.WriteEndObject();
            }
            Writer.WriteEndArray();
        }

        private static void WriteTexture(Utf8JsonWriter Writer, string Use, int Texture)
        {
            Writer.WriteStartObject(Use);
            Writer.WriteNumber("index", Texture);
            Writer.WriteEndObject();
        }

        private void WriteData(Utf8JsonWriter Writer)
        {
            Writer.WriteStartArray("accessors");
            foreach (string Accessor in ListAccessor)
            {
                Writer.WriteRawValue(Accessor);
            }
            Writer.WriteEndArray();
            Writer.WriteStartArray("bufferViews");
            for (int V = 0; V < ListViewStart.Count; V++)
            {
                Writer.WriteStartObject();
                Writer.WriteNumber("buffer", 0);
                Writer.WriteNumber("byteOffset", ListViewStart[V]);
                Writer.WriteNumber("byteLength", ListViewLength[V]);
                // The indices come last of the five views of a mesh.
                int Target = VertexTarget;
                if (V % 5 == 4)
                {
                    Target = IndexTarget;
                }
                Writer.WriteNumber("target", Target);
                Writer.WriteEndObject();
            }
            Writer.WriteEndArray();
            Writer.WriteStartArray("buffers");
            Writer.WriteStartObject();
            Writer.WriteNumber("byteLength", (Binary.Length + 3) / 4 * 4);
            Writer.WriteEndObject();
            Writer.WriteEndArray();
        }

        private int AddVectors(List<Vector3> ListVector, bool WithBounds)
        {
            int Start = Convert.ToInt32(Binary.Position);
            Vector3 Lowest = new Vector3(float.MaxValue);
            Vector3 Highest = new Vector3(float.MinValue);
            foreach (Vector3 Value in ListVector)
            {
                BinaryOutput.Write(Value.X);
                BinaryOutput.Write(Value.Y);
                BinaryOutput.Write(Value.Z);
                Lowest = Vector3.Min(Lowest, Value);
                Highest = Vector3.Max(Highest, Value);
            }

            float[] ArrayLowest = null;
            float[] ArrayHighest = null;
            if (WithBounds)
            {
                ArrayLowest = new float[] { Lowest.X, Lowest.Y, Lowest.Z };
                ArrayHighest = new float[] { Highest.X, Highest.Y, Highest.Z };
            }

            return AddAccessor(Start, FloatComponent, ListVector.Count, "VEC3", ArrayLowest, ArrayHighest);
        }

        private int AddTexcoords(List<Vector2> ListTexcoord)
        {
            int Start = Convert.ToInt32(Binary.Position);
            // A picture repeats, so the whole repeats before the first point are left out.
            Vector2 Shift = new Vector2(MathF.Floor(ListTexcoord[0].X), MathF.Floor(ListTexcoord[0].Y));
            foreach (Vector2 Texcoord in ListTexcoord)
            {
                BinaryOutput.Write(Texcoord.X - Shift.X);
                BinaryOutput.Write(Texcoord.Y - Shift.Y);
            }

            return AddAccessor(Start, FloatComponent, ListTexcoord.Count, "VEC2", null, null);
        }

        private int AddIndices(List<int> ListIndex)
        {
            int Start = Convert.ToInt32(Binary.Position);
            foreach (int Vertex in ListIndex)
            {
                BinaryOutput.Write(Vertex);
            }

            return AddAccessor(Start, IndexComponent, ListIndex.Count, "SCALAR", null, null);
        }

        private int AddAccessor(int Start, int Component, int Count, string Shape, float[] ArrayLowest, float[] ArrayHighest)
        {
            ListViewStart.Add(Start);
            ListViewLength.Add(Convert.ToInt32(Binary.Position) - Start);
            MemoryStream Text = new MemoryStream();
            using (Utf8JsonWriter Writer = new Utf8JsonWriter(Text))
            {
                Writer.WriteStartObject();
                Writer.WriteNumber("bufferView", ListViewStart.Count - 1);
                Writer.WriteNumber("componentType", Component);
                Writer.WriteNumber("count", Count);
                Writer.WriteString("type", Shape);
                if (ArrayLowest != null)
                {
                    WriteBound(Writer, "min", ArrayLowest);
                    WriteBound(Writer, "max", ArrayHighest);
                }
                Writer.WriteEndObject();
            }

            ListAccessor.Add(System.Text.Encoding.UTF8.GetString(Text.ToArray()));
            return ListAccessor.Count - 1;
        }

        private static void WriteBound(Utf8JsonWriter Writer, string Side, float[] ArrayBound)
        {
            Writer.WriteStartArray(Side);
            foreach (float Bound in ArrayBound)
            {
                Writer.WriteNumberValue(Bound);
            }
            Writer.WriteEndArray();
        }
    }
}
