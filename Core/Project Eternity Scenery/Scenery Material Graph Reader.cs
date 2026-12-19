using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// Makes a SceneryMaterial from the JSON of a PE_material_graph extension: its steps packed for the shader, its texture slots taken from the glTF
    /// textures, a cube map made of its six faces, its output registers, its blend mode, whether it is unlit and its clip value.
    /// An output the extension leaves out is not connected.
    /// </summary>
    public sealed class SceneryMaterialGraphReader
    {
        private const int MissingTexture = -1;
        private const int InputCount = 3;
        private const int ValueLaneCount = 4;

        private static readonly CubeMapFace[] ArrayCubeFace;

        private readonly GraphicsDevice GraphicsDevice;
        private readonly SceneryModel LoadedModel;
        private readonly List<SceneryMaterialTexture> ListTextureByIndex;
        private readonly SceneryMaterialTexture WhiteTexture;

        static SceneryMaterialGraphReader()
        {
            ArrayCubeFace = new CubeMapFace[] { CubeMapFace.PositiveX, CubeMapFace.NegativeX, CubeMapFace.PositiveY, CubeMapFace.NegativeY, CubeMapFace.PositiveZ, CubeMapFace.NegativeZ };
        }

        public SceneryMaterialGraphReader(GraphicsDevice GraphicsDevice, SceneryModel LoadedModel, List<SceneryMaterialTexture> ListTextureByIndex, SceneryMaterialTexture WhiteTexture)
        {
            this.GraphicsDevice = GraphicsDevice;
            this.LoadedModel = LoadedModel;
            this.ListTextureByIndex = ListTextureByIndex;
            this.WhiteTexture = WhiteTexture;
        }

        public SceneryMaterial CreateMaterial(JsonObject GraphContent, bool IsTwoSided)
        {
            List<SceneryMaterialTexture> ListSlotTexture = new List<SceneryMaterialTexture>();
            foreach (JsonNode TextureNode in GraphContent["textures"].AsArray())
            {
                ListSlotTexture.Add(GetSlotTexture(TextureNode.GetValue<int>()));
            }

            TextureCube Environment = null;
            if (GraphContent.ContainsKey("environment"))
            {
                Environment = CreateEnvironment(GraphContent["environment"].AsArray());
            }

            bool IsUnlit = false;
            if (GraphContent.ContainsKey("unlit"))
            {
                IsUnlit = GraphContent["unlit"].GetValue<bool>();
            }

            SceneryMaterial.BlendModes BlendMode = Enum.Parse<SceneryMaterial.BlendModes>(GraphContent["blendMode"].GetValue<string>());
            float OpacityMaskClipValue = GraphContent["opacityMaskClipValue"].GetValue<float>();
            SceneryReflection Reflection = null;
            if (GraphContent.ContainsKey("renderTarget"))
            {
                Reflection = GetReflection(GraphContent["renderTarget"].GetValue<string>());
            }

            return new SceneryMaterial(CreateGraph(GraphContent), ListSlotTexture, Environment, BlendMode, IsUnlit, OpacityMaskClipValue, IsTwoSided, Reflection);
        }

        /// <summary>
        /// The scenery's reflection of that name, now read, or null when the scenery has none of that name and the samples read black.
        /// </summary>
        private SceneryReflection GetReflection(string TargetName)
        {
            foreach (SceneryReflection ActiveReflection in LoadedModel.ListReflection)
            {
                if (ActiveReflection.TargetName == TargetName)
                {
                    ActiveReflection.IsRead = true;
                    return ActiveReflection;
                }
            }

            return null;
        }

        private static SceneryMaterialGraph CreateGraph(JsonObject GraphContent)
        {
            JsonArray ArrayStep = GraphContent["steps"].AsArray();
            Vector4[] ArrayStepCode = new Vector4[SceneryMaterialGraph.MaxStepCount];
            Vector4[] ArrayStepValue = new Vector4[SceneryMaterialGraph.MaxStepCount];
            bool ReadsSceneColor = false;
            for (int S = 0; S < ArrayStep.Count; S++)
            {
                JsonNode StepNode = ArrayStep[S];
                SceneryMaterialOperations Operation = Enum.Parse<SceneryMaterialOperations>(StepNode["operation"].GetValue<string>());
                if (Operation == SceneryMaterialOperations.DestColor)
                {
                    ReadsSceneColor = true;
                }

                float[] ArrayInput = ReadFloats(StepNode["inputs"].AsArray(), InputCount);
                float[] ArrayValue = ReadFloats(StepNode["value"].AsArray(), ValueLaneCount);
                ArrayStepCode[S] = new Vector4(Convert.ToSingle(Operation), ArrayInput[0], ArrayInput[1], ArrayInput[2]);
                ArrayStepValue[S] = new Vector4(ArrayValue[0], ArrayValue[1], ArrayValue[2], ArrayValue[3]);
            }

            Vector4 OutputRegisters = new Vector4(GetRegister(GraphContent, "diffuse"), GetRegister(GraphContent, "emissive"), GetRegister(GraphContent, "opacity"),
                GetRegister(GraphContent, "opacityMask"));
            Vector2 SpecularRegisters = new Vector2(GetRegister(GraphContent, "specular"), GetRegister(GraphContent, "specularPower"));
            Vector2 TwoSidedLightingRegisters = new Vector2(GetRegister(GraphContent, "twoSidedLightingMask"), GetRegister(GraphContent, "twoSidedLightingColor"));
            int NormalRegister = SceneryMaterialGraph.NotConnected;
            if (GraphContent.ContainsKey("normal"))
            {
                NormalRegister = GraphContent["normal"].GetValue<int>();
            }

            int DistortionRegister = SceneryMaterialGraph.NotConnected;
            if (GraphContent.ContainsKey("distortion"))
            {
                DistortionRegister = GraphContent["distortion"].GetValue<int>();
            }

            List<SceneryMaterialParameterStep> ListParameterStep = new List<SceneryMaterialParameterStep>();
            if (GraphContent.ContainsKey("parameters"))
            {
                foreach (JsonNode ParameterNode in GraphContent["parameters"].AsArray())
                {
                    ListParameterStep.Add(new SceneryMaterialParameterStep(ParameterNode["name"].GetValue<string>(), ParameterNode["step"].GetValue<int>()));
                }
            }

            return new SceneryMaterialGraph(ArrayStepCode, ArrayStepValue, ArrayStep.Count, OutputRegisters, SpecularRegisters, TwoSidedLightingRegisters, NormalRegister,
                DistortionRegister, ReadsSceneColor, ListParameterStep);
        }

        private static float[] ReadFloats(JsonArray ArrayNumber, int Count)
        {
            float[] ArrayFloat = new float[Count];
            for (int N = 0; N < Count; N++)
            {
                ArrayFloat[N] = ArrayNumber[N].GetValue<float>();
            }

            return ArrayFloat;
        }

        private static float GetRegister(JsonObject GraphContent, string OutputName)
        {
            if (!GraphContent.ContainsKey(OutputName))
            {
                return SceneryMaterialGraph.NotConnected;
            }

            return GraphContent[OutputName].GetValue<float>();
        }

        private SceneryMaterialTexture GetSlotTexture(int TextureIndex)
        {
            if (TextureIndex == MissingTexture)
            {
                return WhiteTexture;
            }

            return ListTextureByIndex[TextureIndex];
        }

        /// <summary>
        /// A cube map of the six faces in their texture's texels, each face as wide as the first.
        /// </summary>
        private TextureCube CreateEnvironment(JsonArray ArrayFace)
        {
            Texture2D FirstFace = GetSlotTexture(ArrayFace[0].GetValue<int>()).Texture;
            TextureCube Environment = new TextureCube(GraphicsDevice, FirstFace.Width, false, SurfaceFormat.Color);
            for (int F = 0; F < ArrayCubeFace.Length; F++)
            {
                Texture2D FaceTexture = GetSlotTexture(ArrayFace[F].GetValue<int>()).Texture;
                Color[] ArrayTexel = new Color[FaceTexture.Width * FaceTexture.Height];
                FaceTexture.GetData(ArrayTexel);
                Environment.SetData(ArrayCubeFace[F], ArrayTexel);
            }

            LoadedModel.ListEnvironment.Add(Environment);
            return Environment;
        }
    }
}
