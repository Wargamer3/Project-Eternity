using System.ComponentModel;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// Tilts a camera sideways.
    /// </summary>
    public sealed class SceneCameraRoll : SceneCameraValueKey
    {
        private int _Frame;
        private string _CameraName = "Camera 1";
        private float _Roll;
        private bool _Cut;

        public SceneCameraRoll()
            : base("CameraRoll")
        {
        }

        public override float GetValue()
        {
            return _Roll;
        }

        public override Vector4 SamplePose(SceneMotion Motion, float StoryFrame)
        {
            return new Vector4(Motion.GetCameraRoll(_CameraName, StoryFrame), 0, 0, 0);
        }

        public override SceneMovingKey CreateKeyTo(Vector4 Pose)
        {
            SceneCameraRoll CreatedKey = new SceneCameraRoll();
            CreatedKey.CameraName = _CameraName;
            CreatedKey.Roll = Pose.X;
            return CreatedKey;
        }

        public override void Load(BinaryReader BR)
        {
            CameraName = BR.ReadString();
            Roll = BR.ReadSingle();
            Cut = BR.ReadBoolean();
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(CameraName);
            BW.Write(Roll);
            BW.Write(Cut);
        }

        public override SceneEvent Copy()
        {
            return new SceneCameraRoll();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.ListCameraRoll.Add(this);
        }

        #region Properties

        [Category("Scene")]
        [Description("Frame at which the camera reaches this tilt.")]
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
        [Description("Name of the camera this key tilts.")]
        [DefaultValue("Camera 1")]
        public override string CameraName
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
        [Description("Sideways tilt in degrees. A positive value tilts the camera to its right.")]
        [DefaultValue(0f)]
        public float Roll
        {
            get
            {
                return _Roll;
            }
            set
            {
                _Roll = value;
            }
        }

        [Category("Scene")]
        [Description("Set the tilt immediately instead of turning from the previous key.")]
        [DefaultValue(false)]
        public override bool Cut
        {
            get
            {
                return _Cut;
            }
            set
            {
                _Cut = value;
            }
        }

        #endregion
    }
}
