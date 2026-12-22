using System.ComponentModel;
using System.IO;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// Starts a new box on the editor's main timeline. It only names a part of the scene: playing the scene ignores it.
    /// </summary>
    public sealed class SceneSection : SceneEvent
    {
        private int _Frame;
        private string _Name;

        public SceneSection()
            : base("Section")
        {
            _Name = string.Empty;
        }

        public override void Load(BinaryReader BR)
        {
            Name = BR.ReadString();
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(Name);
        }

        public override SceneEvent Copy()
        {
            return new SceneSection();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.ListSection.Add(this);
        }

        #region Properties

        [Category("Scene")]
        [Description("Frame at which the box starts.")]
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
        [Description("Name shown on the box. Empty: the box has a number.")]
        [DefaultValue("")]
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

        #endregion
    }
}
