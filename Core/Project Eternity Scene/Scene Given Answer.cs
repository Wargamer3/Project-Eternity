using System.Collections.Generic;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// An answer given on the way through a scene, with the frame of the played scene its question was asked on.
    /// </summary>
    public sealed class SceneGivenAnswer
    {
        public readonly SceneAnswer Answer;
        public readonly int Frame;

        public SceneGivenAnswer(SceneAnswer Answer, int Frame)
        {
            this.Answer = Answer;
            this.Frame = Frame;
        }

        /// <summary>
        /// The answers of a played scene given before one of its frames.
        /// </summary>
        public static List<SceneGivenAnswer> GetAnswersBefore(List<SceneGivenAnswer> ListGivenAnswer, int Frame)
        {
            List<SceneGivenAnswer> ListEarlierAnswer = new List<SceneGivenAnswer>();
            foreach (SceneGivenAnswer GivenAnswer in ListGivenAnswer)
            {
                if (GivenAnswer.Frame < Frame)
                {
                    ListEarlierAnswer.Add(GivenAnswer);
                }
            }

            return ListEarlierAnswer;
        }
    }
}
