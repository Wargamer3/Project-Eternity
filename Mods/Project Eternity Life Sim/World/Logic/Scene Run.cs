using System.Collections.Generic;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One run of a scene for a player, told of what happens in it by the panel that plays it.
    public abstract class SceneRun
    {
        public readonly PlayerCharacter WatchingCharacter;
        public readonly string SceneName;

        protected SceneRun(PlayerCharacter WatchingCharacter, string SceneName)
        {
            this.WatchingCharacter = WatchingCharacter;
            this.SceneName = SceneName;
        }

        public abstract void Start();

        // The scene waits for the signal, and goes on once this is done.
        public abstract void GiveSignal(string SignalName);

        public abstract void RememberAnswer(SceneAnswer GivenAnswer, List<SceneAnswer> ListSceneAnswer);

        public abstract void End();

        // The scene doesn't play: someone it needs is missing or busy.
        public abstract void Refuse(string Refusal);
    }
}
