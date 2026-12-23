using System;
using System.Collections.Generic;
using System.IO;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// The names of the answers of other scenes, as their files hold them. A file is read again only once it changed.
    /// </summary>
    public sealed class SceneAnswerNames
    {
        private readonly Dictionary<string, HashSet<string>> DicAnswerNameByScene;
        private readonly Dictionary<string, DateTime> DicSaveTimeByScene;

        public SceneAnswerNames()
        {
            DicAnswerNameByScene = new Dictionary<string, HashSet<string>>();
            DicSaveTimeByScene = new Dictionary<string, DateTime>();
        }

        /// <summary>
        /// Whether a scene, given by its content-relative path, has an answer of that name.
        /// </summary>
        public bool HasAnswer(string ScenePath, string AnswerName)
        {
            string SceneFilePath = Path.Combine("Content", ScenePath);
            if (!File.Exists(SceneFilePath))
            {
                return false;
            }

            DateTime SaveTime = File.GetLastWriteTimeUtc(SceneFilePath);
            DateTime ReadSaveTime;
            if (!DicSaveTimeByScene.TryGetValue(ScenePath, out ReadSaveTime) || ReadSaveTime != SaveTime)
            {
                HashSet<string> SetAnswerName = new HashSet<string>();
                foreach (SceneAnswer SavedAnswer in new CinematicScene(SceneFilePath).GetAllAnswers())
                {
                    SetAnswerName.Add(SavedAnswer.Name);
                }

                DicAnswerNameByScene[ScenePath] = SetAnswerName;
                DicSaveTimeByScene[ScenePath] = SaveTime;
            }

            return DicAnswerNameByScene[ScenePath].Contains(AnswerName);
        }
    }
}
