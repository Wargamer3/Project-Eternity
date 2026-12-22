using System.ComponentModel;
using System.IO;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// Makes a stage model cast a shadow on the models that have none, until the model's next shadow cue. A model without a cue casts nothing.
    /// </summary>
    public sealed class SceneShadow : SceneEvent
    {
        private int _Frame;
        private string _ModelName = "";
        private bool _Enabled = true;
        private string _ShadowModelPath = "";
        private string _Direction = "";
        private float _Reach = 1f;
        private float _Darkness = 0.5f;

        public SceneShadow()
            : base("Shadow")
        {
        }

        public override void Load(BinaryReader BR)
        {
            ModelName = BR.ReadString();
            Enabled = BR.ReadBoolean();
            ShadowModelPath = BR.ReadString();
            Direction = BR.ReadString();
            Reach = BR.ReadSingle();
            Darkness = BR.ReadSingle();
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(ModelName);
            BW.Write(Enabled);
            BW.Write(ShadowModelPath);
            BW.Write(Direction);
            BW.Write(Reach);
            BW.Write(Darkness);
        }

        public override SceneEvent Copy()
        {
            return new SceneShadow();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.ListShadow.Add(this);
        }

        #region Properties

        [Category("Scene")]
        [Description("Frame at which this model's shadow changes.")]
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
        [Description("Name of the model in the Stage tab.")]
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
        [Description("Cast the shadow until the model's next shadow cue.")]
        [DefaultValue(true)]
        public bool Enabled
        {
            get
            {
                return _Enabled;
            }
            set
            {
                _Enabled = value;
            }
        }

        [Category("Shadow")]
        [Description("Simpler model that gives the shadow its shape, with the same clip names as the model. Leave empty to use the model itself.")]
        [DefaultValue("")]
        public string ShadowModelPath
        {
            get
            {
                return _ShadowModelPath;
            }
            set
            {
                _ShadowModelPath = string.Empty;
                if (value != null)
                {
                    _ShadowModelPath = value;
                }
            }
        }

        [Category("Shadow")]
        [Description("Direction toward the light as X, Y, Z. Leave empty to use the light of the model's lighting group.")]
        [DefaultValue("")]
        public string Direction
        {
            get
            {
                return _Direction;
            }
            set
            {
                _Direction = string.Empty;
                if (value != null)
                {
                    _Direction = value;
                }
            }
        }

        [Category("Shadow")]
        [Description("How far below the model's position the shadow goes, in scene units. It must pass the ground.")]
        [DefaultValue(1f)]
        public float Reach
        {
            get
            {
                return _Reach;
            }
            set
            {
                _Reach = value;
            }
        }

        [Category("Shadow")]
        [Description("How dark the shadow is, from 0 to 1.")]
        [DefaultValue(0.5f)]
        public float Darkness
        {
            get
            {
                return _Darkness;
            }
            set
            {
                _Darkness = value;
            }
        }

        #endregion
    }
}
