using SharpGLTF.Schema2;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// The PE_light_map extension of a glTF node: the light its placement receives from the lights built into its light map. Each of its three
    /// directional coefficients holds the light from a direction of the tangent space and is its stored colour made linear times its "scales" entry.
    /// A light map whose "storage" is "vertices" has in "samples", for each primitive of the node's mesh, an accessor of three normalized RGBA bytes
    /// per vertex, one per coefficient, made linear by raising them to 2.2. One whose storage is "texture" reads its three "textures", sRGB made
    /// linear by the piecewise-linear curve of console GPUs and filtered after, at the UVs of its "coordinateSet" times its "coordinateScale"
    /// plus its "coordinateBias".
    /// </summary>
    public sealed class SceneryLightMapExtension : SceneryJsonExtension
    {
        public const string ExtensionName = "PE_light_map";

        public SceneryLightMapExtension(Node ParentNode)
        {
        }
    }
}
