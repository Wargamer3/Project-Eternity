using System.Text.Json.Nodes;
using SharpGLTF.Schema2;

namespace ProjectEternity.Core.Rendering
{
    /// <summary>Explicit source-format adapter used only while importing a model.</summary>
    public interface IEffectGltfMetadata
    {
        JsonObject Effect(ModelRoot Model);
        JsonObject Material(Material Material);
        JsonNode Billboard(Node Node);
        JsonNode Opacity(Material Material);
        int RenderMode(Material Material);
        JsonObject Playlist(Material Material);
    }
}
