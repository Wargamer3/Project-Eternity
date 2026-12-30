using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Microsoft.Xna.Framework;
using SharpGLTF.Schema2;

namespace ProjectEternity.Core.Graphics
{
    public sealed class GltfAuthoredLod
    {
        internal readonly int[] ArrayNodes;
        readonly float[] ArrayScreenHeights;
        readonly Vector3 Center;
        readonly Vector3 Size;

        public IReadOnlyList<int> Nodes { get { return ArrayNodes; } }
        // The share of the screen's height the group's largest side must cover for each level to show, from LOD0.
        public IReadOnlyList<float> ScreenHeights { get { return ArrayScreenHeights; } }

        GltfAuthoredLod(int[] ArrayNodes, float[] ArrayScreenHeights, Vector3 Center, Vector3 Size)
        {
            this.ArrayNodes = ArrayNodes;
            this.ArrayScreenHeights = ArrayScreenHeights;
            this.Center = Center;
            this.Size = Size;
        }

        public static void Read(string FilePath, ModelRoot Root, Scene Source, Dictionary<int, GltfAuthoredLod> DicDetails)
        {
            if (Source == null)
            {
                return;
            }

            foreach (string Extension in Root.ExtensionsUsed)
            {
                if (Extension == "MSFT_lod")
                {
                    using (JsonDocument Json = ReadDocument(FilePath))
                    {
                        if (Json.RootElement.TryGetProperty("nodes", out JsonElement Nodes))
                        {
                            foreach (Node Original in Node.Flatten(Source))
                            {
                                AddGroup(Root, Original, Nodes, DicDetails);
                            }
                        }
                    }
                    return;
                }
            }
        }

        static JsonDocument ReadDocument(string FilePath)
        {
            using (FileStream Stream = File.OpenRead(FilePath))
            {
                if (!string.Equals(Path.GetExtension(FilePath), ".glb", StringComparison.OrdinalIgnoreCase))
                {
                    return JsonDocument.Parse(Stream);
                }

                using (BinaryReader Reader = new BinaryReader(Stream))
                {
                    // ModelRoot has already validated the GLB header and its first JSON chunk.
                    Stream.Position = 12;
                    int Length = Reader.ReadInt32();
                    Reader.ReadUInt32();
                    return JsonDocument.Parse(Reader.ReadBytes(Length));
                }
            }
        }

        static void AddGroup(ModelRoot Root, Node Original, JsonElement Nodes, Dictionary<int, GltfAuthoredLod> DicDetails)
        {
            int Index = Original.LogicalIndex;
            if (Original.Mesh == null || Original.Skin != null || !IsRigid(Original.Mesh))
            {
                return;
            }

            JsonElement Entry = Nodes[Index];
            if (!Entry.TryGetProperty("extensions", out JsonElement Extensions) || !Extensions.TryGetProperty("MSFT_lod", out JsonElement Detail)
                || Detail.ValueKind != JsonValueKind.Object || !Detail.TryGetProperty("ids", out JsonElement Identifiers) || Identifiers.ValueKind != JsonValueKind.Array || Identifiers.GetArrayLength() == 0)
            {
                return;
            }

            int[] ArrayNodes = new int[Identifiers.GetArrayLength() + 1];
            ArrayNodes[0] = Index;
            for (int L = 1; L < ArrayNodes.Length; L++)
            {
                if (!Identifiers[L - 1].TryGetInt32(out int NodeIndex) || NodeIndex < 0 || NodeIndex >= Root.LogicalNodes.Count
                    || NodeIndex == Index || Root.LogicalNodes[NodeIndex].Mesh == null || Root.LogicalNodes[NodeIndex].Skin != null
                    || !IsRigid(Root.LogicalNodes[NodeIndex].Mesh))
                {
                    return;
                }
                ArrayNodes[L] = NodeIndex;
            }

            Vector3 Minimum = new Vector3(float.PositiveInfinity);
            Vector3 Maximum = new Vector3(float.NegativeInfinity);
            foreach (MeshPrimitive Primitive in Original.Mesh.Primitives)
            {
                Accessor Position = Primitive.GetVertexAccessor("POSITION");
                if (Position == null)
                {
                    continue;
                }

                foreach (System.Numerics.Vector3 Vertex in Position.AsVector3Array())
                {
                    Vector3 Point = new Vector3(Vertex.X, Vertex.Y, Vertex.Z);
                    Minimum = Vector3.Min(Minimum, Point);
                    Maximum = Vector3.Max(Maximum, Point);
                }
            }

            Vector3 Size = Maximum - Minimum;
            if (FloatingPoint.IsFinite(Size.LengthSquared()) && Size.LengthSquared() > 0f)
            {
                DicDetails.Add(Index, new GltfAuthoredLod(ArrayNodes, ReadHeights(Entry, ArrayNodes.Length), (Minimum + Maximum) * 0.5f, Size));
            }
        }

