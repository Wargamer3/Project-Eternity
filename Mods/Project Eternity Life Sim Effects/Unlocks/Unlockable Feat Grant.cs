using System;
using System.IO;
using System.ComponentModel;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Gives a feat to the character without a choice, such as a bonus feat a class gives at a level.
    // A feat with subjects is given for its one subject in Subjects, such as Additional Lore for Elf Lore. Several subjects are offered as a choice,
    // named SubjectChoiceName, and an empty Subjects offers every subject of the feat.
    public class UnlockableFeatGrant : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Feat Grant";

        private string _FeatPath = "";
        private string _Subjects = "";
        private string _SubjectChoiceName = "";
        // The feat as the file describes it, granted as is when it has no subject to choose.
        private Feat LoadedFeat;
        // The feat loaded for the chosen subject.
        private Feat GrantedFeat;

        public UnlockableFeatGrant()
            : base(UnlockableTypeName)
        {
        }

        public override void Unlock()
        {
            string[] ArraySubject = _Subjects.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            if (LoadedFeat == null)
            {
                string FixedSubject = string.Empty;
                if (ArraySubject.Length == 1)
                {
                    FixedSubject = ArraySubject[0];
                }

                LoadedFeat = new Feat(_FeatPath, FixedSubject);
            }

            if (ArraySubject.Length == 1 || !LoadedFeat.HasSubjects())
            {
                Params.Owner.GrantLevelUpFeat(LoadedFeat);
                return;
            }

            List<string> ListOfferedSubject = LoadedFeat.GetSubjects();
            if (ArraySubject.Length > 1)
            {
                ListOfferedSubject = new List<string>(ArraySubject);
            }

            string SelectedSubject;
            if (!FeatSubjectChoice.OfferSubjectChoice(Params.Owner, LoadedFeat, ListOfferedSubject, _SubjectChoiceName, out SelectedSubject))
            {
                return;
            }

            if (GrantedFeat == null || GrantedFeat.Subject != SelectedSubject)
            {
                GrantedFeat = new Feat(_FeatPath, SelectedSubject);
            }

            Params.Owner.GrantLevelUpFeat(GrantedFeat);
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_FeatPath);
            BW.Write(_Subjects);
            BW.Write(_SubjectChoiceName);
        }

        public override UnlcokableItemType Copy()
        {
            return new UnlockableFeatGrant { _FeatPath = _FeatPath, _Subjects = _Subjects, _SubjectChoiceName = _SubjectChoiceName };
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            return new UnlockableFeatGrant { _FeatPath = BR.ReadString(), _Subjects = BR.ReadString(), _SubjectChoiceName = BR.ReadString() };
        }

        #region Properties

        [Category("Feat Grant")]
        [Description("Feat path relative to Life Sim/Feats, without the file extension.")]
        [DefaultValue("")]
        public string FeatPath
        {
            get
            {
                return _FeatPath;
            }

            set
            {
                _FeatPath = value;
                LoadedFeat = null;
                GrantedFeat = null;
            }
        }

        [Category("Feat Grant")]
        [Description("Subjects the feat is given for, separated by |, such as the Lore path of Additional Lore. One subject is given; several are offered as a choice; empty offers every subject of the feat. A feat without subjects ignores it.")]
        [DefaultValue("")]
        public string Subjects
        {
            get
            {
                return _Subjects;
            }

            set
            {
                _Subjects = value;
                LoadedFeat = null;
            }
        }

        [Category("Feat Grant")]
        [Description("Name that displays the subject choice and saves its selection with the character, when Subjects is empty or lists several subjects. It must be unique on the character.")]
        [DefaultValue("")]
        public string SubjectChoiceName
        {
            get
            {
                return _SubjectChoiceName;
            }

            set
            {
                _SubjectChoiceName = value;
            }
        }

        #endregion
    }
}
