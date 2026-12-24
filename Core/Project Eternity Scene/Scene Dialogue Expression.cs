using System;
using System.IO;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// The face the speaker of one dialogue page has as a scene file stores it, on the frame of its dialogue and after it.
    /// Pages said with a neutral face don't have one.
    /// </summary>
    public sealed class SceneDialogueExpression : SceneEvent
    {
        private int _Frame;
        // The dialogue's place among those of its frame.
        private int DialogueIndex;
        private int PageIndex;
        private SceneDialoguePage.Expressions Expression;

        public SceneDialogueExpression()
            : this(0, 0, 0, SceneDialoguePage.Expressions.Neutral)
        {
        }

        public SceneDialogueExpression(int Frame, int DialogueIndex, int PageIndex, SceneDialoguePage.Expressions Expression)
            : base("DialogueExpression")
        {
            _Frame = Frame;
            this.DialogueIndex = DialogueIndex;
            this.PageIndex = PageIndex;
            this.Expression = Expression;
        }

        public override void Load(BinaryReader BR)
        {
            DialogueIndex = BR.ReadInt32();
            PageIndex = BR.ReadInt32();
            Expression = Enum.Parse<SceneDialoguePage.Expressions>(BR.ReadString());
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(DialogueIndex);
            BW.Write(PageIndex);
            BW.Write(Expression.ToString());
        }

        public override SceneEvent Copy()
        {
            return new SceneDialogueExpression();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.GetDialogueOnFrame(_Frame, DialogueIndex).ListPage[PageIndex].Expression = Expression;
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
