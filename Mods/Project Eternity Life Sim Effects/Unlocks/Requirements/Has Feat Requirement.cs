using System;
using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character has taken one of the feats, such as Snarecrafter Dedication or Snare Specialist.
    public sealed class HasFeatUnlockRequirementEvaluator : UnlockRequirementEvaluator
    {
        public const string UnlockTypeName = "Has Feat";

        private string _FeatPaths = "";

        public HasFeatUnlockRequirementEvaluator()
            : base(UnlockTypeName)
        {
        }

        public override bool CanBeUnlocked()
        {
            foreach (string FeatPath in _FeatPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (Params.Owner.HasFeat(FeatPath))
                {
                    return true;
                }
            }

            return false;
        }

        protected override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_FeatPaths);
        }

        public override UnlockRequirementEvaluator Copy()
        {
            return new HasFeatUnlockRequirementEvaluator { _FeatPaths = _FeatPaths };
        }

        public override UnlockRequirementEvaluator LoadCopy(BinaryReader BR)
        {
            return new HasFeatUnlockRequirementEvaluator { _FeatPaths = BR.ReadString() };
        }

        #region Properties

        [Category("Requirement")]
        [Description("Paths of the feats relative to Life Sim/Feats, without the file extension, separated by |. One of them meets the requirement.")]
        [DefaultValue("")]
        public string FeatPaths
        {
            get
            {
                return _FeatPaths;
            }

            set
            {
                _FeatPaths = value;
            }
        }

        #endregion
    }
}
