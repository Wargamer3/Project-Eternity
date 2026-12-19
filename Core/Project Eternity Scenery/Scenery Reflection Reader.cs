using System.Collections.Generic;
using System.Text.Json.Nodes;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// Makes the planar reflections of a PE_reflection_captures extension, each with a linear target of its size that keeps what it drew.
    /// </summary>
    public static class SceneryReflectionReader
    {
        public static List<SceneryReflection> CreateReflections(GraphicsDevice GraphicsDevice, JsonObject ReflectionsContent)
        {
            List<SceneryReflection> ListReflection = new List<SceneryReflection>();
            foreach (JsonNode CaptureNode in ReflectionsContent["captures"].AsArray())
            {
                RenderTarget2D Target = new RenderTarget2D(GraphicsDevice, CaptureNode["width"].GetValue<int>(), CaptureNode["height"].GetValue<int>(), false, SurfaceFormat.HalfVector4,
                    DepthFormat.Depth24, 0, RenderTargetUsage.PreserveContents);
                ListReflection.Add(new SceneryReflection(CaptureNode["renderTarget"].GetValue<string>(), SceneryLightMapReader.ReadVector3(CaptureNode["planeNormal"].AsArray()),
                    CaptureNode["planeDistance"].GetValue<float>(), SceneryLightMapReader.ReadVector3(CaptureNode["location"].AsArray()),
                    SceneryLightMapReader.ReadVector3(CaptureNode["clearColor"].AsArray()), CaptureNode["hasTerrain"].GetValue<bool>(), CaptureNode["hasParticles"].GetValue<bool>(),
                    CaptureNode["maxUpdateDistance"].GetValue<float>(), Target));
            }

            return ListReflection;
        }
    }
}
