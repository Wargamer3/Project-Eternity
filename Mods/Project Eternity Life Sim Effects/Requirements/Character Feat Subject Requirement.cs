using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the character has a feat for one of some subjects, as the kind of performance it excels at.
    public sealed class CharacterFeatSubjectRequirement : LifeSimRequirement
    {
        private string _FeatPath = "";
        private string _Subjects = "";

        public CharacterFeatSubjectRequirement()
            : this(null)
        {
        }

        public CharacterFeatSubjectRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Feat Subject", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _FeatPath = BR.ReadString();
            _Subjects = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_FeatPath);
            BW.Write(_Subjects);
        }

        public override bool CanActivatePassive()
        {
            foreach (string Subject in _Subjects.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (Params.BattleContext.Self.HasFeat(_FeatPath, Subject))
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterFeatSubjectRequirement NewRequirement = new CharacterFeatSubjectRequirement(Params);
            NewRequirement._FeatPath = _FeatPath;
            NewRequirement._Subjects = _Subjects;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterFeatSubjectRequirement CopyRequirement = (CharacterFeatSubjectRequirement)Copy;
            _FeatPath = CopyRequirement._FeatPath;
            _Subjects = CopyRequirement._Subjects;
        }

        #region Properties

        [Category("Feat")]
        [Description("Path of the feat under Life Sim/Feats, without the extension.")]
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
            }
        }

        [Category("Feat")]
        [Description("The subjects, separated by |, as Comedy|Acting.")]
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
            }
        }

        #endregion
    }
}
