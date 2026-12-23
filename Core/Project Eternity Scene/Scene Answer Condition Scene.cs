using System.IO;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// The scene whose answer a condition asks for as a scene file stores it, on the frame of the conditional answer and after it.
    /// Conditions on an answer of their own scene don't have one.
    /// </summary>
    public sealed class SceneAnswerConditionScene : SceneEvent
    {
        private int _Frame;
        // The dialogue's place among those of its frame, and the answer's among those of its dialogue.
        private int DialogueIndex;
        private int AnswerIndex;
        private string ConditionScene;

        public SceneAnswerConditionScene()
            : this(0, 0, 0, string.Empty)
        {
        }

        public SceneAnswerConditionScene(int Frame, int DialogueIndex, int AnswerIndex, string ConditionScene)
            : base("AnswerConditionScene")
        {
            _Frame = Frame;
            this.DialogueIndex = DialogueIndex;
            this.AnswerIndex = AnswerIndex;
            this.ConditionScene = ConditionScene;
        }

        public override void Load(BinaryReader BR)
        {
            DialogueIndex = BR.ReadInt32();
            AnswerIndex = BR.ReadInt32();
            ConditionScene = BR.ReadString();
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(DialogueIndex);
            BW.Write(AnswerIndex);
            BW.Write(ConditionScene);
        }

        public override SceneEvent Copy()
        {
            return new SceneAnswerConditionScene();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.GetDialogueOnFrame(_Frame, DialogueIndex).ListAnswer[AnswerIndex].ConditionScene = ConditionScene;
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
