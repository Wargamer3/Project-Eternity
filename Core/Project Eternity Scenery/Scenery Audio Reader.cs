using System.IO;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// Reads the KHR_audio_emitter extension of a scenery file: the emitters its nodes place and the global emitters its scene lists.
    /// An audio's uri is resolved from the scenery file's folder. A source's pitch multiplier is kept in its extras, 1 when it has none.
    /// </summary>
    public sealed class SceneryAudioReader
    {
        public const string ExtensionName = "KHR_audio_emitter";

        private readonly List<SceneryAudioEmitter> ListEmitter;

        public SceneryAudioReader(SceneryGlbDocument Document)
        {
            ListEmitter = new List<SceneryAudioEmitter>();

            JsonObject AudioContent = Document.GetRootExtension(ExtensionName);
            if (AudioContent == null)
            {
                return;
            }

            string SceneryFolder = Path.GetDirectoryName(Path.GetFullPath(Document.FilePath));
            List<string> ListAudioFilePath = new List<string>();
            foreach (JsonNode AudioNode in AudioContent["audio"].AsArray())
            {
                ListAudioFilePath.Add(Path.GetFullPath(Path.Combine(SceneryFolder, AudioNode["uri"].GetValue<string>())));
            }

            List<SceneryAudioSource> ListSource = new List<SceneryAudioSource>();
            foreach (JsonNode SourceNode in AudioContent["sources"].AsArray())
            {
                ListSource.Add(ReadSource(SourceNode.AsObject(), ListAudioFilePath));
            }

            JsonArray ArrayEmitterNode = AudioContent["emitters"].AsArray();
            JsonObject SceneAudioContent = Document.GetSceneExtension(ExtensionName);
            if (SceneAudioContent != null)
            {
                foreach (JsonNode EmitterIndex in SceneAudioContent["emitters"].AsArray())
                {
                    ListEmitter.Add(ReadEmitter(ArrayEmitterNode[EmitterIndex.GetValue<int>()].AsObject(), Vector3.Zero, ListSource));
                }
            }

            List<JsonObject> ListNode = new List<JsonObject>();
            List<Matrix> ListNodeToScene = new List<Matrix>();
            Document.GetSceneNodes(ListNode, ListNodeToScene);
            for (int N = 0; N < ListNode.Count; ++N)
            {
                JsonObject NodeAudioContent = SceneryGlbDocument.GetExtension(ListNode[N], ExtensionName);
                if (NodeAudioContent != null)
                {
                    JsonObject EmitterNode = ArrayEmitterNode[NodeAudioContent["emitter"].GetValue<int>()].AsObject();
                    ListEmitter.Add(ReadEmitter(EmitterNode, ListNodeToScene[N].Translation, ListSource));
                }
            }
        }

        public List<SceneryAudioEmitter> GetListEmitter()
        {
            return ListEmitter;
        }

        private static SceneryAudioSource ReadSource(JsonObject SourceNode, List<string> ListAudioFilePath)
        {
            string Name = "";
            if (SourceNode.ContainsKey("name"))
            {
                Name = SourceNode["name"].GetValue<string>();
            }

            float Gain = 1f;
            if (SourceNode.ContainsKey("gain"))
            {
                Gain = SourceNode["gain"].GetValue<float>();
            }

            bool IsAutoPlayed = false;
            if (SourceNode.ContainsKey("autoPlay"))
            {
                IsAutoPlayed = SourceNode["autoPlay"].GetValue<bool>();
            }

            float PitchMultiplier = 1f;
            if (SourceNode.ContainsKey("extras") && SourceNode["extras"].AsObject().ContainsKey("pitchMultiplier"))
            {
                PitchMultiplier = SourceNode["extras"]["pitchMultiplier"].GetValue<float>();
            }

            return new SceneryAudioSource(Name, ListAudioFilePath[SourceNode["audio"].GetValue<int>()], Gain, PitchMultiplier, IsAutoPlayed);
        }

        private static SceneryAudioEmitter ReadEmitter(JsonObject EmitterNode, Vector3 Location, List<SceneryAudioSource> ListSource)
        {
            string Name = "";
            if (EmitterNode.ContainsKey("name"))
            {
                Name = EmitterNode["name"].GetValue<string>();
            }

            List<SceneryAudioSource> ListEmitterSource = new List<SceneryAudioSource>();
            foreach (JsonNode SourceIndex in EmitterNode["sources"].AsArray())
            {
                ListEmitterSource.Add(ListSource[SourceIndex.GetValue<int>()]);
            }

            return new SceneryAudioEmitter(Name, EmitterNode["type"].GetValue<string>() == "positional", Location, ListEmitterSource);
        }
    }
}
