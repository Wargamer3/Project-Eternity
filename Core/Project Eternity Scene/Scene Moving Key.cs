using System;
using System.ComponentModel;
using System.Globalization;
using Microsoft.Xna.Framework;
using ProjectEternity.GameScreens.AnimationScreen;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// A key the scene moves toward from the key before it.
    /// </summary>
    public abstract class SceneMovingKey : SceneEvent
    {
        private SceneKeyEasing.Easings _Easing;
        private string _ArrivalSpeed;
        private string _DepartureSpeed;

        protected SceneMovingKey(string SceneEventType)
            : base(SceneEventType)
        {
            _ArrivalSpeed = string.Empty;
            _DepartureSpeed = string.Empty;
        }

        public abstract bool Cut { get; set; }

        /// <summary>
        /// The name of the object or camera the key moves.
        /// </summary>
        public abstract string GetMovedName();

        /// <summary>
        /// Where that object or camera is on a story frame. Its numbers are NaN while the scene doesn't say it: nothing has moved a character of the world yet.
        /// </summary>
        public abstract Vector4 SamplePose(SceneMotion Motion, float StoryFrame);

        /// <summary>
        /// A new key that moves the same object or camera to a pose.
        /// </summary>
        public abstract SceneMovingKey CreateKeyTo(Vector4 Pose);

        /// <summary>
        /// What changes from one pose to another, in the unit of the key's speeds.
        /// </summary>
        public abstract Vector3 GetChange(Vector4 StartPose, Vector4 EndPose);

        /// <summary>
        /// Whether the movement that ends on this key follows a curve that depends on the keys around it.
        /// </summary>
        public bool ArrivesSmoothly()
        {
            return _Easing == SceneKeyEasing.Easings.Smooth && !Cut;
        }

        /// <summary>
        /// The speed per frame of a smooth movement when it reaches this key, or the one the movements around it give when the key doesn't set it.
        /// </summary>
        public Vector3 GetArrivalSpeed(Vector3 PassingSpeed)
        {
            return ReadSpeed(_ArrivalSpeed, ReadSpeed(_DepartureSpeed, PassingSpeed));
        }

        /// <summary>
        /// The speed per frame of a smooth movement when it leaves this key, or the one the movements around it give when the key doesn't set it.
        /// </summary>
        public Vector3 GetDepartureSpeed(Vector3 PassingSpeed)
        {
            return ReadSpeed(_DepartureSpeed, ReadSpeed(_ArrivalSpeed, PassingSpeed));
        }

        private static Vector3 ReadSpeed(string SpeedPerSecond, Vector3 DefaultSpeed)
        {
            if (SpeedPerSecond.Length == 0)
            {
                return DefaultSpeed;
            }

            float[] ArraySpeed = new float[3];
            string[] ArrayComponent = SpeedPerSecond.Split(',');
            for (int C = 0; C < ArrayComponent.Length; C++)
            {
                if (C == ArraySpeed.Length || !float.TryParse(ArrayComponent[C], NumberStyles.Float, CultureInfo.InvariantCulture, out ArraySpeed[C]))
                {
                    return DefaultSpeed;
                }
            }

            return new Vector3(ArraySpeed[0], ArraySpeed[1], ArraySpeed[2]) / Convert.ToSingle(Timeline.FramesPerSeconds);
        }

        /// <summary>
        /// A speed per frame as the keys store it.
        /// </summary>
        public static string WriteSpeed(Vector3 SpeedPerFrame)
        {
            return CinematicScene.WriteVector(SpeedPerFrame * Convert.ToSingle(Timeline.FramesPerSeconds));
        }

        #region Properties

        [Category("Scene")]
        [Description("How the movement that ends on this key speeds up and slows down. Smooth follows a curve through the keys without stopping on them.")]
        [DefaultValue(SceneKeyEasing.Easings.Linear)]
        public SceneKeyEasing.Easings Easing
        {
            get
            {
                return _Easing;
            }
            set
            {
                _Easing = value;
            }
        }

        [Category("Smooth movement")]
        [Description("Speed per second when a smooth movement reaches this key: X, Y, Z, or one number for a lens or a roll. Empty: the departure speed, or the one the keys around give.")]
        [DefaultValue("")]
        public string ArrivalSpeed
        {
            get
            {
                return _ArrivalSpeed;
            }
            set
            {
                _ArrivalSpeed = string.Empty;
                if (value != null)
                {
                    _ArrivalSpeed = value;
                }
            }
        }

        [Category("Smooth movement")]
        [Description("Speed per second when a smooth movement leaves this key: X, Y, Z, or one number for a lens or a roll. Empty: the arrival speed, or the one the keys around give.")]
        [DefaultValue("")]
        public string DepartureSpeed
        {
            get
            {
                return _DepartureSpeed;
            }
            set
            {
                _DepartureSpeed = string.Empty;
                if (value != null)
                {
                    _DepartureSpeed = value;
                }
            }
        }

        #endregion
    }

    /// <summary>
    /// A key for one number of a camera, such as its field of view.
    /// </summary>
    public abstract class SceneCameraValueKey : SceneMovingKey
    {
        protected SceneCameraValueKey(string SceneEventType)
            : base(SceneEventType)
        {
        }

        public abstract string CameraName { get; set; }

        public abstract float GetValue();

        public override string GetMovedName()
        {
            return CameraName;
        }

        public override Vector3 GetChange(Vector4 StartPose, Vector4 EndPose)
        {
            return new Vector3(EndPose.X - StartPose.X, 0, 0);
        }
    }
}
