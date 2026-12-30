using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json.Nodes;
using SharpGLTF.Schema2;
using SharpGLTF.Validation;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Reads the scenes and the meshes of a model without its images, which are nearly all of the weight of a .glb. The catalogs only look for shapes and markers in a model.
    // The game reads and checks the whole file when it loads the model to draw it.
    public static class ModelShapeReader
    {
        private const string BinaryExtension = ".glb";
        private const uint JsonChunk = 0x4E4F534A;
        private const uint BinaryChunk = 0x004E4942;
        private const int HeaderLength = 12;
        private const int ChunkHeaderLength = 8;
        // Chunks and accessors start at a multiple of this many bytes.
        private const int Alignment = 4;

        public static ModelRoot Read(string PathToModel)
        {
            return Read(PathToModel, false);
        }

        // The materials keep their name and how they are drawn, without their textures.
        public static ModelRoot ReadWithMaterials(string PathToModel)
        {
            return Read(PathToModel, true);
        }

        // Reads only the nodes of a model with their names, places and lights, for what looks for a marker in it. They stand at the start of a .glb, so the
        // rest of the file is not read.
        public static ModelRoot ReadNodes(string PathToModel)
        {
            if (!IsBinary(PathToModel))
            {
                return Read(PathToModel);
            }

            ReadSettings NodesOnly = new ReadSettings();
            NodesOnly.Validation = ValidationMode.Skip;
            using (BinaryReader BR = new BinaryReader(new FileStream(PathToModel, FileMode.Open, FileAccess.Read)))
            {
                uint Magic = BR.ReadUInt32();
                uint Version = BR.ReadUInt32();
                JsonObject Description = ReadDescription(BR);
                RemoveData(Description);
                using (MemoryStream NodeFile = WriteShapeFile(Magic, Version, Description, new MemoryStream()))
                {
                    return ModelRoot.ReadGLB(NodeFile, NodesOnly);
                }
            }
        }

        // The images of a .gltf are in files of their own.
        private static bool IsBinary(string PathToModel)
        {
            return string.Equals(Path.GetExtension(PathToModel), BinaryExtension, StringComparison.OrdinalIgnoreCase);
        }

        private static ModelRoot Read(string PathToModel, bool KeepsMaterials)
        {
            ReadSettings ShapeOnly = new ReadSettings();
            ShapeOnly.Validation = ValidationMode.Skip;
            if (!IsBinary(PathToModel))
            {
                return ModelRoot.Load(PathToModel, ShapeOnly);
            }

            using (MemoryStream ShapeFile = CreateShapeFile(PathToModel, KeepsMaterials))
            {
                return ModelRoot.ReadGLB(ShapeFile, ShapeOnly);
            }
        }

        // The same .glb in memory, without what only its look needs.
        private static MemoryStream CreateShapeFile(string PathToModel, bool KeepsMaterials)
        {
            using (BinaryReader BR = new BinaryReader(new FileStream(PathToModel, FileMode.Open, FileAccess.Read)))
            {
                uint Magic = BR.ReadUInt32();
                uint Version = BR.ReadUInt32();
                JsonObject Description = ReadDescription(BR);
                long DataStart = BR.BaseStream.Position + ChunkHeaderLength;

                List<int> ListImageView = GetImageViews(Description);
                RemoveLook(Description, KeepsMaterials);
                using (MemoryStream ShapeData = new MemoryStream())
                {
                    CopyShapeViews(BR, DataStart, Description, ListImageView, ShapeData);
                    return WriteShapeFile(Magic, Version, Description, ShapeData);
                }
            }
        }

        // Leaves the reader where the description ends.
        private static JsonObject ReadDescription(BinaryReader BR)
        {
            BR.BaseStream.Seek(HeaderLength, SeekOrigin.Begin);
            int DescriptionLength = BR.ReadInt32();
            BR.BaseStream.Seek(HeaderLength + ChunkHeaderLength, SeekOrigin.Begin);
            return JsonNode.Parse(BR.ReadBytes(DescriptionLength)).AsObject();
        }

        private static List<int> GetImageViews(JsonObject Description)
        {
            List<int> ListImageView = new List<int>();
            if (Description.ContainsKey("images"))
            {
                foreach (JsonNode Image in Description["images"].AsArray())
                {
                    if (Image.AsObject().ContainsKey("bufferView"))
                    {
                        ListImageView.Add(Image["bufferView"].GetValue<int>());
                    }
                }
            }

            return ListImageView;
        }

        // An animation can move a material, so it goes with them: the shapes are those of the model at rest.
        private static void RemoveLook(JsonObject Description, bool KeepsMaterials)
        {
            Description.Remove("images");
            Description.Remove("textures");
            Description.Remove("samplers");
            Description.Remove("animations");
            if (KeepsMaterials)
            {
                RemoveMaterialTextures(Description);
                return;
            }

            Description.Remove("materials");
            foreach (JsonNode Mesh in Description["meshes"].AsArray())
            {
                foreach (JsonNode Primitive in Mesh["primitives"].AsArray())
                {
                    Primitive.AsObject().Remove("material");
                }
            }
        }

        // Everything that is made of the numbers in the binary part of the file, and the nodes' links to it.
        private static void RemoveData(JsonObject Description)
        {
            Description.Remove("images");
            Description.Remove("textures");
            Description.Remove("samplers");
            Description.Remove("animations");
            Description.Remove("materials");
            Description.Remove("meshes");
            Description.Remove("skins");
            Description.Remove("accessors");
            Description.Remove("bufferViews");
            Description.Remove("buffers");
            foreach (JsonNode MarkerNode in Description["nodes"].AsArray())
            {
                JsonObject Marker = MarkerNode.AsObject();
                Marker.Remove("mesh");
                Marker.Remove("skin");
                Marker.Remove("weights");
            }
        }

        private static void RemoveMaterialTextures(JsonObject Description)
        {
            if (!Description.ContainsKey("materials"))
            {
                return;
            }

            foreach (JsonNode Material in Description["materials"].AsArray())
            {
                JsonObject MaterialObject = Material.AsObject();
                MaterialObject.Remove("pbrMetallicRoughness");
                MaterialObject.Remove("normalTexture");
                MaterialObject.Remove("occlusionTexture");
                MaterialObject.Remove("emissiveTexture");
                MaterialObject.Remove("extensions");
            }
        }

        // The meshes keep the number of their part of the data, so the part of an image stays in the list, without its content.
        private static void CopyShapeViews(BinaryReader BR, long DataStart, JsonObject Description, List<int> ListImageView, MemoryStream ShapeData)
        {
            JsonArray ArrayView = Description["bufferViews"].AsArray();
            for (int V = 0; V < ArrayView.Count; V++)
            {
                JsonObject View = ArrayView[V].AsObject();
                if (ListImageView.Contains(V))
                {
                    View["byteOffset"] = 0;
                    View["byteLength"] = Alignment;
                    continue;
                }

                int SourceOffset = 0;
                if (View.ContainsKey("byteOffset"))
                {
                    SourceOffset = View["byteOffset"].GetValue<int>();
                }

                BR.BaseStream.Seek(DataStart + SourceOffset, SeekOrigin.Begin);
                View["byteOffset"] = Convert.ToInt32(ShapeData.Length);
                ShapeData.Write(BR.ReadBytes(View["byteLength"].GetValue<int>()));
                Pad(ShapeData, 0);
            }

            Description["buffers"][0]["byteLength"] = Convert.ToInt32(ShapeData.Length);
        }

        private static MemoryStream WriteShapeFile(uint Magic, uint Version, JsonObject Description, MemoryStream ShapeData)
        {
            MemoryStream DescriptionData = new MemoryStream();
            DescriptionData.Write(Encoding.UTF8.GetBytes(Description.ToJsonString()));
            Pad(DescriptionData, 0x20);

            MemoryStream ShapeFile = new MemoryStream();
            BinaryWriter BW = new BinaryWriter(ShapeFile);
            BW.Write(Magic);
            BW.Write(Version);
            long FileLength = HeaderLength + ChunkHeaderLength + DescriptionData.Length;
            if (ShapeData.Length > 0)
            {
                FileLength += ChunkHeaderLength + ShapeData.Length;
            }

            BW.Write(Convert.ToUInt32(FileLength));
            BW.Write(Convert.ToUInt32(DescriptionData.Length));
            BW.Write(JsonChunk);
            BW.Write(DescriptionData.ToArray());
            // An empty chunk is not allowed.
            if (ShapeData.Length > 0)
            {
                BW.Write(Convert.ToUInt32(ShapeData.Length));
                BW.Write(BinaryChunk);
                BW.Write(ShapeData.ToArray());
            }

            BW.Flush();
            ShapeFile.Position = 0;
            return ShapeFile;
        }

        private static void Pad(MemoryStream PaddedData, byte Filler)
        {
            while (PaddedData.Length % Alignment != 0)
            {
                PaddedData.WriteByte(Filler);
            }
        }
    }
}
