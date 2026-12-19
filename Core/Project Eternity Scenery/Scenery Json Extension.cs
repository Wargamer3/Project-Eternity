using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;
using SharpGLTF.Schema2;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// A glTF extension of the scenery kept as the JSON it holds, as SharpGLTF writes a GLB from a copy of the model it reads back.
    /// </summary>
    public abstract class SceneryJsonExtension : ExtensionBase
    {
        private const string ExtensionsProperty = "extensions";
        private const string ExtrasProperty = "extras";

        public readonly JsonObject Content;

        protected SceneryJsonExtension()
        {
            Content = new JsonObject();
        }

        protected override void SerializeProperties(Utf8JsonWriter Writer)
        {
            base.SerializeProperties(Writer);
            foreach (KeyValuePair<string, JsonNode> WrittenProperty in Content)
            {
                Writer.WritePropertyName(WrittenProperty.Key);
                WrittenProperty.Value.WriteTo(Writer);
            }
        }

        protected override void DeserializeProperty(string PropertyName, ref Utf8JsonReader Reader)
        {
            if (PropertyName == ExtensionsProperty || PropertyName == ExtrasProperty)
            {
                base.DeserializeProperty(PropertyName, ref Reader);
                return;
            }

            Content.Add(PropertyName, JsonNode.Parse(ref Reader));
        }
    }
}
