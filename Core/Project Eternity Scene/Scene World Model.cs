using System.ComponentModel;
using System.IO;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// A character of the game world used by the scene. The game lends its own model when it plays the scene in its world;
    /// the editor and a scene played alone show the preview model instead.
    /// </summary>
    public sealed class SceneWorldModel : SceneEvent
    {
        private int _Frame;
        private string _Name = "World Model";
        private string _WorldName = "";
        private string _IdleClip = "";
        private string _PreviewModelPath = "";
        private string _PreviewPosition = "0, 0, 0";
        private float _PreviewYaw = 0f;
        private float _PreviewScale = 1f;
        // The model that holds it when the scene starts, for a world that takes the models of the scene. The file doesn't have it.
        private string HolderName = "";
        private int HolderNodeIndex = -1;

        public SceneWorldModel()
            : base("WorldModel")
        {
        }

        public override void Load(BinaryReader BR)
        {
            Name = BR.ReadString();
            WorldName = BR.ReadString();
            IdleClip = BR.ReadString();
            PreviewModelPath = BR.ReadString();
            PreviewPosition = BR.ReadString();
            PreviewYaw = BR.ReadSingle();
            PreviewScale = BR.ReadSingle();
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(Name);
            BW.Write(WorldName);
            BW.Write(IdleClip);
            BW.Write(PreviewModelPath);
            BW.Write(PreviewPosition);
            BW.Write(PreviewYaw);
            BW.Write(PreviewScale);
        }

        public override SceneEvent Copy()
        {
            return new SceneWorldModel();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.ListWorldModel.Add(this);
        }

        public void SetHolder(string HolderName, int HolderNodeIndex)
        {
            this.HolderName = HolderName;
            this.HolderNodeIndex = HolderNodeIndex;
        }

        public SceneModel CreatePreviewPlacement()
        {
            SceneModel PreviewPlacement = new SceneModel();
            PreviewPlacement.Name = Name;
            PreviewPlacement.IdleClip = IdleClip;
            PreviewPlacement.ModelPath = PreviewModelPath;
            PreviewPlacement.PositionText = PreviewPosition;
            PreviewPlacement.Yaw = PreviewYaw;
            PreviewPlacement.Scale = PreviewScale;
            PreviewPlacement.ParentModelName = HolderName;
            PreviewPlacement.ParentNodeIndex = HolderNodeIndex;
            return PreviewPlacement;
        }

        #region Properties

        [Category("Scene")]
        [Description("Name used by the scene's position, rotation, clip and other keys.")]
        [DefaultValue("World Model")]
        public string Name
        {
            get
            {
                return _Name;
            }
            set
            {
                _Name = string.Empty;
                if (value != null)
                {
                    _Name = value;
                }
            }
        }

        [Category("Scene")]
        [Description("Name of the character in the game world. Leave empty for a model that only shows in the preview, such as the map.")]
        [DefaultValue("")]
        public string WorldName
        {
            get
            {
                return _WorldName;
            }
            set
            {
                _WorldName = string.Empty;
                if (value != null)
                {
                    _WorldName = value;
                }
            }
        }

        [Category("Scene")]
        [Description("Animation that loops outside motion cues. Leave empty to continue the one the character was playing.")]
        [DefaultValue("")]
        public string IdleClip
        {
            get
            {
                return _IdleClip;
            }
            set
            {
                _IdleClip = string.Empty;
                if (value != null)
                {
                    _IdleClip = value;
                }
            }
        }

        [Category("Preview")]
        [Description("Content-relative path to the model shown when no game world plays the scene.")]
        [DefaultValue("")]
        public string PreviewModelPath
        {
            get
            {
                return _PreviewModelPath;
            }
            set
            {
                _PreviewModelPath = string.Empty;
                if (value != null)
                {
                    _PreviewModelPath = value;
                }
            }
        }

        [Category("Preview")]
        [Description("Position of the preview model as X, Y, Z.")]
        [DefaultValue("0, 0, 0")]
        public string PreviewPosition
        {
            get
            {
                return _PreviewPosition;
            }
            set
            {
                _PreviewPosition = string.Empty;
                if (value != null)
                {
                    _PreviewPosition = value;
                }
            }
        }

        [Category("Preview")]
        [Description("Rotation of the preview model around the vertical axis, in degrees.")]
        [DefaultValue(0f)]
        public float PreviewYaw
        {
            get
            {
                return _PreviewYaw;
            }
            set
            {
                _PreviewYaw = value;
            }
        }

        [Category("Preview")]
        [Description("Uniform scale of the preview model.")]
        [DefaultValue(1f)]
        public float PreviewScale
        {
            get
            {
                return _PreviewScale;
            }
            set
            {
                _PreviewScale = value;
            }
        }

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
