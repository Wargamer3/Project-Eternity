using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// The graph of a glTF material without a PE_material_graph extension: its base colour, times its base colour map sampled as sRGB in slot 0
    /// when it has one, as its diffuse colour, and the colour's alpha as its opacity and opacity mask. It emits nothing and has no highlight.
    /// </summary>
    public static class SceneryBaseColorGraph
    {
        private const int BaseColorRegister = 0;
        private const int ZeroRegister = 1;
        private const int FlatNormalRegister = 2;
        private const int CoordinateRegister = 3;
        private const int SampleRegister = 4;
        private const int TexturedColorRegister = 5;
        private const int TexturedAlphaRegister = 6;
        private const int UntexturedAlphaRegister = 3;
        private const float AlphaLane = 3f;
        private const float FirstSlot = 0f;
        private const float FirstSet = 0f;
        private const float UnscaledCoordinate = 1f;
        private const float SrgbSample = 1f;

        public static SceneryMaterialGraph Create(Vector4 BaseColor, bool HasMap)
        {
            Vector4[] ArrayStepCode = new Vector4[SceneryMaterialGraph.MaxStepCount];
            Vector4[] ArrayStepValue = new Vector4[SceneryMaterialGraph.MaxStepCount];
            ArrayStepCode[BaseColorRegister] = CreateCode(SceneryMaterialOperations.Constant, 0, 0);
            ArrayStepValue[BaseColorRegister] = BaseColor;
            ArrayStepCode[ZeroRegister] = CreateCode(SceneryMaterialOperations.Constant, 0, 0);
            ArrayStepValue[ZeroRegister] = Vector4.Zero;
            ArrayStepCode[FlatNormalRegister] = CreateCode(SceneryMaterialOperations.Constant, 0, 0);
            ArrayStepValue[FlatNormalRegister] = Vector4.UnitZ;
            Vector4 AlphaLanes = new Vector4(AlphaLane);
            if (!HasMap)
            {
                ArrayStepCode[UntexturedAlphaRegister] = CreateCode(SceneryMaterialOperations.Shuffle, BaseColorRegister, BaseColorRegister);
                ArrayStepValue[UntexturedAlphaRegister] = AlphaLanes;
                return new SceneryMaterialGraph(ArrayStepCode, ArrayStepValue, UntexturedAlphaRegister + 1,
                    new Vector4(BaseColorRegister, ZeroRegister, UntexturedAlphaRegister, UntexturedAlphaRegister), new Vector2(ZeroRegister, ZeroRegister),
                    new Vector2(SceneryMaterialGraph.NotConnected, SceneryMaterialGraph.NotConnected), FlatNormalRegister,
                    SceneryMaterialGraph.NotConnected, false, new List<SceneryMaterialParameterStep>());
            }

            ArrayStepCode[CoordinateRegister] = CreateCode(SceneryMaterialOperations.TextureCoordinate, 0, 0);
            ArrayStepValue[CoordinateRegister] = new Vector4(FirstSet, UnscaledCoordinate, 0f, 0f);
            ArrayStepCode[SampleRegister] = CreateCode(SceneryMaterialOperations.TextureSample, CoordinateRegister, 0);
            ArrayStepValue[SampleRegister] = new Vector4(FirstSlot, UnscaledCoordinate, FirstSet, SrgbSample);
            ArrayStepCode[TexturedColorRegister] = CreateCode(SceneryMaterialOperations.Multiply, SampleRegister, BaseColorRegister);
            ArrayStepCode[TexturedAlphaRegister] = CreateCode(SceneryMaterialOperations.Shuffle, TexturedColorRegister, TexturedColorRegister);
            ArrayStepValue[TexturedAlphaRegister] = AlphaLanes;
            return new SceneryMaterialGraph(ArrayStepCode, ArrayStepValue, TexturedAlphaRegister + 1,
                new Vector4(TexturedColorRegister, ZeroRegister, TexturedAlphaRegister, TexturedAlphaRegister), new Vector2(ZeroRegister, ZeroRegister),
                new Vector2(SceneryMaterialGraph.NotConnected, SceneryMaterialGraph.NotConnected), FlatNormalRegister,
                SceneryMaterialGraph.NotConnected, false, new List<SceneryMaterialParameterStep>());
        }

        private static Vector4 CreateCode(SceneryMaterialOperations Operation, int InputA, int InputB)
        {
            return new Vector4(Convert.ToSingle(Operation), InputA, InputB, 0f);
        }
    }
}
