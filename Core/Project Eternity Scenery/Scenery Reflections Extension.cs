using SharpGLTF.Schema2;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// The PE_reflection_captures extension of a glTF scene: its "captures", each with the "renderTarget" name the materials read it by,
    /// a "width" and "height", a "planeNormal" and "planeDistance" in glTF's axes, a "location", a linear "clearColor", "hasTerrain",
    /// "hasParticles" and "maxUpdateDistance".
    /// </summary>
    public sealed class SceneryReflectionsExtension : SceneryJsonExtension
    {
        public const string ExtensionName = "PE_reflection_captures";

        public SceneryReflectionsExtension(Scene ParentScene)
        {
        }
    }
}
