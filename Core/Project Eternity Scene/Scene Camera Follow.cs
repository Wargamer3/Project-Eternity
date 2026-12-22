using System.ComponentModel;
using System.IO;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// Makes a camera follow an object until the camera's next follow cue. A cue without an object gives the camera back to its own keys.
    /// </summary>
    public sealed class SceneCameraFollow : SceneEvent
    {
        private int _Frame;
        private string _CameraName = "Camera 1";
        private string _ObjectName = "";
        private bool _LookAtObject = true;
        private string _LookAtOffset = "0, 1, 0";
        private bool _MoveWithObject;
        private int _BlendFrames;

        public SceneCameraFollow()
            : base("CameraFollow")
        {
        }

        public override void Load(BinaryReader BR)
        {
            CameraName = BR.ReadString();
            ObjectName = BR.ReadString();
            LookAtObject = BR.ReadBoolean();
            LookAtOffset = BR.ReadString();
            MoveWithObject = BR.ReadBoolean();
            BlendFrames = BR.ReadInt32();
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(CameraName);
            BW.Write(ObjectName);
            BW.Write(LookAtObject);
            BW.Write(LookAtOffset);
            BW.Write(MoveWithObject);
            BW.Write(BlendFrames);
        }

        /// <summary>
        /// The same cue on another frame.
        /// </summary>
        public SceneCameraFollow CopyTo(int NewFrame)
        {
            SceneCameraFollow MovedCue = new SceneCameraFollow();
            MovedCue.Frame = NewFrame;
            MovedCue.CameraName = CameraName;
            MovedCue.ObjectName = ObjectName;
            MovedCue.LookAtObject = LookAtObject;
            MovedCue.LookAtOffset = LookAtOffset;
            MovedCue.MoveWithObject = MoveWithObject;
            MovedCue.BlendFrames = BlendFrames;
            return MovedCue;
        }

        public override SceneEvent Copy()
        {
            return new SceneCameraFollow();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.ListCameraFollow.Add(this);
        }

        #region Properties

        [Category("Scene")]
        [Description("Frame at which the camera starts following.")]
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
        [Description("Name of the camera that follows.")]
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

        [Category("Scene")]
        [Description("Name of the Stage model or .pea instance to follow. Leave empty to stop following.")]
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

        [Category("Scene")]
        [Description("Keep the camera aimed at the object.")]
        [DefaultValue(true)]
        public bool LookAtObject
        {
            get
            {
                return _LookAtObject;
            }
            set
            {
                _LookAtObject = value;
            }
        }

        [Category("Scene")]
        [Description("Point the camera aims at, as X, Y, Z from the object's position.")]
        [DefaultValue("0, 1, 0")]
        public string LookAtOffset
        {
            get
            {
                return _LookAtOffset;
            }
            set
            {
                _LookAtOffset = string.Empty;
                if (value != null)
                {
                    _LookAtOffset = value;
                }
            }
        }

        [Category("Scene")]
        [Description("Move the camera as much as the object moves from this frame on.")]
        [DefaultValue(false)]
        public bool MoveWithObject
        {
            get
            {
                return _MoveWithObject;
            }
            set
            {
                _MoveWithObject = value;
            }
        }

        [Category("Scene")]
        [Description("Frames the camera takes to go smoothly to the followed view.")]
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
