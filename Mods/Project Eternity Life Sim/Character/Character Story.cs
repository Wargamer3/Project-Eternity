using System.Collections.Generic;
using System.IO;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the world's logic keeps about a character between play sessions: the scenes it watched to the end, the answers it gave in them and the
    // variables that belong to it. Saved with the character.
    public sealed class CharacterStory
    {
        // The names of the scenes, as SceneCatalog gives them.
        public readonly List<string> ListPlayedScene;
        public readonly List<string> ListStoryAnswer;
        public readonly Dictionary<string, int> DicValueByVariable;

        public CharacterStory()
        {
            ListPlayedScene = new List<string>();
            ListStoryAnswer = new List<string>();
            DicValueByVariable = new Dictionary<string, int>();
        }

        public CharacterStory(CharacterStory SourceStory)
        {
            ListPlayedScene = new List<string>(SourceStory.ListPlayedScene);
            ListStoryAnswer = new List<string>(SourceStory.ListStoryAnswer);
            DicValueByVariable = new Dictionary<string, int>(SourceStory.DicValueByVariable);
        }

        public void Restore(CharacterStory KeptStory)
        {
            ListPlayedScene.Clear();
            ListPlayedScene.AddRange(KeptStory.ListPlayedScene);
            ListStoryAnswer.Clear();
            ListStoryAnswer.AddRange(KeptStory.ListStoryAnswer);
            DicValueByVariable.Clear();
            foreach (KeyValuePair<string, int> KeptVariable in KeptStory.DicValueByVariable)
            {
                DicValueByVariable.Add(KeptVariable.Key, KeptVariable.Value);
            }
        }

        public void RememberScene(string SceneName)
        {
            if (!ListPlayedScene.Contains(SceneName))
            {
                ListPlayedScene.Add(SceneName);
            }
        }

        // The other answers of the scene, given when it played before, are forgotten.
        public void RememberAnswers(List<SceneAnswer> ListSceneAnswer, List<string> ListGivenAnswerName)
        {
            foreach (SceneAnswer EarlierAnswer in ListSceneAnswer)
            {
                if (!ListGivenAnswerName.Contains(EarlierAnswer.Name))
                {
                    ListStoryAnswer.Remove(EarlierAnswer.Name);
                }
            }

            foreach (string GivenAnswerName in ListGivenAnswerName)
            {
                if (GivenAnswerName.Length > 0 && !ListStoryAnswer.Contains(GivenAnswerName))
                {
                    ListStoryAnswer.Add(GivenAnswerName);
                }
            }
        }

        public void Read(BinaryReader BR)
        {
            int PlayedSceneCount = BR.ReadInt32();
            for (int P = 0; P < PlayedSceneCount; P++)
            {
                ListPlayedScene.Add(BR.ReadString());
            }

            int StoryAnswerCount = BR.ReadInt32();
            for (int A = 0; A < StoryAnswerCount; A++)
            {
                ListStoryAnswer.Add(BR.ReadString());
            }

            int VariableCount = BR.ReadInt32();
            for (int V = 0; V < VariableCount; V++)
            {
                DicValueByVariable.Add(BR.ReadString(), BR.ReadInt32());
            }
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(ListPlayedScene.Count);
            foreach (string PlayedScene in ListPlayedScene)
            {
                BW.Write(PlayedScene);
            }

            BW.Write(ListStoryAnswer.Count);
            foreach (string StoryAnswer in ListStoryAnswer)
            {
                BW.Write(StoryAnswer);
            }

            BW.Write(DicValueByVariable.Count);
            foreach (KeyValuePair<string, int> SavedVariable in DicValueByVariable)
            {
                BW.Write(SavedVariable.Key);
                BW.Write(SavedVariable.Value);
            }
        }
    }
}
