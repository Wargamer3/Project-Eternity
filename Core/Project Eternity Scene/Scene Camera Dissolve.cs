using System.IO;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// How long the previous camera takes to fade out over a camera change, as a scene file stores it: on the frame of the change and after it. A change that cuts straight
    /// to its camera doesn't have one.
    /// </summary>
    public sealed class SceneCameraDissolve : SceneEvent
    {
        private int _Frame;
        // The change's place among those of its frame.
        private int CutIndex;
        private int DissolveFrames;

        public SceneCameraDissolve()
            : base("CameraDissolve")
        {
        }

        public SceneCameraDissolve(int Frame, int CutIndex, int DissolveFrames)
            : this()
        {
            _Frame = Frame;
            this.CutIndex = CutIndex;
            this.DissolveFrames = DissolveFrames;
        }

        public override void Load(BinaryReader BR)
        {
            CutIndex = BR.ReadInt32();
            DissolveFrames = BR.ReadInt32();
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(CutIndex);
            BW.Write(DissolveFrames);
        }

        public override SceneEvent Copy()
        {
            return new SceneCameraDissolve();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            int FrameCutCount = 0;
            foreach (SceneCameraCut CameraCut in Scene.ListCameraCut)
            {
                if (CameraCut.Frame != _Frame)
                {
                    continue;
                }

                if (FrameCutCount == CutIndex)
                {
                    CameraCut.DissolveFrames = DissolveFrames;
                    return;
                }

                FrameCutCount++;
            }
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
