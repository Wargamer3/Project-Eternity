using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Graphics.PackedVector;
using SharpGLTF.Schema2;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// Makes a SceneryLightMap from the JSON of a PE_light_map extension. A vertex light map's samples are copied as stored into a buffer for each
    /// primitive the mesh kept. A texture light map's coefficient textures are made linear texel by texel with the piecewise-linear curve of console
    /// GPUs, into textures of half floats the drawer filters, as those GPUs filter after making the texels linear; each is made once.
    /// </summary>
    public sealed class SceneryLightMapReader
    {
        private const string VertexStorage = "vertices";
        private const int CoefficientCount = 3;
        private const int ColorByteCount = 4;
        private const int ByteValueCount = 256;
        private const int CurveUnitCount = 1024;
        private const float CurveMaximum = 1023f;

        /// <summary>
        /// The linear value of each byte of an sRGB texel, in 1024ths: slopes 1, 2, 4 and 8 from the bytes 0, 64, 96 and 192, plus the whole part
        /// of the result times its slope, so that 255 reaches 1023, which stands for 1.
        /// </summary>
        private static readonly float[] ArrayLinearValue;

        private readonly GraphicsDevice GraphicsDevice;
        private readonly SceneryModel LoadedModel;
        private readonly List<SceneryMaterialTexture> ListTextureByIndex;
        private readonly Dictionary<int, Texture2D> DicLinearTextureByIndex;

        static SceneryLightMapReader()
        {
            ArrayLinearValue = new float[ByteValueCount];
            for (int B = 0; B < ByteValueCount; B++)
            {
                int Slope = 1;
                int Offset = 0;
                if (B >= 64)
                {
                    Slope += 1;
                    Offset -= 64;
                }

                if (B >= 96)
                {
                    Slope += 2;
                    Offset -= 192;
                }

                if (B >= 192)
                {
                    Slope += 4;
                    Offset -= 768;
                }

                float LinearValue = B * Slope + Offset;
                LinearValue += MathF.Floor(LinearValue * Slope / CurveUnitCount);
                ArrayLinearValue[B] = LinearValue / CurveMaximum;
            }
        }

        public SceneryLightMapReader(GraphicsDevice GraphicsDevice, SceneryModel LoadedModel, List<SceneryMaterialTexture> ListTextureByIndex)
        {
            this.GraphicsDevice = GraphicsDevice;
            this.LoadedModel = LoadedModel;
            this.ListTextureByIndex = ListTextureByIndex;
            DicLinearTextureByIndex = new Dictionary<int, Texture2D>();
        }

        /// <summary>
        /// The light map of a node whose mesh kept the glTF primitives listed, in their order.
        /// </summary>
        public SceneryLightMap CreateLightMap(ModelRoot Root, JsonObject LightMapContent, List<int> ListKeptPrimitive)
        {
            Vector3[] ArrayCoefficientScale = new Vector3[CoefficientCount];
            JsonArray ArrayScaleNode = LightMapContent["scales"].AsArray();
            for (int C = 0; C < CoefficientCount; C++)
            {
                ArrayCoefficientScale[C] = ReadVector3(ArrayScaleNode[C].AsArray());
            }

            if (LightMapContent["storage"].GetValue<string>() == VertexStorage)
            {
                JsonArray ArraySampleNode = LightMapContent["samples"].AsArray();
                List<VertexBuffer> ListPrimitiveSamples = new List<VertexBuffer>();
                foreach (int KeptPrimitive in ListKeptPrimitive)
                {
                    Accessor SampleAccessor = Root.LogicalAccessors[ArraySampleNode[KeptPrimitive].GetValue<int>()];
                    ListPrimitiveSamples.Add(CreateSamples(SampleAccessor, SampleAccessor.Count / CoefficientCount));
                }

                return new SceneryLightMap(ArrayCoefficientScale, ListPrimitiveSamples);
            }

            JsonArray ArrayTextureNode = LightMapContent["textures"].AsArray();
            Texture2D[] ArrayCoefficientTexture = new Texture2D[CoefficientCount];
            for (int C = 0; C < CoefficientCount; C++)
            {
                ArrayCoefficientTexture[C] = GetLinearTexture(ArrayTextureNode[C].GetValue<int>());
            }

            JsonArray CoordinateScaleNode = LightMapContent["coordinateScale"].AsArray();
            JsonArray CoordinateBiasNode = LightMapContent["coordinateBias"].AsArray();
            Vector2 CoordinateScale = new Vector2(CoordinateScaleNode[0].GetValue<float>(), CoordinateScaleNode[1].GetValue<float>());
            Vector2 CoordinateBias = new Vector2(CoordinateBiasNode[0].GetValue<float>(), CoordinateBiasNode[1].GetValue<float>());
            return new SceneryLightMap(ArrayCoefficientScale, ArrayCoefficientTexture, LightMapContent["coordinateSet"].GetValue<int>(), CoordinateScale, CoordinateBias);
        }

        /// <summary>
        /// A vertex light map stored as "scales" and "samples", for vertices taking the samples in their order: a vertex past the last sample
        /// takes none, and samples past the last vertex go unused.
        /// </summary>
        public SceneryLightMap CreateVertexLightMap(ModelRoot Root, JsonObject LightMapContent, int VertexCount)
        {
            Vector3[] ArrayCoefficientScale = new Vector3[CoefficientCount];
            JsonArray ArrayScaleNode = LightMapContent["scales"].AsArray();
            for (int C = 0; C < CoefficientCount; C++)
            {
                ArrayCoefficientScale[C] = ReadVector3(ArrayScaleNode[C].AsArray());
            }

            List<VertexBuffer> ListSamples = new List<VertexBuffer>();
            ListSamples.Add(CreateSamples(Root.LogicalAccessors[LightMapContent["samples"].GetValue<int>()], VertexCount));
            return new SceneryLightMap(ArrayCoefficientScale, ListSamples);
        }

        public static Vector3 ReadVector3(JsonArray ArrayLane)
        {
            return new Vector3(ArrayLane[0].GetValue<float>(), ArrayLane[1].GetValue<float>(), ArrayLane[2].GetValue<float>());
        }

        /// <summary>
        /// The samples of a primitive's vertices: three RGBA colours per vertex, in the order of its vertices; a vertex past the last sample takes zero.
        /// </summary>
        private VertexBuffer CreateSamples(Accessor SampleAccessor, int VertexCount)
        {
            ArraySegment<byte> ViewContent = SampleAccessor.SourceBufferView.Content;
            int ColorStride = SampleAccessor.SourceBufferView.ByteStride;
            if (ColorStride == 0)
            {
                ColorStride = ColorByteCount;
            }

            SceneryLightMapVertex[] ArraySample = new SceneryLightMapVertex[VertexCount];
            int SampleCount = Math.Min(VertexCount, SampleAccessor.Count / CoefficientCount);
            int FirstByte = ViewContent.Offset + SampleAccessor.ByteOffset;
            for (int V = 0; V < SampleCount; V++)
            {
                int VertexStart = FirstByte + V * CoefficientCount * ColorStride;
                ArraySample[V].FirstCoefficient = ReadColor(ViewContent.Array, VertexStart);
                ArraySample[V].SecondCoefficient = ReadColor(ViewContent.Array, VertexStart + ColorStride);
                ArraySample[V].ThirdCoefficient = ReadColor(ViewContent.Array, VertexStart + 2 * ColorStride);
            }

            VertexBuffer PrimitiveSamples = new VertexBuffer(GraphicsDevice, SceneryLightMapVertex.Declaration, ArraySample.Length, BufferUsage.WriteOnly);
            PrimitiveSamples.SetData(ArraySample);
            return PrimitiveSamples;
        }

        private static Color ReadColor(byte[] ArrayByte, int ColorStart)
        {
            return new Color(ArrayByte[ColorStart], ArrayByte[ColorStart + 1], ArrayByte[ColorStart + 2], ArrayByte[ColorStart + 3]);
        }

        private Texture2D GetLinearTexture(int TextureIndex)
        {
            Texture2D LinearTexture;
            if (DicLinearTextureByIndex.TryGetValue(TextureIndex, out LinearTexture))
            {
                return LinearTexture;
            }

            Texture2D StoredTexture = ListTextureByIndex[TextureIndex].Texture;
            Color[] ArrayTexel = new Color[StoredTexture.Width * StoredTexture.Height];
            StoredTexture.GetData(ArrayTexel);
            HalfVector4[] ArrayLinearTexel = new HalfVector4[ArrayTexel.Length];
            for (int T = 0; T < ArrayTexel.Length; T++)
            {
                Color StoredTexel = ArrayTexel[T];
                ArrayLinearTexel[T] = new HalfVector4(ArrayLinearValue[StoredTexel.R], ArrayLinearValue[StoredTexel.G], ArrayLinearValue[StoredTexel.B], 1f);
            }

            LinearTexture = new Texture2D(GraphicsDevice, StoredTexture.Width, StoredTexture.Height, false, SurfaceFormat.HalfVector4);
            LinearTexture.SetData(ArrayLinearTexel);
            DicLinearTextureByIndex.Add(TextureIndex, LinearTexture);
            LoadedModel.ListTexture.Add(LinearTexture);
            return LinearTexture;
        }
    }
}
