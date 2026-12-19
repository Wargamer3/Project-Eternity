using System.Collections.Generic;
using System.Text.Json.Nodes;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// Makes a SceneryLighting from the JSON of a PE_scenery_lighting extension.
    /// </summary>
    public static class SceneryLightingReader
    {
        public static SceneryLighting CreateLighting(JsonObject LightingContent)
        {
            List<SceneryDirectionalLight> ListDirectionalLight = new List<SceneryDirectionalLight>();
            foreach (JsonNode LightNode in LightingContent["directionalLights"].AsArray())
            {
                ListDirectionalLight.Add(new SceneryDirectionalLight(SceneryLightMapReader.ReadVector3(LightNode["direction"].AsArray()), SceneryLightMapReader.ReadVector3(LightNode["color"].AsArray())));
            }

            List<SceneryPointLight> ListPointLight = new List<SceneryPointLight>();
            foreach (JsonNode LightNode in LightingContent["pointLights"].AsArray())
            {
                Vector3 Position = SceneryLightMapReader.ReadVector3(LightNode["position"].AsArray());
                ListPointLight.Add(new SceneryPointLight(Position, LightNode["radius"].GetValue<float>(), SceneryLightMapReader.ReadVector3(LightNode["color"].AsArray())));
            }

            return new SceneryLighting(ListDirectionalLight, ListPointLight, SceneryLightMapReader.ReadVector3(LightingContent["skyUpperColor"].AsArray()),
                SceneryLightMapReader.ReadVector3(LightingContent["skyLowerColor"].AsArray()));
        }
    }
}
