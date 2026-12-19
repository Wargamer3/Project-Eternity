using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Graphics
{
    // Writes a kitbashed tree as a binary glTF file laid out like the forest's scanned trees: the full level on the base node with
    // MSFT_lod naming the card levels, the trunk's collider alone in a "Collision" scene, the materials and images of the trunk's tree
    // with the card levels' atlas and material, and the node graph in the asset's extras. A scanned tree rebuilt as it stands has no graph.
    public sealed class TreeGlbWriter
    {
        public const int FloatComponent = 5126;
        const int IndexComponent = 5125;
        const int VertexTarget = 34962;
        const int IndexTarget = 34963;
        const uint GlbMagic = 0x46546C67;
        const uint JsonChunk = 0x4E4F534A;
        const uint BinaryChunk = 0x004E4942;
        const byte JsonPadding = 0x20;
        const byte BinaryPadding = 0;

        readonly MemoryStream Binary;
        readonly BinaryWriter BinaryOutput;
        readonly List<TreeGlbBufferView> ListViews;
        readonly List<TreeGlbAccessor> ListAccessors;

        public TreeGlbWriter()
        {
            Binary = new MemoryStream();
            BinaryOutput = new BinaryWriter(Binary);
            ListViews = new List<TreeGlbBufferView>();
            ListAccessors = new List<TreeGlbAccessor>();
        }

        public void Save(string FilePath, TreeAssembly Assembly, TreeGraph Graph, string MaterialSourcePath, float TreeHeight)
        {
            TreeGlbChunks Source = new TreeGlbChunks(MaterialSourcePath);
            using (JsonDocument SourceDocument = JsonDocument.Parse(Source.ArrayJson))
            {
                JsonElement SourceRoot = SourceDocument.RootElement;
                Dictionary<string, int> DicMaterialByName = new Dictionary<string, int>();
                JsonElement SourceMaterials = SourceRoot.GetProperty("materials");
                for (int M = 0; M < SourceMaterials.GetArrayLength(); M++)
                {
                    JsonElement MaterialName;
                    if (SourceMaterials[M].TryGetProperty("name", out MaterialName) && !DicMaterialByName.ContainsKey(MaterialName.GetString()))
                    {
                        DicMaterialByName.Add(MaterialName.GetString(), M);
                    }
                }

                List<int> ListImageViews = new List<int>();
                JsonElement SourceImages;
                bool HasImages = SourceRoot.TryGetProperty("images", out SourceImages);
                if (HasImages)
                {
                    foreach (JsonElement SourceImage in SourceImages.EnumerateArray())
                    {
                        JsonElement SourceView = SourceRoot.GetProperty("bufferViews")[SourceImage.GetProperty("bufferView").GetInt32()];
                        int ByteOffset = 0;
                        JsonElement OffsetElement;
                        if (SourceView.TryGetProperty("byteOffset", out OffsetElement))
                        {
                            ByteOffset = OffsetElement.GetInt32();
                        }
                        int ByteLength = SourceView.GetProperty("byteLength").GetInt32();
                        Align();
                        long Start = Binary.Position;
                        Binary.Write(Source.ArrayBinary, ByteOffset, ByteLength);
                        ListViews.Add(new TreeGlbBufferView(Start, ByteLength, 0));
                        ListImageViews.Add(ListViews.Count - 1);
                    }
                }

                TreeCardLevels Cards = TreeCardBake.Bake(Assembly, MaterialSourcePath);
                Align();
                long AtlasStart = Binary.Position;
                Binary.Write(Cards.ArrayAtlasPng, 0, Cards.ArrayAtlasPng.Length);
                ListViews.Add(new TreeGlbBufferView(AtlasStart, Cards.ArrayAtlasPng.Length, 0));
                int AtlasView = ListViews.Count - 1;
                int CardMaterial = SourceMaterials.GetArrayLength();
                DicMaterialByName.Add(Cards.CardMaterialName, CardMaterial);

                TreeTrunkHull Hull = new TreeTrunkHull(Assembly.ListTrunkPoints, TreeHeight);
                bool HasCollider = Hull.ListIndices.Count >= 12;
                int ColliderPositions = -1;
                int ColliderIndices = -1;
                if (HasCollider)
                {
                    ColliderPositions = AddPositions(Hull.ListPositions);
                    ColliderIndices = AddIndices(Hull.ListIndices);
                }

                List<List<TreeMaterialMesh>> ListLevels = new List<List<TreeMaterialMesh>>();
                ListLevels.Add(Assembly.ArrayLevelMeshes[0]);
                ListLevels.AddRange(Cards.ArrayLevelMeshes);
                int LevelCount = ListLevels.Count;
                List<List<TreeGlbPrimitive>> ListLevelPrimitives = new List<List<TreeGlbPrimitive>>();
                for (int L = 0; L < LevelCount; L++)
                {
                    List<TreeGlbPrimitive> ListPrimitives = new List<TreeGlbPrimitive>();
                    foreach (TreeMaterialMesh LevelMesh in ListLevels[L])
                    {
                        int MaterialIndex;
                        if (LevelMesh.ListIndices.Count == 0 || !DicMaterialByName.TryGetValue(LevelMesh.MaterialName, out MaterialIndex))
                        {
                            continue;
                        }
                        int Positions = AddPositions(LevelMesh.ListPositions);
                        int Normals = AddNormals(LevelMesh.ListNormals);
                        int Texcoords = AddTexcoords(LevelMesh.ListTexcoords);
                        int Wind = AddWind(LevelMesh.ListWind);
                        ListPrimitives.Add(new TreeGlbPrimitive(Positions, Normals, Texcoords, Wind, AddIndices(LevelMesh.ListIndices), MaterialIndex));
                    }
                    ListLevelPrimitives.Add(ListPrimitives);
                }
                Align();

                MemoryStream JsonText = new MemoryStream();
                using (Utf8JsonWriter Writer = new Utf8JsonWriter(JsonText))
                {
                    Writer.WriteStartObject();
                    Writer.WriteStartObject("asset");
                    Writer.WriteString("version", "2.0");
                    Writer.WriteString("generator", "Project Eternity tree kitbash");
                    if (Graph != null)
                    {
                        Writer.WriteStartObject("extras");
                        Writer.WritePropertyName(TreeGraph.ExtrasName);
                        Graph.Write(Writer);
                        Writer.WriteEndObject();
                    }
                    Writer.WriteEndObject();

                    Writer.WriteStartArray("extensionsUsed");
                    Writer.WriteStringValue("MSFT_lod");
                    Writer.WriteEndArray();

                    int BaseNode = 0;
                    if (HasCollider)
                    {
                        BaseNode = 1;
                    }
                    Writer.WriteNumber("scene", BaseNode);
                    Writer.WriteStartArray("scenes");
                    if (HasCollider)
                    {
                        WriteScene(Writer, "Collision", 0);
                    }
                    WriteScene(Writer, "Scene", BaseNode);
                    Writer.WriteEndArray();

                    string NodeName = Path.GetFileNameWithoutExtension(FilePath);
                    Writer.WriteStartArray("nodes");
                    if (HasCollider)
                    {
                        Writer.WriteStartObject();
                        Writer.WriteString("name", "Trunk collider");
                        Writer.WriteNumber("mesh", 0);
                        Writer.WriteEndObject();
                    }
                    for (int L = 0; L < LevelCount; L++)
                    {
                        Writer.WriteStartObject();
                        if (L == 0)
                        {
                            Writer.WriteString("name", NodeName);
                        }
                        else
                        {
                            Writer.WriteString("name", NodeName + "_LOD" + L);
                        }
                        Writer.WriteNumber("mesh", BaseNode + L);
                        if (L == 0 && LevelCount > 1)
                        {
                            Writer.WriteStartObject("extensions");
                            Writer.WriteStartObject("MSFT_lod");
                            Writer.WriteStartArray("ids");
                            for (int D = 1; D < LevelCount; D++)
                            {
                                Writer.WriteNumberValue(BaseNode + D);
                            }
                            Writer.WriteEndArray();
                            Writer.WriteEndObject();
                            Writer.WriteEndObject();
                            Writer.WriteStartObject("extras");
                            Writer.WriteStartArray("MSFT_screencoverage");
                            foreach (float Coverage in GetScreenCoverage(SourceRoot, LevelCount))
                            {
                                Writer.WriteNumberValue(Coverage);
                            }
                            Writer.WriteEndArray();
                            Writer.WriteEndObject();
                        }
                        Writer.WriteEndObject();
                    }
                    Writer.WriteEndArray();

                    Writer.WriteStartArray("meshes");
                    if (HasCollider)
                    {
                        Writer.WriteStartObject();
                        Writer.WriteStartArray("primitives");
                        Writer.WriteStartObject();
                        Writer.WriteStartObject("attributes");
                        Writer.WriteNumber("POSITION", ColliderPositions);
                        Writer.WriteEndObject();
                        Writer.WriteNumber("indices", ColliderIndices);
                        Writer.WriteEndObject();
                        Writer.WriteEndArray();
                        Writer.WriteEndObject();
                    }
                    foreach (List<TreeGlbPrimitive> ListPrimitives in ListLevelPrimitives)
                    {
                        Writer.WriteStartObject();
                        Writer.WriteStartArray("primitives");
                        foreach (TreeGlbPrimitive LevelPrimitive in ListPrimitives)
                        {
                            Writer.WriteStartObject();
                            Writer.WriteStartObject("attributes");
                            Writer.WriteNumber("POSITION", LevelPrimitive.Positions);
                            Writer.WriteNumber("NORMAL", LevelPrimitive.Normals);
                            Writer.WriteNumber("TEXCOORD_0", LevelPrimitive.Texcoords);
                            Writer.WriteNumber(TreeWind.AttributeName, LevelPrimitive.Wind);
                            Writer.WriteEndObject();
                            Writer.WriteNumber("indices", LevelPrimitive.Indices);
                            Writer.WriteNumber("material", LevelPrimitive.Material);
                            Writer.WriteEndObject();
                        }
                        Writer.WriteEndArray();
                        Writer.WriteEndObject();
                    }
                    Writer.WriteEndArray();

                    int AtlasImage = ListImageViews.Count;
                    int AtlasTexture = 0;
                    int LeafSampler = -1;
                    JsonElement SourceTextures;
                    bool HasTextures = SourceRoot.TryGetProperty("textures", out SourceTextures);
                    if (HasTextures)
                    {
                        AtlasTexture = SourceTextures.GetArrayLength();
                    }
                    JsonElement LeafMaterial = SourceMaterials[DicMaterialByName[Cards.LeafMaterialName]];
                    JsonElement LeafMetallic;
                    JsonElement LeafBaseColor;
                    JsonElement LeafSamplerElement;
                    if (LeafMaterial.TryGetProperty("pbrMetallicRoughness", out LeafMetallic) && LeafMetallic.TryGetProperty("baseColorTexture", out LeafBaseColor)
                        && SourceTextures[LeafBaseColor.GetProperty("index").GetInt32()].TryGetProperty("sampler", out LeafSamplerElement))
                    {
                        LeafSampler = LeafSamplerElement.GetInt32();
                    }

                    Writer.WriteStartArray("materials");
                    foreach (JsonElement SourceMaterial in SourceMaterials.EnumerateArray())
                    {
                        SourceMaterial.WriteTo(Writer);
                    }
                    WriteCardMaterial(Writer, LeafMaterial, Cards.CardMaterialName, AtlasTexture);
                    Writer.WriteEndArray();

                    Writer.WriteStartArray("textures");
                    if (HasTextures)
                    {
                        foreach (JsonElement SourceTexture in SourceTextures.EnumerateArray())
                        {
                            SourceTexture.WriteTo(Writer);
                        }
                    }
                    Writer.WriteStartObject();
                    if (LeafSampler >= 0)
                    {
                        Writer.WriteNumber("sampler", LeafSampler);
                    }
                    Writer.WriteNumber("source", AtlasImage);
                    Writer.WriteEndObject();
                    Writer.WriteEndArray();
                    JsonElement SourceSamplers;
                    if (SourceRoot.TryGetProperty("samplers", out SourceSamplers))
                    {
                        Writer.WritePropertyName("samplers");
                        SourceSamplers.WriteTo(Writer);
                    }
                    Writer.WriteStartArray("images");
                    if (HasImages)
                    {
                        for (int I = 0; I < ListImageViews.Count; I++)
                        {
                            JsonElement SourceImage = SourceImages[I];
                            Writer.WriteStartObject();
                            Writer.WriteNumber("bufferView", ListImageViews[I]);
                            JsonElement Property;
                            if (SourceImage.TryGetProperty("mimeType", out Property))
                            {
                                Writer.WriteString("mimeType", Property.GetString());
                            }
                            if (SourceImage.TryGetProperty("name", out Property))
                            {
                                Writer.WriteString("name", Property.GetString());
                            }
                            Writer.WriteEndObject();
                        }
                    }
                    Writer.WriteStartObject();
                    Writer.WriteNumber("bufferView", AtlasView);
                    Writer.WriteString("mimeType", "image/png");
                    Writer.WriteString("name", Cards.CardMaterialName);
                    Writer.WriteEndObject();
                    Writer.WriteEndArray();

                    Writer.WriteStartArray("buffers");
                    Writer.WriteStartObject();
                    Writer.WriteNumber("byteLength", Binary.Length);
                    Writer.WriteEndObject();
                    Writer.WriteEndArray();

                    Writer.WriteStartArray("bufferViews");
                    foreach (TreeGlbBufferView View in ListViews)
                    {
                        Writer.WriteStartObject();
                        Writer.WriteNumber("buffer", 0);
                        Writer.WriteNumber("byteOffset", View.Offset);
                        Writer.WriteNumber("byteLength", View.Length);
                        if (View.Target != 0)
                        {
                            Writer.WriteNumber("target", View.Target);
                        }
                        Writer.WriteEndObject();
                    }
                    Writer.WriteEndArray();

                    Writer.WriteStartArray("accessors");
                    foreach (TreeGlbAccessor Accessor in ListAccessors)
                    {
                        Writer.WriteStartObject();
                        Writer.WriteNumber("bufferView", Accessor.View);
                        Writer.WriteNumber("componentType", Accessor.ComponentType);
                        Writer.WriteNumber("count", Accessor.Count);
                        Writer.WriteString("type", Accessor.Type);
                        if (Accessor.HasBounds)
                        {
                            WriteVector(Writer, "min", Accessor.Minimum);
                            WriteVector(Writer, "max", Accessor.Maximum);
                        }
                        Writer.WriteEndObject();
                    }
                    Writer.WriteEndArray();
                    Writer.WriteEndObject();
                }

                WriteFile(FilePath, JsonText.ToArray());
            }
        }

        // The trunk's tree's screen heights of its first lighter levels and of its last, when it has that many levels, otherwise each
        // level at half the height of the one before.
        static List<float> GetScreenCoverage(JsonElement SourceRoot, int LevelCount)
        {
            List<float> ListCoverage = new List<float>();
            foreach (JsonElement SourceNode in SourceRoot.GetProperty("nodes").EnumerateArray())
            {
                JsonElement Extensions;
                JsonElement Detail;
                JsonElement Extras;
                JsonElement Coverage;
                if (SourceNode.TryGetProperty("extensions", out Extensions) && Extensions.TryGetProperty("MSFT_lod", out Detail)
                    && SourceNode.TryGetProperty("extras", out Extras) && Extras.TryGetProperty("MSFT_screencoverage", out Coverage) && Coverage.GetArrayLength() >= LevelCount)
                {
                    for (int L = 0; L < LevelCount - 1; L++)
                    {
                        ListCoverage.Add(Coverage[L].GetSingle());
                    }
                    ListCoverage.Add(Coverage[Coverage.GetArrayLength() - 1].GetSingle());
                    return ListCoverage;
                }
            }

            float LevelHeight = 0.30f;
            for (int L = 0; L < LevelCount - 1; L++)
            {
                ListCoverage.Add(LevelHeight);
                LevelHeight *= 0.5f;
            }
            ListCoverage.Add(0.0055f);
            return ListCoverage;
        }

        // A copy of the leaf material that reads the atlas: the leaf's other images belong to its cards and are left out.
        static void WriteCardMaterial(Utf8JsonWriter Writer, JsonElement LeafMaterial, string CardMaterialName, int AtlasTexture)
        {
            Writer.WriteStartObject();
            Writer.WriteString("name", CardMaterialName);
            foreach (JsonProperty LeafProperty in LeafMaterial.EnumerateObject())
            {
                if (LeafProperty.Name == "name" || LeafProperty.Name == "pbrMetallicRoughness" || LeafProperty.Name == "normalTexture" || LeafProperty.Name == "occlusionTexture"
                    || LeafProperty.Name == "emissiveTexture" || LeafProperty.Name == "extensions")
                {
                    continue;
                }

                LeafProperty.WriteTo(Writer);
            }

            Writer.WriteStartObject("pbrMetallicRoughness");
            JsonElement LeafMetallic;
            if (LeafMaterial.TryGetProperty("pbrMetallicRoughness", out LeafMetallic))
            {
                foreach (JsonProperty MetallicProperty in LeafMetallic.EnumerateObject())
                {
                    if (MetallicProperty.Name != "baseColorTexture" && MetallicProperty.Name != "metallicRoughnessTexture")
                    {
                        MetallicProperty.WriteTo(Writer);
                    }
                }
            }
            Writer.WriteStartObject("baseColorTexture");
            Writer.WriteNumber("index", AtlasTexture);
            Writer.WriteEndObject();
            Writer.WriteEndObject();
            Writer.WriteEndObject();
        }

        static void WriteScene(Utf8JsonWriter Writer, string SceneName, int SceneNode)
        {
            Writer.WriteStartObject();
            Writer.WriteString("name", SceneName);
            Writer.WriteStartArray("nodes");
            Writer.WriteNumberValue(SceneNode);
            Writer.WriteEndArray();
            Writer.WriteEndObject();
        }

        static void WriteVector(Utf8JsonWriter Writer, string PropertyName, Vector3 Value)
        {
            Writer.WriteStartArray(PropertyName);
            Writer.WriteNumberValue(Value.X);
            Writer.WriteNumberValue(Value.Y);
            Writer.WriteNumberValue(Value.Z);
            Writer.WriteEndArray();
        }

        void WriteFile(string FilePath, byte[] ArrayJson)
        {
            int JsonLength = (ArrayJson.Length + 3) / 4 * 4;
            int BinaryLength = Convert.ToInt32(Binary.Length);
            using (FileStream Stream = File.Create(FilePath))
            {
                using (BinaryWriter Output = new BinaryWriter(Stream))
                {
                    Output.Write(GlbMagic);
                    Output.Write(2u);
                    Output.Write(Convert.ToUInt32(12 + 8 + JsonLength + 8 + BinaryLength));
                    Output.Write(Convert.ToUInt32(JsonLength));
                    Output.Write(JsonChunk);
                    Output.Write(ArrayJson);
                    for (int P = ArrayJson.Length; P < JsonLength; P++)
                    {
                        Output.Write(JsonPadding);
                    }
                    Output.Write(Convert.ToUInt32(BinaryLength));
                    Output.Write(BinaryChunk);
                    Output.Write(Binary.GetBuffer(), 0, BinaryLength);
                }
            }
        }

        void Align()
        {
            while (Binary.Position % 4 != 0)
            {
                BinaryOutput.Write(BinaryPadding);
            }
        }

        int AddPositions(List<Vector3> ListValues)
        {
            Align();
            long Start = Binary.Position;
            Vector3 Minimum = new Vector3(float.MaxValue);
            Vector3 Maximum = new Vector3(float.MinValue);
            foreach (Vector3 Value in ListValues)
            {
                BinaryOutput.Write(Value.X);
                BinaryOutput.Write(Value.Y);
                BinaryOutput.Write(Value.Z);
                Minimum = Vector3.Min(Minimum, Value);
                Maximum = Vector3.Max(Maximum, Value);
            }
            ListViews.Add(new TreeGlbBufferView(Start, Binary.Position - Start, VertexTarget));
            ListAccessors.Add(new TreeGlbAccessor(ListViews.Count - 1, ListValues.Count, Minimum, Maximum));
            return ListAccessors.Count - 1;
        }

        int AddNormals(List<Vector3> ListValues)
        {
            Align();
            long Start = Binary.Position;
            foreach (Vector3 Value in ListValues)
            {
                BinaryOutput.Write(Value.X);
                BinaryOutput.Write(Value.Y);
                BinaryOutput.Write(Value.Z);
            }
            ListViews.Add(new TreeGlbBufferView(Start, Binary.Position - Start, VertexTarget));
            ListAccessors.Add(new TreeGlbAccessor(ListViews.Count - 1, FloatComponent, ListValues.Count, "VEC3"));
            return ListAccessors.Count - 1;
        }

        int AddTexcoords(List<Vector2> ListValues)
        {
            Align();
            long Start = Binary.Position;
            foreach (Vector2 Value in ListValues)
            {
                BinaryOutput.Write(Value.X);
                BinaryOutput.Write(Value.Y);
            }
            ListViews.Add(new TreeGlbBufferView(Start, Binary.Position - Start, VertexTarget));
            ListAccessors.Add(new TreeGlbAccessor(ListViews.Count - 1, FloatComponent, ListValues.Count, "VEC2"));
            return ListAccessors.Count - 1;
        }

        int AddWind(List<Vector4> ListValues)
        {
            Align();
            long Start = Binary.Position;
            foreach (Vector4 Value in ListValues)
            {
                BinaryOutput.Write(Value.X);
                BinaryOutput.Write(Value.Y);
                BinaryOutput.Write(Value.Z);
                BinaryOutput.Write(Value.W);
            }
            ListViews.Add(new TreeGlbBufferView(Start, Binary.Position - Start, VertexTarget));
            ListAccessors.Add(new TreeGlbAccessor(ListViews.Count - 1, FloatComponent, ListValues.Count, "VEC4"));
            return ListAccessors.Count - 1;
        }

        int AddIndices(List<int> ListValues)
        {
            Align();
            long Start = Binary.Position;
            foreach (int Value in ListValues)
            {
                BinaryOutput.Write(Convert.ToUInt32(Value));
            }
            ListViews.Add(new TreeGlbBufferView(Start, Binary.Position - Start, IndexTarget));
            ListAccessors.Add(new TreeGlbAccessor(ListViews.Count - 1, IndexComponent, ListValues.Count, "SCALAR"));
            return ListAccessors.Count - 1;
        }
    }
}
