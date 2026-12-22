using System.ComponentModel;
using System.IO;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// Opens or closes the mouth of a model until its next key. A dialogue page with keys for a model follows them instead of its voice or text.
    /// On the scene's own timeline, the last key gives the mouth back to the dialogues.
    /// </summary>
    public sealed class SceneMouthKey : SceneEvent
    {
        private int _Frame;
        private string _ModelName;
        private bool _Open;

        public SceneMouthKey()
            : base("MouthKey")
        {
            _ModelName = string.Empty;
            _Open = true;
        }

        public override void Load(BinaryReader BR)
        {
            ModelName = BR.ReadString();
            Open = BR.ReadBoolean();
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(ModelName);
            BW.Write(Open);
        }

        public override SceneEvent Copy()
        {
            return new SceneMouthKey();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.ListMouthKey.Add(this);
        }

        #region Properties

        [Category("Scene")]
        [Description("Frame at which the mouth opens or closes.")]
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
        [Description("Stage model whose mouth moves. It needs a mouth texture.")]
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
        [Description("Open the mouth from this frame. Off closes it.")]
        [DefaultValue(true)]
        public bool Open
        {
            get
            {
                return _Open;
            }
            set
            {
                _Open = value;
            }
        }

        #endregion
    }
}
