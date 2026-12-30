using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using SharpGLTF.Schema2;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The shapes the hair and the clothes of a body slide on, as its file writes them: the "mmd_colliders" of one of its nodes.
    public static class BodyColliderText
    {
        private const string ColliderName = "mmd_colliders";

        private static readonly Dictionary<string, string> DicTextByPath = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        // Reads the whole file the first time. A body read in the background loads it on the same worker, so the game thread finds it here. Empty for a body without any.
        public static string Load(string ModelPath)
        {
            lock (DicTextByPath)
            {
                if (DicTextByPath.TryGetValue(ModelPath, out string KnownText))
                {
                    return KnownText;
                }
            }

            string ReadText = Read(ModelRoot.Load(ModelPath));
            lock (DicTextByPath)
            {
                DicTextByPath[ModelPath] = ReadText;
            }

            return ReadText;
        }

        private static string Read(ModelRoot Root)
        {
            foreach (Node ModelNode in Root.LogicalNodes)
            {
                if (ModelNode.Extras == null)
                {
                    continue;
                }

                JsonNode ColliderNode = ModelNode.Extras[ColliderName];
                if (ColliderNode != null)
                {
                    return ColliderNode.ToJsonString();
                }
            }

            return string.Empty;
        }
    }
}
