using System.Collections.Generic;
using System.IO;
using ProjectEternity.Core;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A scene and those it can go on to, read before it plays to know whom it needs and what they do in it.
    /// </summary>
    public sealed class SceneChain
    {
        private readonly string ContentFolder;
        private readonly List<string> ListScenePath;
        public readonly List<CinematicScene> ListScene;

        // ScenePath: from the content folder, as the scenes write the one they go on to.
        public SceneChain(string ScenePath, string ContentFolder)
        {
            this.ContentFolder = ContentFolder;
            ListScenePath = new List<string>();
            ListScene = new List<CinematicScene>();
            AddScene(ScenePath);
            AddNextScenes();
        }

        // A first scene that isn't read from its file.
        public SceneChain(CinematicScene FirstScene, string ContentFolder)
        {
            this.ContentFolder = ContentFolder;
            ListScenePath = new List<string>();
            ListScene = new List<CinematicScene>();
            ListScene.Add(FirstScene);
            AddNextScenes();
        }

        private void AddNextScenes()
        {
            for (int S = 0; S < ListScene.Count; S++)
            {
                AddScene(ListScene[S].NextScene.ScenePath);
                foreach (SceneAnswer StageAnswer in ListScene[S].GetAllAnswers())
                {
                    if (StageAnswer.Destination == SceneAnswer.Destinations.AnotherScene)
                    {
                        AddScene(StageAnswer.NextScenePath);
                    }
                }
            }
        }


        private void AddScene(string ScenePath)
        {
            if (!string.IsNullOrEmpty(ScenePath) && !ListScenePath.Contains(ScenePath))
            {
                ListScenePath.Add(ScenePath);
                ListScene.Add(new CinematicScene(ContentPaths.GetReadPath(Path.Combine(ContentFolder, ScenePath))));
            }
        }

        // The names under which the scenes ask the world for its characters.
        public List<string> GetWorldNames()
        {
            List<string> ListWorldName = new List<string>();
            foreach (CinematicScene ChainedScene in ListScene)
            {
                foreach (SceneWorldModel WorldModel in ChainedScene.ListWorldModel)
                {
                    if (WorldModel.WorldName.Length > 0 && !ListWorldName.Contains(WorldModel.WorldName))
                    {
                        ListWorldName.Add(WorldModel.WorldName);
                    }
                }
            }

            return ListWorldName;
        }

        // The animations the scenes play on that character.
        public List<string> GetClips(string WorldName)
        {
            List<string> ListClip = new List<string>();
            foreach (CinematicScene ChainedScene in ListScene)
            {
                foreach (SceneWorldModel WorldModel in ChainedScene.ListWorldModel)
                {
                    if (WorldModel.WorldName == WorldName)
                    {
                        ListClip.Add(WorldModel.IdleClip);
                        AddClips(ChainedScene, WorldModel.Name, ListClip);
                    }
                }
            }

            return ListClip;
        }

        private static void AddClips(CinematicScene ChainedScene, string ModelName, List<string> ListClip)
        {
            foreach (CinematicScene SceneTimeline in ChainedScene.GetAllTimelines())
            {
                foreach (SceneModelClip ScheduledClip in SceneTimeline.ListModelClip)
                {
                    if (ScheduledClip.ModelName == ModelName)
                    {
                        ListClip.Add(ScheduledClip.Clip);
                    }
                }

                foreach (SceneGesture ScheduledGesture in SceneTimeline.ListGesture)
                {
                    if (ScheduledGesture.ModelName == ModelName)
                    {
                        ListClip.Add(ScheduledGesture.Clip);
                    }
                }
            }
        }
    }
}
