using System.ComponentModel;
using System.IO;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// How one model clip plays as a scene file stores it, on the frame of its clip and after it. Clips playing from their start at their normal speed don't have one.
    /// </summary>
    public sealed class SceneClipTiming : SceneEvent
    {
        private int _Frame;
        // The clip's place among those of its frame.
        private int ClipIndex;
        private float Speed;
        private float ClipStartFrame;
        private bool HoldDuringBlend;

        public SceneClipTiming()
            : this(0, 0, 1, 0, false)
        {
        }

        public SceneClipTiming(int Frame, int ClipIndex, float Speed, float ClipStartFrame, bool HoldDuringBlend)
            : base("ClipTiming")
        {
            _Frame = Frame;
            this.ClipIndex = ClipIndex;
            this.Speed = Speed;
            this.ClipStartFrame = ClipStartFrame;
            this.HoldDuringBlend = HoldDuringBlend;
        }

        public override void Load(BinaryReader BR)
        {
            ClipIndex = BR.ReadInt32();
            Speed = BR.ReadSingle();
            ClipStartFrame = BR.ReadSingle();
            HoldDuringBlend = BR.ReadBoolean();
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(ClipIndex);
            BW.Write(Speed);
            BW.Write(ClipStartFrame);
            BW.Write(HoldDuringBlend);
        }

        public override SceneEvent Copy()
        {
            return new SceneClipTiming();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            SceneModelClip TimedClip = Scene.GetModelClipOnFrame(_Frame, ClipIndex);
            TimedClip.Speed = Speed;
            TimedClip.ClipStartFrame = ClipStartFrame;
            TimedClip.HoldDuringBlend = HoldDuringBlend;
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
