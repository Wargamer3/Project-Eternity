using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// Plays a second animation on a part of a model, over the clip it plays: a character waves while walking.
    /// Gestures of different parts play together; on the same part, the one that starts last covers the others.
    /// </summary>
    public sealed class SceneGesture : SceneEvent
    {
        private int _Frame;
        private int _Duration;
        private string _ModelName = string.Empty;
        private string _Bones = string.Empty;
        private string _Clip = string.Empty;
        private int _BlendFrames = 10;
        private bool _Loop;
        private float _Speed = 1;
        private float _ClipStartFrame;

        public SceneGesture()
            : base("Gesture")
        {
        }

        /// <summary>
        /// The bones the gesture moves with everything attached to them; none for the whole body.
        /// </summary>
        public List<string> GetBoneNames()
        {
            List<string> ListBoneName = new List<string>();
            foreach (string BoneName in Bones.Split(','))
            {
                if (BoneName.Trim().Length > 0)
                {
                    ListBoneName.Add(BoneName.Trim());
                }
            }

            return ListBoneName;
        }

        /// <summary>
        /// The frames the gesture lasts, from the length of its animation.
        /// </summary>
        public float GetLength(float ClipFrames)
        {
            if (Duration > 0)
            {
                return Duration;
            }

            if (Loop || Speed <= 0)
            {
                return float.PositiveInfinity;
            }

            return Math.Max(0, ClipFrames - ClipStartFrame) / Speed;
        }

        /// <summary>
        /// How much of the gesture shows once that many frames have passed since the cue: from 0 for none of it to 1 for the gesture alone.
        /// </summary>
        public float GetWeight(float ElapsedFrames, float ClipFrames)
        {
            float RemainingFrames = GetLength(ClipFrames) - ElapsedFrames;
            if (ElapsedFrames < 0 || RemainingFrames <= 0)
            {
                return 0;
            }

            float BlendedFrames = Math.Min(ElapsedFrames, RemainingFrames);
            if (BlendedFrames >= BlendFrames)
            {
                return 1;
            }

            return SceneKeyEasing.GetProgress(SceneKeyEasing.Easings.EaseInOut, BlendedFrames / BlendFrames);
        }

        /// <summary>
        /// The frame of the animation, at its normal speed, shown once that many frames have passed since the cue.
        /// </summary>
        public float GetClipFrame(float ElapsedFrames)
        {
            return Math.Max(0, ClipStartFrame + ElapsedFrames * Speed);
        }

        public override void Load(BinaryReader BR)
        {
            Duration = BR.ReadInt32();
            ModelName = BR.ReadString();
            Bones = BR.ReadString();
            Clip = BR.ReadString();
            BlendFrames = BR.ReadInt32();
            Loop = BR.ReadBoolean();
            Speed = BR.ReadSingle();
            ClipStartFrame = BR.ReadSingle();
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(Duration);
            BW.Write(ModelName);
            BW.Write(Bones);
            BW.Write(Clip);
            BW.Write(BlendFrames);
            BW.Write(Loop);
            BW.Write(Speed);
            BW.Write(ClipStartFrame);
        }

        /// <summary>
        /// The same cue on another frame.
        /// </summary>
        public SceneGesture CopyTo(int NewFrame)
        {
            SceneGesture MovedCue = new SceneGesture();
            MovedCue.Frame = NewFrame;
            MovedCue.Duration = Duration;
            MovedCue.ModelName = ModelName;
            MovedCue.Bones = Bones;
            MovedCue.Clip = Clip;
            MovedCue.BlendFrames = BlendFrames;
            MovedCue.Loop = Loop;
            MovedCue.Speed = Speed;
            MovedCue.ClipStartFrame = ClipStartFrame;
            return MovedCue;
        }

        public override SceneEvent Copy()
        {
            return new SceneGesture();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.ListGesture.Add(this);
        }

        #region Properties

        [Category("Scene")]
        [Description("Frame where the gesture begins.")]
        [DefaultValue(0)]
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

        [Category("Scene")]
        [Description("Frames the gesture lasts. 0 plays the animation once, or until the end of the scene when it repeats.")]
        [DefaultValue(0)]
        public int Duration
        {
            get
            {
                return _Duration;
            }
            set
            {
                _Duration = value;
            }
        }

        [Category("Scene")]
        [Description("Name of the model placed on the Stage track.")]
        [DefaultValue("")]
        public string ModelName
        {
            get
            {
                return _ModelName;
            }
            set
            {
                _ModelName = string.Empty;
                if (value != null)
                {
                    _ModelName = value;
                }
            }
        }

        [Category("Scene")]
        [Description("Bones that start the parts of the body making the gesture, separated by commas: each one moves with everything attached to it. Leave empty for the whole body.")]
        [DefaultValue("")]
        public string Bones
        {
            get
            {
                return _Bones;
            }
            set
            {
                _Bones = string.Empty;
                if (value != null)
                {
                    _Bones = value;
                }
            }
        }

        [Category("Scene")]
        [Description("Animation of the model the gesture is taken from.")]
        [DefaultValue("")]
        public string Clip
        {
            get
            {
                return _Clip;
            }
            set
            {
                _Clip = string.Empty;
                if (value != null)
                {
                    _Clip = value;
                }
            }
        }

        [Category("Scene")]
        [Description("Frames the gesture takes to blend in, and to blend out before its end.")]
        [DefaultValue(10)]
        public int BlendFrames
        {
            get
            {
                return _BlendFrames;
            }
            set
            {
                _BlendFrames = value;
            }
        }

        [Category("Scene")]
        [Description("Repeat the animation. One that does not repeat holds its final pose until the gesture ends.")]
        [DefaultValue(false)]
        public bool Loop
        {
            get
            {
                return _Loop;
            }
            set
            {
                _Loop = value;
            }
        }

        [Category("Scene")]
        [Description("How fast the animation plays. 1 is its normal speed, 0.5 plays it at half speed and 0 holds its first pose.")]
        [DefaultValue(1f)]
        public float Speed
        {
            get
            {
                return _Speed;
            }
            set
            {
                _Speed = value;
            }
        }

        [Category("Scene")]
        [Description("Frame of the animation the gesture starts from.")]
        [DefaultValue(0f)]
        public float ClipStartFrame
        {
            get
            {
                return _ClipStartFrame;
            }
            set
            {
                _ClipStartFrame = value;
            }
        }

        #endregion
    }
}
