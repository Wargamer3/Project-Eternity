using System.IO;
using System.Text;
using System.Text.Json.Nodes;
using System.Collections.Generic;
using SharpGLTF.Schema2;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The codes after the first "__" of a frame's name (SetFrameAttr) that the export does not keep on the materials. Code S (program_option)
    /// sends the frame through Vu_prog0f's culling outputs, so its back faces are not drawn: most walls of the maps carry it, and the Shipwreck's
    /// sea road (d03o15) is a box the anglerfish swims through, seen from inside. Billboards keep both faces. Every material the export writes is two-sided, so a map part
    /// loads with each S frame's materials copied single-sided (the textures shared), the frames without the code keeping the originals.
    /// Characters keep the code too (their loads' SetAttr masks leave program_option): the forest vines (d02o02_m) and e208ex2 carry it.
    /// </summary>
    public static class MapFrameCodes
    {
        public const char BackFaceCullingCode = 's';
        public const char AlphaCode = 'a';

        /// <summary>
        /// A billboard (B) is turned to the view, so the game never culls it (ModelBillboards).
        /// </summary>
        public const char BillboardCode = 'b';

        private const string CodeSeparator = "__";

        /// <summary>
        /// What Dark Cloud 2's names have before their codes, each code followed by its digit (s1); Vu1's prog0 culls the same way there.
        /// </summary>
        public const string GridCodeSeparator = "--";
        private const string NearerCode = "zp1";

        /// <summary>
        /// The points' colours are added to the light (prog0's VC ADD) instead of tinting it.
        /// </summary>
        private const string AddedColorCode = "vc1";
        private const string AddedMaterialSuffix = "@add-unlit";
        private const string ColorAttributeName = "COLOR_0";
        private const string SourceFlagsName = "rsm";
        private const string RenderModeName = "renderMode";
        private const string SelfIlluminationName = "selfIllumination";
        private const int AdditiveRenderMode = 2;

        /// <summary>
        /// How far a frame drawn nearer (ZP1) stands off what it lies on, in the game's units.
        /// </summary>
        private const float NearerLift = 0.12f;
        private const string CulledMaterialSuffix = "@culled";

        /// <summary>
        /// The game blends every polygon by its points' alpha; the export says so only for a picture with alpha, so a frame faded by its points
        /// alone (the shadows of the Pump Room's pipes) needs its own blended material.
        /// </summary>
        private const string FadedMaterialSuffix = "@faded";
        private const string BlendAlphaMode = "BLEND";
        private const string ColorWithAlphaType = "VEC4";
        private const int ByteComponentType = 5121;
        private const int ColorAlphaOffset = 3;
        private const uint GlbMagic = 0x46546C67;
        private const uint GlbVersion = 2;
        private const uint JsonChunkType = 0x4E4F534A;
        private const int GlbHeaderSize = 12;
        private const int ChunkHeaderSize = 8;

        /// <summary>
        /// Whether the frame's name has the code: A takes the two characters after it (its blend or alpha reference) and B the one after it
        /// (its billboard axis), as SetFrameAttr reads them; the case does not matter.
        /// </summary>
        public static bool HasCode(string FrameName, char Code)
        {
            return HasCode(FrameName, Code, CodeSeparator);
        }

        public static bool HasCode(string FrameName, char Code, string Separator)
        {
            if (FrameName == null)
            {
                return false;
            }

            int Start = FrameName.IndexOf(Separator);
            if (Start < 0)
            {
                return false;
            }

            char WantedCode = char.ToLowerInvariant(Code);
            for (int C = Start + Separator.Length; C < FrameName.Length; ++C)
            {
                char ActiveCode = char.ToLowerInvariant(FrameName[C]);
                if (ActiveCode == WantedCode)
                {
                    return true;
                }

                if (ActiveCode == AlphaCode)
                {
                    C += 2;
                }
                else if (ActiveCode == BillboardCode)
                {
                    C += 1;
                }
            }

            return false;
        }

        /// <summary>
        /// The map part's model, its S frames drawing only their front faces.
        /// </summary>
        public static ModelRoot Load(string ModelPath)
        {
            return Load(ModelPath, CodeSeparator);
        }

        public static ModelRoot Load(string ModelPath, string Separator)
        {
            return Load(ModelPath, Separator, new List<GridPieceMaterial>());
        }

        /// <summary>
        /// ListPainted: the frames whose materials take a colour of the map's script, which get copies of their own.
        /// </summary>
        public static ModelRoot Load(string ModelPath, string Separator, List<GridPieceMaterial> ListPainted)
        {
            byte[] ArrayFile = File.ReadAllBytes(ModelPath);
            if (ArrayFile.Length < GlbHeaderSize + ChunkHeaderSize || ReadUInt(ArrayFile, 0) != GlbMagic || ReadUInt(ArrayFile, GlbHeaderSize + 4) != JsonChunkType)
            {
                return ModelRoot.Load(ModelPath);
            }

            int JsonLength = (int)ReadUInt(ArrayFile, GlbHeaderSize);
            int JsonStart = GlbHeaderSize + ChunkHeaderSize;
            JsonObject Document = JsonNode.Parse(Encoding.UTF8.GetString(ArrayFile, JsonStart, JsonLength)) as JsonObject;
            if (Document == null)
            {
                return ModelRoot.Load(ModelPath);
            }

            bool IsPainted = SplitPaintedMaterials(Document, Separator, ListPainted);
            bool IsChanged = CullBackFaces(Document, Separator) || IsPainted;
            if (Separator == GridCodeSeparator)
            {
                if (LiftNearerMeshes(Document, ArrayFile, JsonStart + JsonLength + ChunkHeaderSize))
                {
                    IsChanged = true;
                }

                if (BlendFadedMeshes(Document, ArrayFile, JsonStart + JsonLength + ChunkHeaderSize))
                {
                    IsChanged = true;
                }

                if (AddPointColors(Document))
                {
                    IsChanged = true;
                }
            }

            if (!IsChanged)
            {
                return ModelRoot.Load(ModelPath);
            }

            byte[] ArrayJson = Encoding.UTF8.GetBytes(Document.ToJsonString());
            int PaddedJsonLength = (ArrayJson.Length + 3) & ~3;
            int RestStart = JsonStart + JsonLength;
            int RestLength = ArrayFile.Length - RestStart;

            using (MemoryStream Glb = new MemoryStream())
            {
                using (BinaryWriter Writer = new BinaryWriter(Glb, Encoding.UTF8, true))
                {
                    Writer.Write(GlbMagic);
                    Writer.Write(GlbVersion);
                    Writer.Write((uint)(GlbHeaderSize + ChunkHeaderSize + PaddedJsonLength + RestLength));
                    Writer.Write((uint)PaddedJsonLength);
                    Writer.Write(JsonChunkType);
                    Writer.Write(ArrayJson);
                    for (int P = ArrayJson.Length; P < PaddedJsonLength; ++P)
                    {
                        Writer.Write((byte)' ');
                    }

                    Writer.Write(ArrayFile, RestStart, RestLength);
                }

                Glb.Position = 0;
                return ModelRoot.ReadGLB(Glb);
            }
        }

        /// <summary>
        /// Gives each painted frame's primitives copies of their materials, named after the frame and the materials' numbers. The export draws a
        /// frame's materials of one picture together, so the frame can have fewer of them than the script counts: the last stands for the rest.
        /// </summary>
        private static bool SplitPaintedMaterials(JsonObject Document, string Separator, List<GridPieceMaterial> ListPainted)
        {
            JsonArray ArrayNode = Document["nodes"] as JsonArray;
            JsonArray ArrayMaterial = Document["materials"] as JsonArray;
            if (ArrayNode == null || ArrayMaterial == null)
            {
                return false;
            }

            bool IsSplit = false;
            foreach (JsonNode ActiveNode in ArrayNode)
            {
                if (ActiveNode["mesh"] == null || ActiveNode["name"] == null)
                {
                    continue;
                }

                string FrameName = ActiveNode["name"].GetValue<string>();
                int CodeStart = FrameName.IndexOf(Separator, System.StringComparison.Ordinal);
                if (CodeStart >= 0)
                {
                    FrameName = FrameName.Substring(0, CodeStart);
                }

                JsonArray ArrayPrimitive = Document["meshes"][ActiveNode["mesh"].GetValue<int>()]["primitives"].AsArray();
                foreach (GridPieceMaterial ActivePainted in ListPainted)
                {
                    if (ActivePainted.FrameName != FrameName)
                    {
                        continue;
                    }

                    JsonNode PaintedPrimitive = ArrayPrimitive[System.Math.Min(ActivePainted.MaterialNumber, ArrayPrimitive.Count - 1)];
                    JsonNode PaintedMaterial = JsonNode.Parse(ArrayMaterial[PaintedPrimitive["material"].GetValue<int>()].ToJsonString());
                    PaintedMaterial["name"] = PaintedMaterial["name"].GetValue<string>() + GridPieceMaterial.GetNameEnd(FrameName, ActivePainted.MaterialNumber);
                    PaintedPrimitive["material"] = ArrayMaterial.Count;
                    ArrayMaterial.Add(PaintedMaterial);
                    IsSplit = true;
                }
            }

            return IsSplit;
        }

        /// <summary>
        /// Points each primitive of an S frame at a single-sided copy of its two-sided material. False when the model has nothing to change.
        /// A mesh another frame without the code also uses is left two-sided.
        /// </summary>
        public static bool CullBackFaces(JsonObject Document, string Separator)
        {
            JsonArray ArrayNode = Document["nodes"] as JsonArray;
            JsonArray ArrayMesh = Document["meshes"] as JsonArray;
            JsonArray ArrayMaterial = Document["materials"] as JsonArray;
            if (ArrayNode == null || ArrayMesh == null || ArrayMaterial == null)
            {
                return false;
            }

            HashSet<int> SetCulledMesh = new HashSet<int>();
            HashSet<int> SetTwoSidedMesh = new HashSet<int>();
            foreach (JsonNode ActiveNode in ArrayNode)
            {
                JsonObject Node = ActiveNode as JsonObject;
                if (Node == null || Node["mesh"] == null)
                {
                    continue;
                }

                string NodeName = Node["name"] == null ? string.Empty : Node["name"].GetValue<string>();
                if (HasCode(NodeName, BackFaceCullingCode, Separator) && !HasCode(NodeName, BillboardCode, Separator))
                {
                    SetCulledMesh.Add(Node["mesh"].GetValue<int>());
                }
                else
                {
                    SetTwoSidedMesh.Add(Node["mesh"].GetValue<int>());
                }
            }

            Dictionary<int, int> DicCulledMaterial = new Dictionary<int, int>();
            foreach (int MeshIndex in SetCulledMesh)
            {
                JsonArray ArrayPrimitive = ArrayMesh[MeshIndex]["primitives"] as JsonArray;
                if (SetTwoSidedMesh.Contains(MeshIndex) || ArrayPrimitive == null)
                {
                    continue;
                }

                foreach (JsonNode ActivePrimitive in ArrayPrimitive)
                {
                    if (ActivePrimitive["material"] == null)
                    {
                        continue;
                    }

                    int MaterialIndex = ActivePrimitive["material"].GetValue<int>();
                    JsonObject Material = ArrayMaterial[MaterialIndex] as JsonObject;
                    if (Material == null || Material["doubleSided"] == null || !Material["doubleSided"].GetValue<bool>())
                    {
                        continue;
                    }

                    int CulledIndex;
                    if (!DicCulledMaterial.TryGetValue(MaterialIndex, out CulledIndex))
                    {
                        JsonObject CulledMaterial = JsonNode.Parse(Material.ToJsonString()) as JsonObject;
                        CulledMaterial["doubleSided"] = false;
                        string MaterialName = Material["name"] == null ? string.Empty : Material["name"].GetValue<string>();
                        CulledMaterial["name"] = MaterialName + CulledMaterialSuffix;
                        CulledIndex = ArrayMaterial.Count;
                        ArrayMaterial.Add(CulledMaterial);
                        DicCulledMaterial.Add(MaterialIndex, CulledIndex);
                    }

                    ActivePrimitive["material"] = CulledIndex;
                }
            }

            return DicCulledMaterial.Count > 0;
        }

        /// <summary>
        /// Code VC1: each of the frame's faces is drawn in the light without its points' colours, then a second time in these colours alone, added to
        /// the first. False when the model has no such frame.
        /// </summary>
        private static bool AddPointColors(JsonObject Document)
        {
            JsonArray ArrayNode = Document["nodes"] as JsonArray;
            JsonArray ArrayMaterial = Document["materials"] as JsonArray;
            if (ArrayNode == null || ArrayMaterial == null)
            {
                return false;
            }

            HashSet<int> SetAddedMesh = new HashSet<int>();
            Dictionary<int, int> DicAddedMaterial = new Dictionary<int, int>();
            foreach (JsonNode ActiveNode in ArrayNode)
            {
                if (ActiveNode["mesh"] == null || ActiveNode["name"] == null)
                {
                    continue;
                }

                string NodeName = ActiveNode["name"].GetValue<string>().ToLowerInvariant();
                int CodeStart = NodeName.IndexOf(GridCodeSeparator, System.StringComparison.Ordinal);
                if (CodeStart < 0 || NodeName.IndexOf(AddedColorCode, CodeStart, System.StringComparison.Ordinal) < 0
                    || !SetAddedMesh.Add(ActiveNode["mesh"].GetValue<int>()))
                {
                    continue;
                }

                JsonArray ArrayPrimitive = Document["meshes"][ActiveNode["mesh"].GetValue<int>()]["primitives"].AsArray();
                int PrimitiveCount = ArrayPrimitive.Count;
                for (int P = 0; P < PrimitiveCount; ++P)
                {
                    JsonObject LitAttributes = ArrayPrimitive[P]["attributes"].AsObject();
                    int MaterialIndex = ArrayPrimitive[P]["material"].GetValue<int>();
                    JsonObject Material = ArrayMaterial[MaterialIndex].AsObject();
                    if (LitAttributes[ColorAttributeName] == null || IsDrawnWithoutLight(Material))
                    {
                        continue;
                    }

                    int AddedIndex;
                    if (!DicAddedMaterial.TryGetValue(MaterialIndex, out AddedIndex))
                    {
                        AddedIndex = ArrayMaterial.Count;
                        ArrayMaterial.Add(CreateAddedMaterial(Material));
                        DicAddedMaterial.Add(MaterialIndex, AddedIndex);
                    }

                    JsonNode AddedPrimitive = JsonNode.Parse(ArrayPrimitive[P].ToJsonString());
                    AddedPrimitive["material"] = AddedIndex;
                    ArrayPrimitive.Add(AddedPrimitive);
                    LitAttributes.Remove(ColorAttributeName);
                }
            }

            return DicAddedMaterial.Count > 0;
        }

        private static bool IsDrawnWithoutLight(JsonObject Material)
        {
            JsonObject SourceFlags = GetSourceFlags(Material);
            return SourceFlags != null && (SourceFlags[RenderModeName] != null || SourceFlags[SelfIlluminationName] != null);
        }

        private static JsonObject GetSourceFlags(JsonObject Material)
        {
            JsonNode Extras = Material["extras"];
            if (Extras == null || Extras[SourceFlagsName] == null)
            {
                return null;
            }

            return Extras[SourceFlagsName].AsObject();
        }

        private static JsonObject CreateAddedMaterial(JsonObject Material)
        {
            JsonObject AddedMaterial = JsonNode.Parse(Material.ToJsonString()).AsObject();
            AddedMaterial["name"] = Material["name"].GetValue<string>() + AddedMaterialSuffix;
            AddedMaterial["alphaMode"] = BlendAlphaMode;
            AddedMaterial.Remove("alphaCutoff");
            JsonObject SourceFlags = new JsonObject();
            SourceFlags[RenderModeName] = AdditiveRenderMode;
            SourceFlags[SelfIlluminationName] = 1f;
            JsonObject Extras = new JsonObject();
            Extras[SourceFlagsName] = SourceFlags;
            AddedMaterial["extras"] = Extras;
            return AddedMaterial;
        }

        /// <summary>
        /// Code ZP1 (depth_bias) draws a frame a little nearer than it is, so that what lies flat on a floor or a wall is seen whole. Its points
        /// are moved off that floor or wall instead, along their normals. False when the model has no such frame.
        /// </summary>
        private static bool LiftNearerMeshes(JsonObject Document, byte[] ArrayFile, int BinaryStart)
        {
            JsonArray ArrayNode = Document["nodes"] as JsonArray;
            if (ArrayNode == null)
            {
                return false;
            }

            HashSet<int> SetLiftedAccessor = new HashSet<int>();
            foreach (JsonNode ActiveNode in ArrayNode)
            {
                if (ActiveNode["mesh"] == null || ActiveNode["name"] == null)
                {
                    continue;
                }

                string NodeName = ActiveNode["name"].GetValue<string>().ToLowerInvariant();
                int CodeStart = NodeName.IndexOf(GridCodeSeparator, System.StringComparison.Ordinal);
                if (CodeStart < 0 || NodeName.IndexOf(NearerCode, CodeStart, System.StringComparison.Ordinal) < 0)
                {
                    continue;
                }

                foreach (JsonNode ActivePrimitive in Document["meshes"][ActiveNode["mesh"].GetValue<int>()]["primitives"].AsArray())
                {
                    JsonNode Attributes = ActivePrimitive["attributes"];
                    int PositionAccessor = Attributes["POSITION"].GetValue<int>();
                    if (Attributes["NORMAL"] != null && SetLiftedAccessor.Add(PositionAccessor))
                    {
                        LiftPoints(Document, ArrayFile, BinaryStart, PositionAccessor, Attributes["NORMAL"].GetValue<int>());
                    }
                }
            }

            return SetLiftedAccessor.Count > 0;
        }

        private static void LiftPoints(JsonObject Document, byte[] ArrayFile, int BinaryStart, int PositionAccessor, int NormalAccessor)
        {
            int PositionStride;
            int NormalStride;
            int PositionStart = BinaryStart + GetAccessorStart(Document, PositionAccessor, out PositionStride);
            int NormalStart = BinaryStart + GetAccessorStart(Document, NormalAccessor, out NormalStride);
            JsonNode Position = Document["accessors"][PositionAccessor];
            int PointCount = Position["count"].GetValue<int>();
            for (int P = 0; P < PointCount; ++P)
            {
                for (int A = 0; A < 3; ++A)
                {
                    int ValueStart = PositionStart + P * PositionStride + A * sizeof(float);
                    float Value = System.BitConverter.ToSingle(ArrayFile, ValueStart);
                    float Normal = System.BitConverter.ToSingle(ArrayFile, NormalStart + P * NormalStride + A * sizeof(float));
                    System.BitConverter.GetBytes(Value + Normal * NearerLift).CopyTo(ArrayFile, ValueStart);
                }
            }

            LiftBounds(Position["min"].AsArray(), -NearerLift);
            LiftBounds(Position["max"].AsArray(), NearerLift);
        }

        /// <summary>
        /// Points each opaque primitive with a see-through point at a blended copy of its material. False when the model has none.
        /// </summary>
        private static bool BlendFadedMeshes(JsonObject Document, byte[] ArrayFile, int BinaryStart)
        {
            JsonArray ArrayMesh = Document["meshes"] as JsonArray;
            JsonArray ArrayMaterial = Document["materials"] as JsonArray;
            if (ArrayMesh == null || ArrayMaterial == null)
            {
                return false;
            }

            Dictionary<int, int> DicFadedMaterial = new Dictionary<int, int>();
            foreach (JsonNode ActiveMesh in ArrayMesh)
            {
                foreach (JsonNode ActivePrimitive in ActiveMesh["primitives"].AsArray())
                {
                    if (ActivePrimitive["material"] == null || ActivePrimitive["attributes"]["COLOR_0"] == null)
                    {
                        continue;
                    }

                    int MaterialIndex = ActivePrimitive["material"].GetValue<int>();
                    JsonNode Material = ArrayMaterial[MaterialIndex];
                    if (Material["alphaMode"] != null || !HasFadedPoint(Document, ArrayFile, BinaryStart, ActivePrimitive["attributes"]["COLOR_0"].GetValue<int>()))
                    {
                        continue;
                    }

                    int FadedIndex;
                    if (!DicFadedMaterial.TryGetValue(MaterialIndex, out FadedIndex))
                    {
                        JsonNode FadedMaterial = JsonNode.Parse(Material.ToJsonString());
                        FadedMaterial["alphaMode"] = BlendAlphaMode;
                        string MaterialName = string.Empty;
                        if (Material["name"] != null)
                        {
                            MaterialName = Material["name"].GetValue<string>();
                        }

                        FadedMaterial["name"] = MaterialName + FadedMaterialSuffix;
                        FadedIndex = ArrayMaterial.Count;
                        ArrayMaterial.Add(FadedMaterial);
                        DicFadedMaterial.Add(MaterialIndex, FadedIndex);
                    }

                    ActivePrimitive["material"] = FadedIndex;
                }
            }

            return DicFadedMaterial.Count > 0;
        }

        private static bool HasFadedPoint(JsonObject Document, byte[] ArrayFile, int BinaryStart, int ColorAccessor)
        {
            JsonNode Accessor = Document["accessors"][ColorAccessor];
            if (Accessor["type"].GetValue<string>() != ColorWithAlphaType || Accessor["componentType"].GetValue<int>() != ByteComponentType)
            {
                return false;
            }

            JsonNode View = Document["bufferViews"][Accessor["bufferView"].GetValue<int>()];
            int Stride = ColorAlphaOffset + 1;
            if (View["byteStride"] != null)
            {
                Stride = View["byteStride"].GetValue<int>();
            }

            int AlphaStart = BinaryStart + GetOffset(View) + GetOffset(Accessor) + ColorAlphaOffset;
            int PointCount = Accessor["count"].GetValue<int>();
            for (int P = 0; P < PointCount; ++P)
            {
                if (ArrayFile[AlphaStart + P * Stride] != byte.MaxValue)
                {
                    return true;
                }
            }

            return false;
        }

        private static void LiftBounds(JsonArray ArrayBound, float Lift)
        {
            for (int A = 0; A < ArrayBound.Count; ++A)
            {
                ArrayBound[A] = JsonValue.Create(ArrayBound[A].GetValue<float>() + Lift);
            }
        }

        private static int GetAccessorStart(JsonObject Document, int AccessorIndex, out int Stride)
        {
            JsonNode Accessor = Document["accessors"][AccessorIndex];
            JsonNode View = Document["bufferViews"][Accessor["bufferView"].GetValue<int>()];
            Stride = sizeof(float) * 3;
            if (View["byteStride"] != null)
            {
                Stride = View["byteStride"].GetValue<int>();
            }

            return GetOffset(View) + GetOffset(Accessor);
        }

        private static int GetOffset(JsonNode Part)
        {
            if (Part["byteOffset"] == null)
            {
                return 0;
            }

            return Part["byteOffset"].GetValue<int>();
        }

        private static uint ReadUInt(byte[] ArrayData, int Offset)
        {
            return (uint)(ArrayData[Offset] | ArrayData[Offset + 1] << 8 | ArrayData[Offset + 2] << 16 | ArrayData[Offset + 3] << 24);
        }
    }
}
