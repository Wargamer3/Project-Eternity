using System.IO;
using System.ComponentModel;
using ProjectEternity.GameScreens.AnimationScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>One page of a map script's dialogue: its text, the speaker's portrait animation and an optional voice.</summary>
    public sealed class MapDialoguePage
    {
        private string _Text;
        private string _PortraitAnimationPath;
        private string _VoicePath;

        public MapDialoguePage()
        {
            _Text = string.Empty;
            _PortraitAnimationPath = string.Empty;
            _VoicePath = string.Empty;
        }

        public MapDialoguePage(BinaryReader BR)
        {
            _Text = BR.ReadString();
            _PortraitAnimationPath = BR.ReadString();
            _VoicePath = BR.ReadString();
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(_Text);
            BW.Write(_PortraitAnimationPath);
            BW.Write(_VoicePath);
        }

        public CharacterQuote GetQuote()
        {
            CharacterQuote PageQuote = new CharacterQuote(_Text);
            PageQuote.AnimationPath = _PortraitAnimationPath;
            PageQuote.VoicePath = _VoicePath;
            return PageQuote;
        }

        public override string ToString()
        {
            return _Text;
        }

        #region Properties

        [Category("Page")]
        [Description("Text of the page. The dialogue box wraps it to its width.")]
        [DefaultValue("")]
        public string Text
        {
            get
            {
                return _Text;
            }
            set
            {
                _Text = value;
            }
        }

        [Category("Page")]
        [Description("Portrait animation shown beside the text, relative to Content, for example Animations/Sorcerer Street/Dialogue/Portraits/101_01.pea.")]
        [DefaultValue("")]
        public string PortraitAnimationPath
        {
            get
            {
                return _PortraitAnimationPath;
            }
            set
            {
                _PortraitAnimationPath = value;
            }
        }

        [Category("Page")]
        [Description("Voice played with the page, relative to Content. Leave empty for a silent page.")]
        [DefaultValue("")]
        public string VoicePath
        {
            get
            {
                return _VoicePath;
            }
            set
            {
                _VoicePath = value;
            }
        }

        #endregion
    }
}
