using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// Makes the SceneryPostProcessSettings of a PE_post_process extension.
    /// </summary>
    public static class SceneryPostProcessReader
    {
        private const string MapScaleName = "mapScale";

        public static SceneryPostProcessSettings CreateSettings(JsonObject PostProcessContent)
        {
            SceneryPostProcessScale MapScale = null;
            JsonNode MapScaleNode;
            if (PostProcessContent.TryGetPropertyValue(MapScaleName, out MapScaleNode))
            {
                MapScale = CreateScale(MapScaleNode.AsObject());
            }

            SceneryPostProcessSettings Settings = new SceneryPostProcessSettings(MapScale);
            foreach (KeyValuePair<string, JsonNode> Member in PostProcessContent)
            {
                if (Member.Key == MapScaleName)
                {
                    continue;
                }

                // An object is a state; a number is a value the game's blend reads.
                if (JsonSerializer.SerializeToElement(Member.Value).ValueKind == JsonValueKind.Object)
                {
                    Settings.DicPostProcessByState.Add(Member.Key, CreateState(Member.Value.AsObject()));
                }
                else
                {
                    Settings.DicValueByName.Add(Member.Key, Member.Value.GetValue<float>());
                }
            }

            return Settings;
        }

        private static SceneryPostProcess CreateState(JsonObject StateContent)
        {
            return new SceneryPostProcess(StateContent["bloomScale"].GetValue<float>(), StateContent["falloffExponent"].GetValue<float>(),
                StateContent["blurKernelSize"].GetValue<float>(), StateContent["maxNearBlur"].GetValue<float>(), StateContent["maxFarBlur"].GetValue<float>(),
                StateContent["focusInnerRadius"].GetValue<float>(), StateContent["focusDistance"].GetValue<float>(),
                SceneryLightMapReader.ReadVector3(StateContent["shadows"].AsArray()), SceneryLightMapReader.ReadVector3(StateContent["highLights"].AsArray()),
                SceneryLightMapReader.ReadVector3(StateContent["midTones"].AsArray()), StateContent["desaturation"].GetValue<float>());
        }

        private static SceneryPostProcessScale CreateScale(JsonObject ScaleContent)
        {
            return new SceneryPostProcessScale(ScaleContent["bloomScale"].GetValue<float>(), SceneryLightMapReader.ReadVector3(ScaleContent["shadows"].AsArray()),
                SceneryLightMapReader.ReadVector3(ScaleContent["highLights"].AsArray()), SceneryLightMapReader.ReadVector3(ScaleContent["midTones"].AsArray()),
                ScaleContent["desaturation"].GetValue<float>());
        }
    }
}
