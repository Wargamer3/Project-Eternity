using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// Gives an object to a model that holds it from a frame on, or lets it go. It says where the object is on its holder, or in the scene once it is let go:
    /// the object jumps there, and its next keys move it from there, in the same space.
    /// </summary>
    public sealed class SceneAttachment : SceneEvent
    {
        private int _Frame;
        private string _HolderName = "";
        private int _HolderNodeIndex = -1;
        // Where the object is from that frame on, as the keys that take it there.
        private readonly ScenePositionKey PositionKey;
        private readonly SceneRotation RotationKey;
        private readonly SceneScaleKey ScaleKey;

        public SceneAttachment()
            : base("Attachment")
        {
            PositionKey = new ScenePositionKey();
            PositionKey.Cut = true;
            RotationKey = new SceneRotation();
            RotationKey.Cut = true;
            ScaleKey = new SceneScaleKey();
            ScaleKey.Cut = true;
            SetPlace(Vector3.Zero, Quaternion.Identity, Vector3.One);
        }

        public override void Load(BinaryReader BR)
        {
            ObjectName = BR.ReadString();
            HolderName = BR.ReadString();
            HolderNodeIndex = BR.ReadInt32();
            Position = BR.ReadString();
            Yaw = BR.ReadSingle();
            Pitch = BR.ReadSingle();
            Roll = BR.ReadSingle();
            Scale = BR.ReadString();
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(ObjectName);
            BW.Write(HolderName);
            BW.Write(HolderNodeIndex);
            BW.Write(Position);
            BW.Write(Yaw);
            BW.Write(Pitch);
            BW.Write(Roll);
            BW.Write(Scale);
        }

        /// <summary>
        /// The same cue on another frame.
        /// </summary>
        public SceneAttachment CopyTo(int NewFrame)
        {
            SceneAttachment MovedCue = new SceneAttachment();
            MovedCue.Frame = NewFrame;
            MovedCue.ObjectName = ObjectName;
            MovedCue.HolderName = HolderName;
            MovedCue.HolderNodeIndex = HolderNodeIndex;
            MovedCue.Position = Position;
            MovedCue.Yaw = Yaw;
            MovedCue.Pitch = Pitch;
            MovedCue.Roll = Roll;
            MovedCue.Scale = Scale;
            return MovedCue;
        }

        public override SceneEvent Copy()
        {
            return new SceneAttachment();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.ListAttachment.Add(this);
        }

        /// <summary>
        /// The keys that put the object in its place.
        /// </summary>
        public List<SceneMovingKey> GetKeys()
        {
            List<SceneMovingKey> ListKey = new List<SceneMovingKey>();
            ListKey.Add(PositionKey);
            ListKey.Add(ScaleKey);
            ListKey.Add(RotationKey);
            return ListKey;
        }

        public ScenePositionKey GetPositionKey()
        {
            return PositionKey;
        }

        public SceneRotation GetRotationKey()
        {
            return RotationKey;
        }

        public SceneScaleKey GetScaleKey()
        {
            return ScaleKey;
        }

        public void SetPlace(Vector3 PlacePosition, Quaternion PlaceRotation, Vector3 PlaceScale)
        {
            Position = CinematicScene.WriteVector(PlacePosition);
            Scale = CinematicScene.WriteVector(PlaceScale);
            RotationKey.SetOrientation(PlaceRotation);
        }

        #region Properties

        [Category("Scene")]
        [Description("Frame from which the object is held, or let go.")]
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
                PositionKey.Frame = value;
                RotationKey.Frame = value;
                ScaleKey.Frame = value;
            }
        }

        [Category("Scene")]
        [Description("Name of the Stage model that is held or let go.")]
        [DefaultValue("")]
        public string ObjectName
        {
            get
            {
                return PositionKey.ObjectName;
            }
            set
            {
                PositionKey.ObjectName = value;
                RotationKey.ObjectName = value;
                ScaleKey.ObjectName = value;
            }
        }

        [Category("Scene")]
        [Description("Name of the Stage model that holds the object from this frame on. Empty: the object is let go.")]
        [DefaultValue("")]
        public string HolderName
        {
            get
            {
                return _HolderName;
            }
            set
            {
                _HolderName = string.Empty;
                if (value != null)
                {
                    _HolderName = value;
                }
            }
        }

        [Category("Scene")]
        [Description("Zero-based glTF node of the holder the object follows, such as its hand. Use -1 for the origin of the holder.")]
        [DefaultValue(-1)]
        public int HolderNodeIndex
        {
            get
            {
                return _HolderNodeIndex;
            }
            set
            {
                _HolderNodeIndex = value;
            }
        }

        [Category("Place")]
        [Description("Where the object is from this frame on, as X, Y, Z: on the node that holds it, or in the scene once it is let go.")]
        [DefaultValue("0, 0, 0")]
        public string Position
        {
            get
            {
                return PositionKey.Coordinates;
            }
            set
            {
                PositionKey.Coordinates = value;
            }
        }

        [Category("Place")]
        [Description("Turn left or right on its holder, in degrees.")]
        [DefaultValue(0f)]
        public float Yaw
        {
            get
            {
                return RotationKey.Yaw;
            }
            set
            {
                RotationKey.Yaw = value;
            }
        }

        [Category("Place")]
        [Description("Tilt forward or back on its holder, in degrees.")]
        [DefaultValue(0f)]
        public float Pitch
        {
            get
            {
                return RotationKey.Pitch;
            }
            set
            {
                RotationKey.Pitch = value;
            }
        }

        [Category("Place")]
        [Description("Tilt sideways on its holder, in degrees.")]
        [DefaultValue(0f)]
        public float Roll
        {
            get
            {
                return RotationKey.Roll;
            }
            set
            {
                RotationKey.Roll = value;
            }
        }

        [Category("Place")]
        [Description("Scale on its holder, as X, Y, Z.")]
        [DefaultValue("1, 1, 1")]
        public string Scale
        {
            get
            {
                return ScaleKey.Coordinates;
            }
            set
            {
                ScaleKey.Coordinates = value;
            }
        }

        #endregion
    }
}
