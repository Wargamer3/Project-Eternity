using System.Collections.Generic;
using ProjectEternity.Core.Scene;
using ProjectEternity.Core.Scripts;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One run of a scene that a node of the logic plays for a player. Keeps what set it off, so the graph goes on for the same character and area
    // however long the scene lasts, and writes the scene and its answers in the story of that character.
    public sealed class LogicSceneRun : SceneRun
    {
        public const int StartedOutput = 0;
        public const int EndedOutput = 1;
        public const int RefusedOutput = 2;

        private readonly WorldLogic Logic;
        private readonly MapScript SceneScript;
        private readonly WorldArea StartingArea;
        private readonly MapInfo StartingChunk;
        private readonly List<string> ListGivenAnswerName;

        public LogicSceneRun(WorldLogic Logic, MapScript SceneScript, string SceneName)
            : base(Logic.EventCharacter, SceneName)
        {
            this.Logic = Logic;
            this.SceneScript = SceneScript;
            StartingArea = Logic.EventArea;
            StartingChunk = Logic.EventChunk;
            ListGivenAnswerName = new List<string>();
        }

        public override void Start()
        {
            Logic.ExecuteFollowingScriptsFor(WatchingCharacter, StartingArea, StartingChunk, SceneScript, StartedOutput);
        }

        public override void GiveSignal(string SignalName)
        {
            Logic.FireSceneSignal(SignalName, WatchingCharacter, StartingArea, StartingChunk);
        }

        public override void RememberAnswer(SceneAnswer GivenAnswer, List<SceneAnswer> ListSceneAnswer)
        {
            ListGivenAnswerName.Add(GivenAnswer.Name);
            Logic.KeepStoryForTest(WatchingCharacter);
            WatchingCharacter.Story.RememberAnswers(ListSceneAnswer, ListGivenAnswerName);
        }

        public override void End()
        {
            Logic.KeepStoryForTest(WatchingCharacter);
            WatchingCharacter.Story.RememberScene(SceneName);
            Logic.ExecuteFollowingScriptsFor(WatchingCharacter, StartingArea, StartingChunk, SceneScript, EndedOutput);
        }

        public override void Refuse(string Refusal)
        {
            Logic.ExecuteRefusedScriptsFor(WatchingCharacter, StartingArea, StartingChunk, SceneScript, RefusedOutput, Refusal);
        }
    }
}
