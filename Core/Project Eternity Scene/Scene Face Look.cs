using System.ComponentModel;
using System.IO;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// What a face cue looks at besides a model, and how much the head turns with it, as a scene file stores it: on the frame of its cue and after it. Cues that only move the eyes
    /// don't have one.
    /// </summary>
    public sealed class SceneFaceLook : SceneEvent
    {
        private int _Frame;
        // The cue's place among those of its frame.
        private int FaceIndex;
        private string LookAtPosition;
        private float HeadTurn;

        public SceneFaceLook()
            : this(0, 0, string.Empty, 0)
        {
        }

        public SceneFaceLook(int Frame, int FaceIndex, string LookAtPosition, float HeadTurn)
            : base("FaceLook")
        {
            _Frame = Frame;
            this.FaceIndex = FaceIndex;
            this.LookAtPosition = LookAtPosition;
            this.HeadTurn = HeadTurn;
        }

        public override void Load(BinaryReader BR)
        {
            FaceIndex = BR.ReadInt32();
            LookAtPosition = BR.ReadString();
            HeadTurn = BR.ReadSingle();
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(FaceIndex);
            BW.Write(LookAtPosition);
            BW.Write(HeadTurn);
        }

        public override SceneEvent Copy()
        {
            return new SceneFaceLook();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            SceneFace FaceCue = Scene.GetFaceOnFrame(_Frame, FaceIndex);
            FaceCue.LookAtPosition = LookAtPosition;
            FaceCue.HeadTurn = HeadTurn;
        }

        #region Properties

        [Browsable(false)]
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
