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
        /// A billboard (B) is turned to the view, so the game never culls it; the engine turns it its own way, so it is left two-sided.
        /// </summary>
        public const char BillboardCode = 'b';

        private const string CodeSeparator = "__";
        private const string CulledMaterialSuffix = "@culled";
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
            if (FrameName == null)
            {
                return false;
            }

            int Start = FrameName.IndexOf(CodeSeparator);
            if (Start < 0)
            {
                return false;
            }

            char WantedCode = char.ToLowerInvariant(Code);
            for (int C = Start + CodeSeparator.Length; C < FrameName.Length; ++C)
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
            byte[] ArrayFile = File.ReadAllBytes(ModelPath);
            if (ArrayFile.Length < GlbHeaderSize + ChunkHeaderSize || ReadUInt(ArrayFile, 0) != GlbMagic || ReadUInt(ArrayFile, GlbHeaderSize + 4) != JsonChunkType)
            {
                return ModelRoot.Load(ModelPath);
            }

            int JsonLength = (int)ReadUInt(ArrayFile, GlbHeaderSize);
            int JsonStart = GlbHeaderSize + ChunkHeaderSize;
            JsonObject Document = JsonNode.Parse(Encoding.UTF8.GetString(ArrayFile, JsonStart, JsonLength)) as JsonObject;
            if (Document == null || !CullBackFaces(Document))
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
        /// Points each primitive of an S frame at a single-sided copy of its two-sided material. False when the model has nothing to change.
        /// A mesh another frame without the code also uses is left two-sided.
        /// </summary>
        public static bool CullBackFaces(JsonObject Document)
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
                if (HasCode(NodeName, BackFaceCullingCode) && !HasCode(NodeName, BillboardCode))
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

        private static uint ReadUInt(byte[] ArrayData, int Offset)
        {
            return (uint)(ArrayData[Offset] | ArrayData[Offset + 1] << 8 | ArrayData[Offset + 2] << 16 | ArrayData[Offset + 3] << 24);
        }
    }
}
