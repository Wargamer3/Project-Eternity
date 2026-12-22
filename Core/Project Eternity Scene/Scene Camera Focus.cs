using System.ComponentModel;
using System.IO;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// Sets what a camera shows sharp until the camera's next focus cue: the rest is blurred by its distance from it. A camera without a cue shows everything sharp.
    /// </summary>
    public sealed class SceneCameraFocus : SceneEvent
    {
        private int _Frame;
        private string _CameraName = "Camera 1";
        private string _ObjectName = "";
        private string _FocusOffset = "0, 1, 0";
        private float _FocusDistance = 5;
        private float _SharpDepth = 0.5f;
        private float _Blur = 1.5f;
        private int _BlendFrames;

        public SceneCameraFocus()
            : base("CameraFocus")
        {
        }

        public override void Load(BinaryReader BR)
        {
            CameraName = BR.ReadString();
            ObjectName = BR.ReadString();
            FocusOffset = BR.ReadString();
            FocusDistance = BR.ReadSingle();
            SharpDepth = BR.ReadSingle();
            Blur = BR.ReadSingle();
            BlendFrames = BR.ReadInt32();
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(CameraName);
            BW.Write(ObjectName);
            BW.Write(FocusOffset);
            BW.Write(FocusDistance);
            BW.Write(SharpDepth);
            BW.Write(Blur);
            BW.Write(BlendFrames);
        }

        /// <summary>
        /// The same cue on another frame.
        /// </summary>
        public SceneCameraFocus CopyTo(int NewFrame)
        {
            SceneCameraFocus MovedCue = new SceneCameraFocus();
            MovedCue.Frame = NewFrame;
            MovedCue.CameraName = CameraName;
            MovedCue.ObjectName = ObjectName;
            MovedCue.FocusOffset = FocusOffset;
            MovedCue.FocusDistance = FocusDistance;
            MovedCue.SharpDepth = SharpDepth;
            MovedCue.Blur = Blur;
            MovedCue.BlendFrames = BlendFrames;
            return MovedCue;
        }

        public override SceneEvent Copy()
        {
            return new SceneCameraFocus();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.ListCameraFocus.Add(this);
        }

        #region Properties

        [Category("Scene")]
        [Description("Frame at which the focus starts changing.")]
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
        [Description("Name of the camera that focuses.")]
        [DefaultValue("Camera 1")]
        public string CameraName
        {
            get
            {
                return _CameraName;
            }
            set
            {
                _CameraName = string.Empty;
                if (value != null)
                {
                    _CameraName = value;
                }
            }
        }

        [Category("Focus")]
        [Description("Name of the Stage model or .pea instance to keep sharp, even when it or the camera moves. Leave empty to use FocusDistance.")]
        [DefaultValue("")]
        public string ObjectName
        {
            get
            {
                return _ObjectName;
            }
            set
            {
                _ObjectName = string.Empty;
                if (value != null)
                {
                    _ObjectName = value;
                }
            }
        }

        [Category("Focus")]
        [Description("Point of the object to focus on, as X, Y, Z from the object's position.")]
        [DefaultValue("0, 1, 0")]
        public string FocusOffset
        {
            get
            {
                return _FocusOffset;
            }
            set
            {
                _FocusOffset = string.Empty;
                if (value != null)
                {
                    _FocusOffset = value;
                }
            }
        }

        [Category("Focus")]
        [Description("Distance from the camera to what is sharp, in scene units. Only used without an object.")]
        [DefaultValue(5f)]
        public float FocusDistance
        {
            get
            {
                return _FocusDistance;
            }
            set
            {
                _FocusDistance = value;
            }
        }

        [Category("Focus")]
        [Description("How far everything stays fully sharp in front of the focus and behind it, in scene units.")]
        [DefaultValue(0.5f)]
        public float SharpDepth
        {
            get
            {
                return _SharpDepth;
            }
            set
            {
                _SharpDepth = value;
            }
        }

        [Category("Focus")]
        [Description("Size of the blur far behind the focus, in percent of the picture's height. 0 shows everything sharp.")]
        [DefaultValue(1.5f)]
        public float Blur
        {
            get
            {
                return _Blur;
            }
            set
            {
                _Blur = value;
            }
        }

        [Category("Scene")]
        [Description("Frames the camera takes to go smoothly from the previous focus to this one.")]
        [DefaultValue(0)]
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

        #endregion
    }
}
