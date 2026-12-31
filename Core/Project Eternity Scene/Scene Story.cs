using System.Collections.Generic;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// What happened outside of a scene, for the conditions of its answers: the answers of the scenes played before it, and what the game says.
    /// </summary>
    public sealed class SceneStory
    {
        private readonly List<string> ListAnswerName;
        // Null when no game is there to say anything: nothing is true then.
        public ICinematicFacts Facts;

        /// <param name="ListAnswerName">The names of the answers remembered, read each time a condition asks for one.</param>
        public SceneStory(List<string> ListAnswerName)
        {
            this.ListAnswerName = ListAnswerName;
        }

        public bool HasAnswer(string AnswerName)
        {
            return ListAnswerName.Contains(AnswerName);
        }

        public bool IsTrue(string FactName)
        {
            return Facts != null && Facts.IsTrue(FactName);
        }
    }
}
