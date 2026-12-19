using SharpGLTF.Schema2;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// The PE_post_process extension of a glTF scene: named states, each with "bloomScale", "falloffExponent", "blurKernelSize", "maxNearBlur",
    /// "maxFarBlur", "focusInnerRadius", "focusDistance", "shadows", "highLights", "midTones" and "desaturation", as SceneryPostProcess applies them,
    /// named numbers the game's blend reads, and "mapScale" when the scenery has its own entry, with "bloomScale", "shadows", "highLights", "midTones"
    /// and "desaturation". The game chooses the states and how it blends them.
    /// </summary>
    public sealed class SceneryPostProcessExtension : SceneryJsonExtension
    {
        public const string ExtensionName = "PE_post_process";

        public SceneryPostProcessExtension(Scene ParentScene)
        {
        }
    }
}
