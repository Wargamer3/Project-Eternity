using System.ComponentModel;
using System.IO;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// The texture that opens the mouth of a model while its material shows another one. A model has one for each expression it speaks with;
    /// its mouth then follows the voice or the text of every line it says, in the whole scene.
    /// </summary>
    public sealed class SceneMouthTexture : SceneEvent
    {
        private int _Frame;
        private string _ModelName;
        private string _Speaker;
        private string _Material;
        private string _ClosedTexture;
        private string _OpenTexture;

        public SceneMouthTexture()
            : base("MouthTexture")
        {
            _ModelName = string.Empty;
            _Speaker = string.Empty;
            _Material = string.Empty;
            _ClosedTexture = string.Empty;
            _OpenTexture = string.Empty;
        }

        public override void Load(BinaryReader BR)
        {
            ModelName = BR.ReadString();
            Speaker = BR.ReadString();
            Material = BR.ReadString();
            ClosedTexture = BR.ReadString();
            OpenTexture = BR.ReadString();
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(ModelName);
            BW.Write(Speaker);
            BW.Write(Material);
            BW.Write(ClosedTexture);
            BW.Write(OpenTexture);
        }

        public override SceneEvent Copy()
        {
            return new SceneMouthTexture();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.ListMouthTexture.Add(this);
        }

        #region Properties

        [Category("Scene")]
        [Description("Where the cue is kept on the timeline. It works in the whole scene.")]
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
        [Description("Stage model whose mouth moves.")]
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
        [Description("Speaker of the dialogue pages this model says. One mouth texture of the model is enough to name it. Empty: the name of the model.")]
        [DefaultValue("")]
        public string Speaker
        {
            get
            {
                return _Speaker;
            }
            set
            {
                _Speaker = string.Empty;
                if (value != null)
                {
                    _Speaker = value;
                }
            }
        }

        [Category("Scene")]
        [Description("GlTF material name or zero-based material index of the face.")]
        [DefaultValue("")]
        public string Material
        {
            get
            {
                return _Material;
            }
            set
            {
                _Material = string.Empty;
                if (value != null)
                {
                    _Material = value;
                }
            }
        }

        [Category("Scene")]
        [Description("Face texture with the mouth closed, as in the texture cues. Empty: the texture of the model itself.")]
        [DefaultValue("")]
        public string ClosedTexture
        {
            get
            {
                return _ClosedTexture;
            }
            set
            {
                _ClosedTexture = string.Empty;
                if (value != null)
                {
                    _ClosedTexture = value;
                }
            }
        }

        [Category("Scene")]
        [Description("Texture asset under Content, without extension, of the same face with the mouth open.")]
        [DefaultValue("")]
        public string OpenTexture
        {
            get
            {
                return _OpenTexture;
            }
            set
            {
                _OpenTexture = string.Empty;
                if (value != null)
                {
                    _OpenTexture = value;
                }
            }
        }

        #endregion
    }
}
