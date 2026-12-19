using SharpGLTF.Schema2;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// The PE_height_fog extension of a glTF scene: its "layers", highest first, each with a "minHeight" and "maxHeight" along glTF's Y,
    /// an "extinction", a "startDistance", an "extinctionDistance" and a linear "color".
    /// </summary>
    public sealed class SceneryFogExtension : SceneryJsonExtension
    {
        public const string ExtensionName = "PE_height_fog";

        public SceneryFogExtension(Scene ParentScene)
        {
        }
    }
}
