using SharpGLTF.Schema2;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// The PE_scenery_lighting extension of a glTF scene: the lights that reach what has no light map, in linear colour. Each of its
    /// "directionalLights" has a "direction" toward the light and a "color"; each of its "pointLights" has a "position", a "radius" and a "color";
    /// the sky has a "skyUpperColor" and a "skyLowerColor".
    /// </summary>
    public sealed class SceneryLightingExtension : SceneryJsonExtension
    {
        public const string ExtensionName = "PE_scenery_lighting";

        public SceneryLightingExtension(Scene ParentScene)
        {
        }
    }
}
