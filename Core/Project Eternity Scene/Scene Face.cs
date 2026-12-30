using System;
using System.ComponentModel;
using System.IO;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// The face a model takes from a frame on, whether it speaks or not: its expression, and where it looks. It keeps it until its next cue. A dialogue page said with an expression
    /// shows it over this face, until the next line of the model or its next cue.
    /// </summary>
    public sealed class SceneFace : SceneEvent
    {
        private int _Frame;
        private string _ModelName = string.Empty;
        private SceneDialoguePage.Expressions _Expression;
        private int _BlendFrames = 12;
        private float _ClosedBrows;
        private float _ClosedEyes;
        private float _ClosedMouth = 100;
        private bool _Blinks = true;
        private string _LookAtName = string.Empty;
        private int _LookAtNodeIndex = -1;
        private float _LookYaw;
        private float _LookPitch;
        private string _LookAtPosition = string.Empty;
        private float _HeadTurn;

        public SceneFace()
            : base("Face")
        {
        }

        /// <summary>
        /// How far the face is on its way to this one, that many frames after the cue: from 0 to 1 once it is there.
        /// </summary>
        public float GetPart(float ElapsedFrames)
        {
            if (ElapsedFrames >= BlendFrames)
            {
                return 1;
            }

            return SceneKeyEasing.GetProgress(SceneKeyEasing.Easings.EaseInOut, Math.Max(0, ElapsedFrames) / BlendFrames);
        }

        /// <summary>
        /// Whether the eyes look at something, and not only in front of the face.
        /// </summary>
        public bool LooksAtSomething()
        {
            return LookAtName.Length > 0 || LookAtPosition.Length > 0;
        }

        /// <summary>
        /// Whether the head turns or a point is looked at: a file stores it beside the cue.
        /// </summary>
        public bool HasLook()
        {
            return HeadTurn > 0 || LookAtPosition.Length > 0;
        }

        public override void Load(BinaryReader BR)
        {
            ModelName = BR.ReadString();
            Expression = Enum.Parse<SceneDialoguePage.Expressions>(BR.ReadString());
            BlendFrames = BR.ReadInt32();
            ClosedBrows = BR.ReadSingle();
            ClosedEyes = BR.ReadSingle();
            ClosedMouth = BR.ReadSingle();
            Blinks = BR.ReadBoolean();
            LookAtName = BR.ReadString();
            LookAtNodeIndex = BR.ReadInt32();
            LookYaw = BR.ReadSingle();
            LookPitch = BR.ReadSingle();
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(ModelName);
            BW.Write(Expression.ToString());
            BW.Write(BlendFrames);
            BW.Write(ClosedBrows);
            BW.Write(ClosedEyes);
            BW.Write(ClosedMouth);
            BW.Write(Blinks);
            BW.Write(LookAtName);
            BW.Write(LookAtNodeIndex);
            BW.Write(LookYaw);
            BW.Write(LookPitch);
        }

        /// <summary>
        /// The same cue on another frame.
        /// </summary>
        public SceneFace CopyTo(int NewFrame)
        {
            SceneFace MovedCue = new SceneFace();
            MovedCue.Frame = NewFrame;
            MovedCue.ModelName = ModelName;
            MovedCue.Expression = Expression;
            MovedCue.BlendFrames = BlendFrames;
            MovedCue.ClosedBrows = ClosedBrows;
            MovedCue.ClosedEyes = ClosedEyes;
            MovedCue.ClosedMouth = ClosedMouth;
            MovedCue.Blinks = Blinks;
            MovedCue.LookAtName = LookAtName;
            MovedCue.LookAtNodeIndex = LookAtNodeIndex;
            MovedCue.LookYaw = LookYaw;
            MovedCue.LookPitch = LookPitch;
            MovedCue.LookAtPosition = LookAtPosition;
            MovedCue.HeadTurn = HeadTurn;
            return MovedCue;
        }

        public override SceneEvent Copy()
        {
            return new SceneFace();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.ListFace.Add(this);
        }

        #region Properties

        [Category("Scene")]
        [Description("Frame from which the model takes this face.")]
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
        [Description("Stage model whose face moves.")]
        [DefaultValue("")]
        public string ModelName
        {
            get
            {
                return _ModelName;
            }
            set
            {
                _ModelName = value;
            }
        }

        [Category("Scene")]
        [Description("What the face shows, on a model whose face can move. The editor keeps faces still: use Show in game to see them.")]
        [DefaultValue(SceneDialoguePage.Expressions.Neutral)]
        public SceneDialoguePage.Expressions Expression
        {
            get
            {
                return _Expression;
            }
            set
            {
                _Expression = value;
            }
        }

        [Category("Scene")]
        [Description("Frames the face takes to change. 0 changes it at once.")]
        [DefaultValue(12)]
        public int BlendFrames
        {
            get
            {
                return _BlendFrames;
            }
            set
            {
                _BlendFrames = Math.Max(0, value);
            }
        }

        [Category("Details")]
        [Description("How far the brows come down, from 0 to 100.")]
        [DefaultValue(0f)]
        public float ClosedBrows
        {
            get
            {
                return _ClosedBrows;
            }
            set
            {
                _ClosedBrows = Math.Clamp(value, 0, 100);
            }
        }

        [Category("Details")]
        [Description("How far the eyes are closed, from 0 to 100.")]
        [DefaultValue(0f)]
        public float ClosedEyes
        {
            get
            {
                return _ClosedEyes;
            }
            set
            {
                _ClosedEyes = Math.Clamp(value, 0, 100);
            }
        }

        [Category("Details")]
        [Description("How far the mouth is closed while the model says nothing, from 0 to 100. A smile shows its teeth below 100.")]
        [DefaultValue(100f)]
        public float ClosedMouth
        {
            get
            {
                return _ClosedMouth;
            }
            set
            {
                _ClosedMouth = Math.Clamp(value, 0, 100);
            }
        }

        [Category("Details")]
        [Description("The eyes blink from time to time.")]
        [DefaultValue(true)]
        public bool Blinks
        {
            get
            {
                return _Blinks;
            }
            set
            {
                _Blinks = value;
            }
        }

        [Category("Eyes")]
        [Description("Stage model or camera the eyes look at. Empty: they look in front of the face.")]
        [DefaultValue("")]
        public string LookAtName
        {
            get
            {
                return _LookAtName;
            }
            set
            {
                _LookAtName = value;
            }
        }

        [Category("Eyes")]
        [Description("Zero-based glTF node of the model the eyes look at, such as its hand. Use -1 for its head.")]
        [DefaultValue(-1)]
        public int LookAtNodeIndex
        {
            get
            {
                return _LookAtNodeIndex;
            }
            set
            {
                _LookAtNodeIndex = value;
            }
        }

        [Category("Eyes")]
        [Description("Turns the eyes from there, in degrees. Above 0, the model looks to its left.")]
        [DefaultValue(0f)]
        public float LookYaw
        {
            get
            {
                return _LookYaw;
            }
            set
            {
                _LookYaw = value;
            }
        }

        [Category("Eyes")]
        [Description("Turns the eyes from there, in degrees. Above 0, the model looks up.")]
        [DefaultValue(0f)]
        public float LookPitch
        {
            get
            {
                return _LookPitch;
            }
            set
            {
                _LookPitch = value;
            }
        }

        [Category("Eyes")]
        [Description("Point the eyes look at, as X, Y, Z in the scene. With a model or a camera to look at, it is counted from there. Empty: no point.")]
        [DefaultValue("")]
        public string LookAtPosition
        {
            get
            {
                return _LookAtPosition;
            }
            set
            {
                _LookAtPosition = value;
            }
        }

        [Category("Eyes")]
        [Description("How much the head turns with the eyes toward what they look at, from 0 to 100. 0 only moves the eyes.")]
        [DefaultValue(0f)]
        public float HeadTurn
        {
            get
            {
                return _HeadTurn;
            }
            set
            {
                _HeadTurn = Math.Clamp(value, 0, 100);
            }
        }

        #endregion
    }
}
