using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A prerequisite of a feat with subjects: it is offered for those the character already has another feat for.
    public sealed class SubjectOfFeatUnlockRequirementEvaluator : UnlockRequirementEvaluator
    {
        public const string UnlockTypeName = "Subject Of Feat";

        private string _FeatPath = "";

        public SubjectOfFeatUnlockRequirementEvaluator()
            : base(UnlockTypeName)
        {
        }

        public override bool CanBeUnlocked()
        {
            return true;
        }

        public override bool AllowsSubject(string Subject)
        {
            return Params.Owner.HasFeat(_FeatPath, Subject);
        }

        protected override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_FeatPath);
        }

        public override UnlockRequirementEvaluator Copy()
        {
            SubjectOfFeatUnlockRequirementEvaluator NewRequirement = new SubjectOfFeatUnlockRequirementEvaluator();
            NewRequirement._FeatPath = _FeatPath;
            return NewRequirement;
        }

        public override UnlockRequirementEvaluator LoadCopy(BinaryReader BR)
        {
            SubjectOfFeatUnlockRequirementEvaluator NewRequirement = new SubjectOfFeatUnlockRequirementEvaluator();
            NewRequirement._FeatPath = BR.ReadString();
            return NewRequirement;
        }

        #region Properties

        [Category("Requirement")]
        [Description("Path of the other feat under Life Sim/Feats, without the extension.")]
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

        #endregion
    }
}
