using System.Collections.Generic;
using System.IO;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// When an answer plays, as a scene file stores it after the dialogue or the button that asks. Those that play before the scene goes on don't have one.
    /// </summary>
    public sealed class SceneAnswerTiming : SceneEvent
    {
        private int _Frame;
        private bool IsPromptAnswer;
        // The place of the question among the dialogues or the buttons of its frame, and the answer's among those of the question.
        private int QuestionIndex;
        private int AnswerIndex;
        private int ReturnFrames;

        public SceneAnswerTiming()
            : base("AnswerTiming")
        {
        }

        public SceneAnswerTiming(int Frame, bool IsPromptAnswer, int QuestionIndex, int AnswerIndex, SceneAnswer Answer)
            : this()
        {
            _Frame = Frame;
            this.IsPromptAnswer = IsPromptAnswer;
            this.QuestionIndex = QuestionIndex;
            this.AnswerIndex = AnswerIndex;
            ReturnFrames = Answer.ReturnFrames;
        }

        public override void Load(BinaryReader BR)
        {
            IsPromptAnswer = BR.ReadBoolean();
            QuestionIndex = BR.ReadInt32();
            AnswerIndex = BR.ReadInt32();
            ReturnFrames = BR.ReadInt32();
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(IsPromptAnswer);
            BW.Write(QuestionIndex);
            BW.Write(AnswerIndex);
            BW.Write(ReturnFrames);
        }

        public override SceneEvent Copy()
        {
            return new SceneAnswerTiming();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            List<SceneAnswer> ListAnswer = GetQuestionAnswers(Scene);
            ListAnswer[AnswerIndex].Moment = SceneAnswer.Moments.WhileSceneGoesOn;
            ListAnswer[AnswerIndex].ReturnFrames = ReturnFrames;
        }

        private List<SceneAnswer> GetQuestionAnswers(CinematicScene Scene)
        {
            if (IsPromptAnswer)
            {
                return Scene.GetPromptOnFrame(_Frame, QuestionIndex).ListAnswer;
            }

            return Scene.GetDialogueOnFrame(_Frame, QuestionIndex).ListAnswer;
        }

        #region Properties

        public override int Frame
        {
            get
            {
                return _Frame;
            }
            set
            {
                _Frame = value;
            }
        }

        #endregion
    }
}
