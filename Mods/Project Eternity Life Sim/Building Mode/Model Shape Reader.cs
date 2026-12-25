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
            ReadSettings ShapeOnly = new ReadSettings();
            ShapeOnly.Validation = ValidationMode.Skip;
            // The images of a .gltf are in files of their own.
            if (!string.Equals(Path.GetExtension(PathToModel), BinaryExtension, StringComparison.OrdinalIgnoreCase))
            {
                return ModelRoot.Load(PathToModel, ShapeOnly);
            }

            using (MemoryStream ShapeFile = CreateShapeFile(PathToModel))
            {
                return ModelRoot.ReadGLB(ShapeFile, ShapeOnly);
            }
        }

        // The same .glb in memory, without what only its look needs.
        private static MemoryStream CreateShapeFile(string PathToModel)
        {
            using (BinaryReader BR = new BinaryReader(new FileStream(PathToModel, FileMode.Open, FileAccess.Read)))
            {
                uint Magic = BR.ReadUInt32();
                uint Version = BR.ReadUInt32();
                BR.BaseStream.Seek(HeaderLength, SeekOrigin.Begin);
                int DescriptionLength = BR.ReadInt32();
                BR.BaseStream.Seek(HeaderLength + ChunkHeaderLength, SeekOrigin.Begin);
                JsonObject Description = JsonNode.Parse(BR.ReadBytes(DescriptionLength)).AsObject();
                long DataStart = HeaderLength + ChunkHeaderLength + DescriptionLength + ChunkHeaderLength;

                List<int> ListImageView = GetImageViews(Description);
                RemoveLook(Description);
                using (MemoryStream ShapeData = new MemoryStream())
                {
                    CopyShapeViews(BR, DataStart, Description, ListImageView, ShapeData);
                    return WriteShapeFile(Magic, Version, Description, ShapeData);
                }
            }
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
        private static void RemoveLook(JsonObject Description)
        {
            Description.Remove("images");
            Description.Remove("textures");
            Description.Remove("samplers");
            Description.Remove("materials");
            Description.Remove("animations");
            foreach (JsonNode Mesh in Description["meshes"].AsArray())
            {
                foreach (JsonNode Primitive in Mesh["primitives"].AsArray())
                {
                    Primitive.AsObject().Remove("material");
                }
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
            BW.Write(Convert.ToUInt32(HeaderLength + ChunkHeaderLength + DescriptionData.Length + ChunkHeaderLength + ShapeData.Length));
            BW.Write(Convert.ToUInt32(DescriptionData.Length));
            BW.Write(JsonChunk);
            BW.Write(DescriptionData.ToArray());
            BW.Write(Convert.ToUInt32(ShapeData.Length));
            BW.Write(BinaryChunk);
            BW.Write(ShapeData.ToArray());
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
