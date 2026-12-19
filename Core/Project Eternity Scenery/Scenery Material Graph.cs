using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// A material's expression graph as the steps each pixel runs, packed as Scenery Material.fx reads them. A step reads up to three registers,
    /// the results of earlier steps, and writes its own register, numbered as the step: its code holds its operation and its three input registers,
    /// its value its constants. The output registers hold the diffuse colour, emissive colour, opacity and opacity mask, the specular registers
    /// the specular colour and power, and the two-sided lighting registers the mask and colour of the light passing through, or NotConnected.
    /// The distortion register holds the screen offset of what shows through a blended surface, or NotConnected.
    /// Its parameters name the steps that hold them.
    /// </summary>
    public sealed class SceneryMaterialGraph
    {
        public const int MaxStepCount = 96;
        public const int NotConnected = -1;

        public readonly Vector4[] ArrayStepCode;
        public readonly Vector4[] ArrayStepValue;
        public readonly int StepCount;
        public readonly Vector4 OutputRegisters;
        public readonly Vector2 SpecularRegisters;
        public readonly Vector2 TwoSidedLightingRegisters;
        public readonly int NormalRegister;
        public readonly int DistortionRegister;

        /// <summary>
        /// Whether a step reads the scene's colour behind the surface, which the drawer then copies before drawing the blended primitives.
        /// </summary>
        public readonly bool ReadsSceneColor;
        public readonly List<SceneryMaterialParameterStep> ListParameterStep;

        public SceneryMaterialGraph(Vector4[] ArrayStepCode, Vector4[] ArrayStepValue, int StepCount, Vector4 OutputRegisters, Vector2 SpecularRegisters,
            Vector2 TwoSidedLightingRegisters, int NormalRegister, int DistortionRegister, bool ReadsSceneColor,
            List<SceneryMaterialParameterStep> ListParameterStep)
        {
            this.ListParameterStep = ListParameterStep;
            this.ArrayStepCode = ArrayStepCode;
            this.ArrayStepValue = ArrayStepValue;
            this.StepCount = StepCount;
            this.OutputRegisters = OutputRegisters;
            this.SpecularRegisters = SpecularRegisters;
            this.TwoSidedLightingRegisters = TwoSidedLightingRegisters;
            this.NormalRegister = NormalRegister;
            this.DistortionRegister = DistortionRegister;
            this.ReadsSceneColor = ReadsSceneColor;
        }
    }
}
