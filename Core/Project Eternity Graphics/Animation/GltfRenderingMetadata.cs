using System.IO;
using System.Text.Json.Nodes;
using SharpGLTF.Schema2;

namespace ProjectEternity.Core.Graphics
{
    /// <summary>Versioned, source-independent rendering properties attached to glTF objects.</summary>
    public static class GltfRenderingMetadata
    {
        public static JsonNode Get(ExtraProperties Object, string Property)
        {
            if (Object == null || Object.Extras is not JsonObject Extras || !Extras.ContainsKey("rendering"))
            {
                return null;
            }

            if (Extras["rendering"] is not JsonObject Rendering || Rendering["version"] is not JsonValue Version || !Version.TryGetValue<int>(out int Value) || Value != 1)
            {
                throw new InvalidDataException("Unsupported or malformed glTF rendering metadata version.");
            }

            return Rendering[Property];
        }
    }
}
