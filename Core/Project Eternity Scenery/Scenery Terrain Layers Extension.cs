using SharpGLTF.Schema2;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// The PE_terrain_layers extension of a glTF mesh: its primitives are the layers of a terrain, in order, over the same triangles. A layer's alpha
    /// is the first lane of its _LAYER_ALPHA attribute, four normalized bytes per vertex, or 0 when it has none. A layer listed in "hiddenLayers" is
    /// neither drawn nor weighed. SceneryTerrainLayerWeights gives each layer its weight.
    /// </summary>
    public sealed class SceneryTerrainLayersExtension : SceneryJsonExtension
    {
        public const string ExtensionName = "PE_terrain_layers";

        public SceneryTerrainLayersExtension(Mesh ParentMesh)
        {
        }
    }
}
