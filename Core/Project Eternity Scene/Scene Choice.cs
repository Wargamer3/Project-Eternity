using System;
using System.Collections.Generic;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// A frame of a scene after which it can go on in several ways: that of a dialogue that asks something, or the last one of the time given to press a button.
    /// </summary>
    public sealed class SceneChoice
    {
        // What the scene plays next is added after this frame.
        public readonly int Frame;
        // The first frame on which the player can answer.
        public readonly int AskedFrame;
        public readonly List<SceneAnswer> ListAnswer;
        // The dialogue that asks; null for a button.
        public readonly SceneDialogue Dialogue;
        // The button to press; null for a dialogue.
        public readonly SceneButtonPrompt Prompt;

        public SceneChoice(SceneDialogue Dialogue)
        {
            this.Dialogue = Dialogue;
            Frame = Dialogue.Frame;
            AskedFrame = Dialogue.Frame;
            ListAnswer = Dialogue.ListAnswer;
        }

        /// <summary>
        /// A QTE that another one of its group comes after: it only counts for that one, and shows nothing itself.
        /// </summary>
        public static SceneChoice CreateUndecided(SceneButtonPrompt Prompt, int SceneLength)
        {
            return new SceneChoice(Prompt, SceneLength, new List<SceneAnswer>());
        }

        public SceneChoice(SceneButtonPrompt Prompt, int SceneLength)
            : this(Prompt, SceneLength, Prompt.ListAnswer)
        {
        }

        private SceneChoice(SceneButtonPrompt Prompt, int SceneLength, List<SceneAnswer> ListAnswer)
        {
            this.Prompt = Prompt;
            Frame = Math.Min(Prompt.Frame + Math.Max(1, Prompt.Duration), SceneLength) - 1;
            AskedFrame = Prompt.Frame;
            this.ListAnswer = ListAnswer;
        }

        /// <summary>
        /// The answer the scene takes by itself, which asks the player nothing; null when the player has to give one, or when no answer can be given.
        /// </summary>
        public SceneAnswer GetAutomaticAnswer(List<SceneGivenAnswer> ListGivenAnswer, List<string> ListRememberedAnswer)
        {
            if (Dialogue == null)
            {
                return null;
            }

            List<SceneAnswer> ListOfferedAnswer = Dialogue.GetOfferedAnswers(ListGivenAnswer, ListRememberedAnswer);
            if (ListOfferedAnswer.Count > 0 && ListOfferedAnswer[0].Automatic)
            {
                return ListOfferedAnswer[0];
            }

            return null;
        }

        /// <summary>
        /// Whether the player has to answer. Those given so far can leave a dialogue with nothing to ask.
        /// </summary>
        public bool AsksPlayer(List<SceneGivenAnswer> ListGivenAnswer, List<string> ListRememberedAnswer)
        {
            if (Dialogue == null)
            {
                return true;
            }

            List<SceneAnswer> ListOfferedAnswer = Dialogue.GetOfferedAnswers(ListGivenAnswer, ListRememberedAnswer);
            return ListOfferedAnswer.Count > 0 && !ListOfferedAnswer[0].Automatic;
        }
    }
}
