using System;
using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A language the character knows without choosing it, as that of its ancestors.
    public sealed class UnlockableLanguage : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Language";

        private string _LanguagePath = "";

        public UnlockableLanguage()
            : base(UnlockableTypeName)
        {
        }

        public override void Unlock()
        {
            PlayerCharacter Speaker = Params.Owner;
            if (!Speaker.SpeaksLanguage(_LanguagePath))
            {
                Speaker.ListLearnedLanguagePath.Add(_LanguagePath);
            }
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_LanguagePath);
        }

        public override UnlcokableItemType Copy()
        {
            UnlockableLanguage NewUnlockable = new UnlockableLanguage();
            NewUnlockable._LanguagePath = _LanguagePath;
            return NewUnlockable;
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            UnlockableLanguage NewUnlockable = new UnlockableLanguage();
            NewUnlockable._LanguagePath = BR.ReadString();
            return NewUnlockable;
        }

        #region Properties

        [Category("Language")]
        [Description("Path of the language, under Life Sim/Languages, without the extension.")]
        [DefaultValue("")]
        public string LanguagePath
        {
            get
            {
                return _LanguagePath;
            }

            set
            {
                _LanguagePath = value;
            }
        }

        #endregion
    }
}
