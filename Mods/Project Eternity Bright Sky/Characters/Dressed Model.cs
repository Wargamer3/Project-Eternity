using System.Collections.Generic;
using System.IO;
using System.Text.Json.Nodes;
using SharpGLTF.Schema2;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// SetupMainUnit's dressing of Max and Monica: an export of them in their starting clothes takes the head item, the shoes or the clothes of
    /// others. A piece's file has the skeleton and the meshes of that piece alone.
    /// </summary>
    public class DressedModel
    {
        /// <summary>
        /// The mesh LoadSkin takes from the shoes, and the frame of Max's hat and of Monica's ribbon.
        /// </summary>
        private const string FeetMeshName = "skin3";
        private static readonly string[] ArrayHeadFrame = { "hat", "ac" };

        private readonly GlbFile Target;
        private readonly GlbFile Source;

        /// <summary>
        /// The place each part of Source has in Target, by the name of its list.
        /// </summary>
        private readonly Dictionary<string, Dictionary<int, int>> DicPlaceByList;

        private DressedModel(GlbFile Target, GlbFile Source)
        {
            this.Target = Target;
            this.Source = Source;
            DicPlaceByList = new Dictionary<string, Dictionary<int, int>>();
        }

        /// <summary>
        /// The model of ModelPath with the pieces of ListPiece in place of its own.
        /// </summary>
        public static ModelRoot Load(string ModelPath, List<CostumePiece> ListPiece)
        {
            GlbFile Model = new GlbFile(ModelPath);
            foreach (CostumePiece ActivePiece in ListPiece)
            {
                foreach (int WornNode in GetWornNodes(Model, ActivePiece.Kind, ActivePiece.CharacterNumber))
                {
                    JsonObject Node = Model.GetList("nodes")[WornNode].AsObject();
                    Node.Remove("mesh");
                    Node.Remove("skin");
                }

                Wear(Model, new GlbFile(ActivePiece.FilePath), ActivePiece.Kind, ActivePiece.CharacterNumber);
            }

            MapFrameCodes.CullBackFaces(Model.Document, MapFrameCodes.CodeSeparator);
            MemoryStream Glb = new MemoryStream();
            Model.Save(Glb);
            Glb.Position = 0;
            return ModelRoot.ReadGLB(Glb);
        }

        /// <summary>
        /// Writes one piece of what the character of an export wears in a file of its own.
        /// </summary>
        public static void SavePiece(string ModelPath, CostumePiece Piece)
        {
            GlbFile Model = new GlbFile(ModelPath);
            GlbFile PieceFile = new GlbFile(Model);
            Wear(PieceFile, Model, Piece.Kind, Piece.CharacterNumber);
            Directory.CreateDirectory(Path.GetDirectoryName(Piece.FilePath));
            FileStream FS = new FileStream(Piece.FilePath, FileMode.Create, FileAccess.Write);
            PieceFile.Save(FS);
            FS.Close();
        }

        /// <summary>
        /// Gives Target the meshes of a kind that Source has.
        /// </summary>
        private static void Wear(GlbFile Target, GlbFile Source, CostumePiece.Kinds Kind, int CharacterNumber)
        {
            DressedModel Dressing = new DressedModel(Target, Source);
            foreach (int WornNode in GetWornNodes(Source, Kind, CharacterNumber))
            {
                Dressing.CopyNode(WornNode);
            }
        }

        /// <summary>
        /// The nodes whose meshes are of a kind: the head's are under its frame, the feet's is the mesh of the shoes, the others are the clothes'.
        /// </summary>
        private static List<int> GetWornNodes(GlbFile Model, CostumePiece.Kinds Kind, int CharacterNumber)
        {
            JsonArray ArrayNode = Model.GetList("nodes");
            HashSet<int> SetHeadNode = new HashSet<int>();
            AddChildren(ArrayNode, FindNode(ArrayNode, ArrayHeadFrame[CharacterNumber]), SetHeadNode);
            List<int> ListWornNode = new List<int>();
            for (int N = 0; N < ArrayNode.Count; ++N)
            {
                if (ArrayNode[N]["mesh"] == null)
                {
                    continue;
                }

                CostumePiece.Kinds NodeKind = CostumePiece.Kinds.Clothes;
                if (SetHeadNode.Contains(N))
                {
                    NodeKind = CostumePiece.Kinds.Head;
                }
                else if (GetName(Model.GetList("meshes")[ArrayNode[N]["mesh"].GetValue<int>()]) == FeetMeshName)
                {
                    NodeKind = CostumePiece.Kinds.Feet;
                }

                if (NodeKind == Kind)
                {
                    ListWornNode.Add(N);
                }
            }

            return ListWornNode;
        }

        private static void AddChildren(JsonArray ArrayNode, int ParentIndex, HashSet<int> SetChild)
        {
            if (ArrayNode[ParentIndex]["children"] == null)
            {
                return;
            }

            foreach (JsonNode ActiveChild in ArrayNode[ParentIndex]["children"].AsArray())
            {
                int ChildIndex = ActiveChild.GetValue<int>();
                SetChild.Add(ChildIndex);
                AddChildren(ArrayNode, ChildIndex, SetChild);
            }
        }

        private static string GetName(JsonNode Part)
        {
            if (Part["name"] == null)
            {
                return string.Empty;
            }

            return Part["name"].GetValue<string>();
        }

        private static int FindNode(JsonArray ArrayNode, string NodeName)
        {
            for (int N = 0; N < ArrayNode.Count; ++N)
            {
                if (GetName(ArrayNode[N]) == NodeName)
                {
                    return N;
                }
            }

            return -1;
        }

        private static int FindParent(JsonArray ArrayNode, int ChildIndex)
        {
            for (int N = 0; N < ArrayNode.Count; ++N)
            {
                if (ArrayNode[N]["children"] == null)
                {
                    continue;
                }

                foreach (JsonNode ActiveChild in ArrayNode[N]["children"].AsArray())
                {
                    if (ActiveChild.GetValue<int>() == ChildIndex)
                    {
                        return N;
                    }
                }
            }

            return -1;
        }

        /// <summary>
        /// A mesh of the skeleton goes on the node of the same name, one with weights on a node of its own at the top of the scene.
        /// </summary>
        private void CopyNode(int NodeIndex)
        {
            JsonNode SourceNode = Source.GetList("nodes")[NodeIndex];
            int TargetIndex;
            if (SourceNode["skin"] != null)
            {
                TargetIndex = Target.GetList("nodes").Count;
                Target.GetList("nodes").Add(new JsonObject());
                Target.GetList("scenes")[0]["nodes"].AsArray().Add(TargetIndex);
                Target.GetList("nodes")[TargetIndex]["skin"] = CopySkin(SourceNode["skin"].GetValue<int>());
            }
            else
            {
                TargetIndex = GetTargetNode(NodeIndex);
            }

            Target.GetList("nodes")[TargetIndex]["mesh"] = CopyMesh(SourceNode["mesh"].GetValue<int>());
        }

        /// <summary>
        /// The node of Target with the name of a node of Source, added under the same parent when the skeleton has none (a head item's frames).
        /// </summary>
        private int GetTargetNode(int NodeIndex)
        {
            JsonArray ArraySourceNode = Source.GetList("nodes");
            JsonArray ArrayTargetNode = Target.GetList("nodes");
            int TargetIndex = FindNode(ArrayTargetNode, GetName(ArraySourceNode[NodeIndex]));
            if (TargetIndex >= 0)
            {
                return TargetIndex;
            }

            JsonNode TargetParent = ArrayTargetNode[GetTargetNode(FindParent(ArraySourceNode, NodeIndex))];
            JsonObject NewNode = Copy(ArraySourceNode[NodeIndex]);
            NewNode.Remove("children");
            NewNode.Remove("mesh");
            TargetIndex = ArrayTargetNode.Count;
            ArrayTargetNode.Add(NewNode);
            if (TargetParent["children"] == null)
            {
                TargetParent["children"] = new JsonArray();
            }

            TargetParent["children"].AsArray().Add(TargetIndex);
            return TargetIndex;
        }

        private static JsonObject Copy(JsonNode Part)
        {
            return JsonNode.Parse(Part.ToJsonString()).AsObject();
        }

        /// <summary>
        /// The place in Target of a part of Source copied before, or -1.
        /// </summary>
        private int FindPlace(string ListName, int SourceIndex)
        {
            Dictionary<int, int> DicPlace;
            int Place;
            if (DicPlaceByList.TryGetValue(ListName, out DicPlace) && DicPlace.TryGetValue(SourceIndex, out Place))
            {
                return Place;
            }

            return -1;
        }

        private int Add(string ListName, int SourceIndex, JsonObject Part)
        {
            Dictionary<int, int> DicPlace;
            if (!DicPlaceByList.TryGetValue(ListName, out DicPlace))
            {
                DicPlace = new Dictionary<int, int>();
                DicPlaceByList.Add(ListName, DicPlace);
            }

            int Place = Target.GetList(ListName).Count;
            Target.GetList(ListName).Add(Part);
            DicPlace.Add(SourceIndex, Place);
            return Place;
        }

        private int CopySkin(int SkinIndex)
        {
            int Place = FindPlace("skins", SkinIndex);
            if (Place >= 0)
            {
                return Place;
            }

            JsonObject Skin = Copy(Source.GetList("skins")[SkinIndex]);
            JsonArray ArrayJoint = Skin["joints"].AsArray();
            for (int J = 0; J < ArrayJoint.Count; ++J)
            {
                ArrayJoint[J] = GetTargetNode(ArrayJoint[J].GetValue<int>());
            }

            if (Skin["skeleton"] != null)
            {
                Skin["skeleton"] = GetTargetNode(Skin["skeleton"].GetValue<int>());
            }

            CopyReference(Skin, "inverseBindMatrices");
            return Add("skins", SkinIndex, Skin);
        }

        private int CopyMesh(int MeshIndex)
        {
            int Place = FindPlace("meshes", MeshIndex);
            if (Place >= 0)
            {
                return Place;
            }

            JsonObject Mesh = Copy(Source.GetList("meshes")[MeshIndex]);
            foreach (JsonNode ActivePrimitive in Mesh["primitives"].AsArray())
            {
                JsonObject ActiveAttributes = ActivePrimitive["attributes"].AsObject();
                List<string> ListAttributeName = new List<string>();
                foreach (KeyValuePair<string, JsonNode> ActiveAttribute in ActiveAttributes)
                {
                    ListAttributeName.Add(ActiveAttribute.Key);
                }

                foreach (string AttributeName in ListAttributeName)
                {
                    CopyReference(ActiveAttributes, AttributeName);
                }

                CopyReference(ActivePrimitive.AsObject(), "indices");
                if (ActivePrimitive["material"] != null)
                {
                    ActivePrimitive["material"] = CopyMaterial(ActivePrimitive["material"].GetValue<int>());
                }
            }

            return Add("meshes", MeshIndex, Mesh);
        }

        /// <summary>
        /// Copies the accessor a part names.
        /// </summary>
        private void CopyReference(JsonObject Part, string ReferenceName)
        {
            if (Part[ReferenceName] != null)
            {
                Part[ReferenceName] = CopyAccessor(Part[ReferenceName].GetValue<int>());
            }
        }

        private int CopyAccessor(int AccessorIndex)
        {
            int Place = FindPlace("accessors", AccessorIndex);
            if (Place >= 0)
            {
                return Place;
            }

            JsonObject Accessor = Copy(Source.GetList("accessors")[AccessorIndex]);
            Accessor["bufferView"] = CopyView(Accessor["bufferView"].GetValue<int>());
            return Add("accessors", AccessorIndex, Accessor);
        }

        private int CopyView(int ViewIndex)
        {
            int Place = FindPlace("bufferViews", ViewIndex);
            if (Place >= 0)
            {
                return Place;
            }

            JsonObject View = Copy(Source.GetList("bufferViews")[ViewIndex]);
            int Start = 0;
            if (View["byteOffset"] != null)
            {
                Start = View["byteOffset"].GetValue<int>();
            }

            View["byteOffset"] = Target.AddData(Source.GetData(Start, View["byteLength"].GetValue<int>()));
            return Add("bufferViews", ViewIndex, View);
        }

        private int CopyMaterial(int MaterialIndex)
        {
            int Place = FindPlace("materials", MaterialIndex);
            if (Place >= 0)
            {
                return Place;
            }

            JsonObject Material = Copy(Source.GetList("materials")[MaterialIndex]);
            JsonNode Surface = Material["pbrMetallicRoughness"];
            if (Surface != null && Surface["baseColorTexture"] != null)
            {
                Surface["baseColorTexture"]["index"] = CopyTexture(Surface["baseColorTexture"]["index"].GetValue<int>());
            }

            return Add("materials", MaterialIndex, Material);
        }

        private int CopyTexture(int TextureIndex)
        {
            int Place = FindPlace("textures", TextureIndex);
            if (Place >= 0)
            {
                return Place;
            }

            JsonObject Texture = Copy(Source.GetList("textures")[TextureIndex]);
            int ImageIndex = Texture["source"].GetValue<int>();
            JsonObject Image = Copy(Source.GetList("images")[ImageIndex]);
            Image["bufferView"] = CopyView(Image["bufferView"].GetValue<int>());
            Texture["source"] = Add("images", ImageIndex, Image);
            if (Texture["sampler"] != null)
            {
                int SamplerIndex = Texture["sampler"].GetValue<int>();
                Texture["sampler"] = Add("samplers", SamplerIndex, Copy(Source.GetList("samplers")[SamplerIndex]));
            }

            return Add("textures", TextureIndex, Texture);
        }
    }
}
