using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character hasn't reached the level yet, as for what a better version of the same choice replaces then.
    public sealed class LevelBelowUnlockRequirementEvaluator : UnlockRequirementEvaluator
    {
        public const string UnlockTypeName = "Character Level Below";

        private int _UnlockLevel = 1;

        public LevelBelowUnlockRequirementEvaluator()
            : base(UnlockTypeName)
        {
        }

        public override bool CanBeUnlocked()
        {
            return Params.Owner.Level < _UnlockLevel;
        }

        protected override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_UnlockLevel);
        }

        public override UnlockRequirementEvaluator Copy()
        {
            LevelBelowUnlockRequirementEvaluator NewRequirement = new LevelBelowUnlockRequirementEvaluator();
            NewRequirement._UnlockLevel = _UnlockLevel;
            return NewRequirement;
        }

        public override UnlockRequirementEvaluator LoadCopy(BinaryReader BR)
        {
            LevelBelowUnlockRequirementEvaluator LoadedRequirement = new LevelBelowUnlockRequirementEvaluator();
            LoadedRequirement._UnlockLevel = BR.ReadInt32();
            return LoadedRequirement;
        }

        #region Properties

        [Category("Requirement")]
        [Description("The first level at which the character no longer gets what this limits.")]
        [DefaultValue(1)]
        public int UnlockLevel
        {
            get
            {
                return _UnlockLevel;
            }

            set
            {
                _UnlockLevel = value;
            }
        }

        #endregion
    }
}