        static bool IsRigid(Mesh Geometry)
        {
            foreach (MeshPrimitive Primitive in Geometry.Primitives)
            {
                if (Primitive.MorphTargetsCount > 0)
                {
                    return false;
                }
            }
            return true;
        }

        static float[] ReadHeights(JsonElement Entry, int Count)
        {
            float[] ArrayHeights = new float[Count];
            if (Entry.TryGetProperty("extras", out JsonElement Extras) && Extras.ValueKind == JsonValueKind.Object
                && Extras.TryGetProperty("MSFT_screencoverage", out JsonElement ScreenCoverage)
                && ScreenCoverage.ValueKind == JsonValueKind.Array && ScreenCoverage.GetArrayLength() == Count)
            {
                bool Valid = true;
                for (int L = 0; L < Count; L++)
                {
                    JsonElement Threshold = ScreenCoverage[L];
                    if (Threshold.ValueKind != JsonValueKind.Number || !Threshold.TryGetSingle(out float Height) || !FloatingPoint.IsFinite(Height)
                        || Height < 0f || Height > 1f || (L > 0 && Height >= ArrayHeights[L - 1]))
                    {
                        Valid = false;
                        break;
                    }
                    ArrayHeights[L] = Height;
                }
                if (Valid)
                {
                    return ArrayHeights;
                }
            }

            // When the exporter does not provide screen hints, keep the smallest mesh visible.
            float DefaultHeight = 0.30f;
            for (int L = 0; L < Count - 1; L++)
            {
                ArrayHeights[L] = DefaultHeight;
                DefaultHeight *= 0.4f;
            }
            ArrayHeights[Count - 1] = 0f;
            return ArrayHeights;
        }

        public int Level(Matrix NodeWorld, Matrix View, Matrix Projection)
        {
            return Level(GetWorldSize(NodeWorld), GetWorldCenter(NodeWorld), View, Projection);
        }

        // The group's largest side once NodeWorld scales it.
        public float GetWorldSize(Matrix NodeWorld)
        {
            float Width = Vector3.TransformNormal(Vector3.UnitX * Size.X, NodeWorld).Length();
            float Height = Vector3.TransformNormal(Vector3.UnitY * Size.Y, NodeWorld).Length();
            float Depth = Vector3.TransformNormal(Vector3.UnitZ * Size.Z, NodeWorld).Length();
            return Math.Max(Width, Math.Max(Height, Depth));
        }

        // The group's centre placed by NodeWorld.
        public Vector3 GetWorldCenter(Matrix NodeWorld)
        {
            return Vector3.Transform(Center, NodeWorld);
        }

        // The level shown for a group whose largest side is WorldSize and whose centre lies at WorldCenter, or -1 when it is hidden. A
        // caller that draws a group placed the same way every frame keeps its size and centre and saves the matrix products.
        public int Level(float WorldSize, Vector3 WorldCenter, Matrix View, Matrix Projection)
        {
            float ScreenHeight = WorldSize * Math.Abs(Projection.M22) * 0.5f;
            if (Math.Abs(Projection.M34) > 0.5f)
            {
                Vector3 EyePosition = Vector3.Transform(WorldCenter, View);
                if (EyePosition.Z > -0.01f)
                {
                    return 0;
                }
                ScreenHeight /= -EyePosition.Z;
            }

            return LevelAtScreenHeight(ScreenHeight);
        }

        // The level shown for a group that fills this share of the screen's height, or -1 when it is hidden.
        public int LevelAtScreenHeight(float ScreenHeight)
        {
            for (int L = 0; L < ArrayScreenHeights.Length; L++)
            {
                if (ScreenHeight >= ArrayScreenHeights[L])
                {
                    return L;
                }
            }
            return -1;
        }
    }
}
