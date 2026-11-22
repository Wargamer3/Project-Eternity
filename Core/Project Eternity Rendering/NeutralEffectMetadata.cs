using System.IO;
using System.Text.Json.Nodes;
using SharpGLTF.Schema2;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.Core.Rendering
{
    // Rendering metadata only; source reconstruction records are not playback inputs.
    public sealed class NeutralEffectMetadata : IEffectGltfMetadata
    {
        public static NeutralEffectMetadata Instance { get; }

        static NeutralEffectMetadata()
        {
            Instance = new NeutralEffectMetadata();
        }


        private static JsonObject Descriptor(ExtraProperties Object, string Name)
        {
            JsonNode Value = GltfRenderingMetadata.Get(Object, Name);
            if (Value != null)
            {
                JsonObject DescriptorData = Value as JsonObject;
                if (DescriptorData != null)
                {
                    return DescriptorData;
                }
                throw new InvalidDataException("Malformed rendering." + Name + " metadata.");
            }

            return null;
        }

        public JsonObject Effect(ModelRoot Model)
        {
            return Descriptor(Model, "effect");
        }
        public JsonObject Material(Material Material)
        {
            JsonObject Data = Descriptor(Material, "material");
            if (GltfRenderingMetadata.Get(Material, "material") != null)
            {
                foreach (string Name in new[] { "opacity", "selfIllumination" })
                {
                    if (Data[Name] != null && (Data[Name] is not JsonValue Value || !Value.TryGetValue<float>(out float Scalar) || !FloatingPoint.IsFinite(Scalar)))
                    {
                        throw new InvalidDataException("Malformed rendering material " + Name + ".");
                    }
                }
            }

            return Data;
        }
        public JsonNode Billboard(Node Node)
        {
            return GltfRenderingMetadata.Get(Node, "billboard");
        }
        public JsonNode Opacity(Material Material)
        {
            return GltfRenderingMetadata.Get(Material, "opacityTrack");
        }

        public int RenderMode(Material Material)
        {
            JsonNode Neutral = GltfRenderingMetadata.Get(Material, "material");
            if (Neutral != null)
            {
                if (Neutral is not JsonObject Data || Data["blendMode"] is not JsonValue Blend || !Blend.TryGetValue<string>(out string Mode) || Mode != "alpha" && Mode != "additive"
                    || Data["forceBlend"] is not JsonValue Force || !Force.TryGetValue<bool>(out bool ForceBlend))
                {
                    throw new InvalidDataException("Malformed rendering material blend policy.");
                }

                int RenderMode = 0;
                if (Mode == "additive")
                {
                    RenderMode = 2;
                }
                if (ForceBlend)
                {
                    RenderMode |= 1;
                }
                return RenderMode;
            }

            return -1;
        }

        public JsonObject Playlist(Material Material)
        {
            JsonNode Neutral = GltfRenderingMetadata.Get(Material, "textureSequence");
            if (Neutral != null)
            {
                if (Neutral is not JsonObject Data || Data["textures"] is not JsonArray || Data["framesPerSecond"] is not JsonValue Rate || !Rate.TryGetValue<float>(out float Fps)
                    || !FloatingPoint.IsFinite(Fps) || Fps < 0)
                {
                    throw new InvalidDataException("Malformed rendering.textureSequence metadata.");
                }

                return Data;
            }

            return null;
        }
    }
}
