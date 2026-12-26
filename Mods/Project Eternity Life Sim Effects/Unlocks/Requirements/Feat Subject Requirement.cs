using System;
using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The feat that has the unlockable was taken for one of the subjects.
    public sealed class FeatSubjectUnlockRequirementEvaluator : UnlockRequirementEvaluator
    {
        public const string UnlockTypeName = "Feat Subject";

        private string _Subjects = "";

        public FeatSubjectUnlockRequirementEvaluator()
            : base(UnlockTypeName)
        {
        }

        public override bool CanBeUnlocked()
        {
            return Array.IndexOf(_Subjects.Split('|', StringSplitOptions.TrimEntries), Params.UnlockingFeatSubject) >= 0;
        }

        protected override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_Subjects);
        }

        public override UnlockRequirementEvaluator Copy()
        {
            FeatSubjectUnlockRequirementEvaluator NewRequirement = new FeatSubjectUnlockRequirementEvaluator();
            NewRequirement._Subjects = _Subjects;
            return NewRequirement;
        }

        public override UnlockRequirementEvaluator LoadCopy(BinaryReader BR)
        {
            FeatSubjectUnlockRequirementEvaluator NewRequirement = new FeatSubjectUnlockRequirementEvaluator();
            NewRequirement._Subjects = BR.ReadString();
            return NewRequirement;
        }

        #region Properties

        [Category("Requirement")]
        [Description("The subjects, separated by |.")]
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
