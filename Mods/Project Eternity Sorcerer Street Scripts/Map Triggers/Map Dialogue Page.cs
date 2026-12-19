using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Scene;
using ProjectEternity.GameScreens.AnimationScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class MapDialoguePage
    {
        private SceneDialoguePage.SpeakerSources _SpeakerSource;
        private string _SpeakerName;
        private string _Text;
        private string _PortraitAnimationPath;
        private string _VoicePath;

        public MapDialoguePage()
        {
            _SpeakerSource = SceneDialoguePage.SpeakerSources.FixedName;
            _SpeakerName = string.Empty;
            _Text = string.Empty;
            _PortraitAnimationPath = string.Empty;
            _VoicePath = string.Empty;
        }

        public MapDialoguePage(BinaryReader BR)
        {
            _SpeakerSource = (SceneDialoguePage.SpeakerSources)BR.ReadByte();
            _SpeakerName = BR.ReadString();
            _Text = BR.ReadString();
            _PortraitAnimationPath = BR.ReadString();
            _VoicePath = BR.ReadString();
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write((byte)_SpeakerSource);
            BW.Write(_SpeakerName);
            BW.Write(_Text);
            BW.Write(_PortraitAnimationPath);
            BW.Write(_VoicePath);
        }

        public DialogPhasePage GetDialogPhasePage(SorcererStreetMap DialogueMap)
        {
            CharacterQuote PageQuote = new CharacterQuote(_Text);
            PageQuote.AnimationPath = _PortraitAnimationPath;
            PageQuote.VoicePath = _VoicePath;
            if (_SpeakerSource == SceneDialoguePage.SpeakerSources.StoryPlayer)
            {
                Player StoryPlayer = DialogueMap.GetStoryPlayer();
                string CharacterPortraitAnimationPath = StoryPlayer.Inventory.Character.Character.PortraitAnimationPath;
                if (CharacterPortraitAnimationPath.Length > 0)
                {
                    PageQuote.AnimationPath = CharacterPortraitAnimationPath;
                }

                return new DialogPhasePage(StoryPlayer.Name, PageQuote);
            }

            return new DialogPhasePage(_SpeakerName, PageQuote);
        }

        public override string ToString()
        {
            return _Text;
        }

        #region Properties

        [Category("Page")]
        [Description("Who says the page: the name below, or the story player, whose name and character portrait are shown instead when the character has a dialogue portrait.")]
        [DefaultValue(SceneDialoguePage.SpeakerSources.FixedName)]
        public SceneDialoguePage.SpeakerSources SpeakerSource
        {
            get
            {
                return _SpeakerSource;
            }
            set
            {
                _SpeakerSource = value;
            }
        }

        [Category("Page")]
        [Description("Name shown above the text of the page when the speaker source is a fixed name.")]
        [DefaultValue("")]
        public string SpeakerName
        {
            get
            {
                return _SpeakerName;
            }
            set
            {
                _SpeakerName = value;
            }
        }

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
