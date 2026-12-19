using System.Collections.Generic;
using System.Text.Json.Nodes;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// Makes the fog layers of a PE_height_fog extension, highest first.
    /// </summary>
    public static class SceneryFogReader
    {
        public static List<SceneryFogLayer> CreateFogLayers(JsonObject FogContent)
        {
            List<SceneryFogLayer> ListFogLayer = new List<SceneryFogLayer>();
            foreach (JsonNode LayerNode in FogContent["layers"].AsArray())
            {
                ListFogLayer.Add(new SceneryFogLayer(LayerNode["minHeight"].GetValue<float>(), LayerNode["maxHeight"].GetValue<float>(), LayerNode["extinction"].GetValue<float>(),
                    LayerNode["startDistance"].GetValue<float>(), LayerNode["extinctionDistance"].GetValue<float>(), SceneryLightMapReader.ReadVector3(LayerNode["color"].AsArray())));
            }

            return ListFogLayer;
        }
    }
}
