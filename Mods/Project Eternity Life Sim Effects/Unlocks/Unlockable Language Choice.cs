using System;
using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Languages the character learns beside those of its ancestry, one choice each, as for one with an ear for them.
    public sealed class UnlockableLanguageChoice : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Language Choice";
        private const string LanguageFolder = "Content/Life Sim/Languages";

        private string _ChoiceName = "Language";
        private int _Count = 1;
        private string _Folder = "";

        public UnlockableLanguageChoice()
            : base(UnlockableTypeName)
        {
        }

        public override void Unlock()
        {
            for (int L = 1; L <= _Count; L++)
            {
                OfferLanguage(_ChoiceName + " " + L);
            }
        }

        private void OfferLanguage(string OfferedChoiceName)
        {
            PlayerCharacter Learner = Params.Owner;
            if (Learner.IsLevelUpChoiceApplied(OfferedChoiceName))
            {
                return;
            }

            LevelUpChoice LanguageChoice = new LevelUpChoice(OfferedChoiceName);
            string[] ArrayLanguageFile = Directory.GetFiles(Path.Combine(LanguageFolder, _Folder), "*.pel");
            Array.Sort(ArrayLanguageFile, StringComparer.Ordinal);
            foreach (string LanguageFile in ArrayLanguageFile)
            {
                string LanguagePath = Path.GetRelativePath(LanguageFolder, LanguageFile).Replace('\\', '/');
                LanguagePath = LanguagePath.Substring(0, LanguagePath.Length - Path.GetExtension(LanguagePath).Length);
                if (!Learner.SpeaksLanguage(LanguagePath))
                {
                    LanguageChoice.ListOption.Add(new LevelUpChoiceOption(LanguagePath, Path.GetFileName(LanguagePath)));
                }
            }

            Learner.OfferLevelUpChoice(LanguageChoice);
            string Selection = Learner.GetLevelUpSelection(OfferedChoiceName);
            if (LanguageChoice.Allows(Selection))
            {
                Learner.ListLearnedLanguagePath.Add(Selection);
                Learner.RecordAppliedLevelUpChoice(OfferedChoiceName);
            }
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_ChoiceName);
            BW.Write(_Count);
            BW.Write(_Folder);
        }

        public override UnlcokableItemType Copy()
        {
            UnlockableLanguageChoice NewUnlockable = new UnlockableLanguageChoice();
            NewUnlockable._ChoiceName = _ChoiceName;
            NewUnlockable._Count = _Count;
            NewUnlockable._Folder = _Folder;
            return NewUnlockable;
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            UnlockableLanguageChoice NewUnlockable = new UnlockableLanguageChoice();
            NewUnlockable._ChoiceName = BR.ReadString();
            NewUnlockable._Count = BR.ReadInt32();
            NewUnlockable._Folder = BR.ReadString();
            return NewUnlockable;
        }

        #region Properties

        [Category("Languages")]
        [Description("Name that displays the choices, followed by their number, and saves them with the character. It must be unique on the character.")]
        [DefaultValue("Language")]
        public string ChoiceName
        {
            get
            {
                return _ChoiceName;
            }

            set
            {
                _ChoiceName = value;
            }
        }

        [Category("Languages")]
        [Description("How many languages the character learns.")]
        [DefaultValue(1)]
        public int Count
        {
            get
            {
                return _Count;
            }

            set
            {
                _Count = value;
            }
        }

        [Category("Languages")]
        [Description("Folder of the languages offered, under Life Sim/Languages, as Pathfinder 2e.")]
        [DefaultValue("")]
        public string Folder
        {
            get
            {
                return _Folder;
            }

            set
            {
                _Folder = value;
            }
        }

        #endregion
    }
}
