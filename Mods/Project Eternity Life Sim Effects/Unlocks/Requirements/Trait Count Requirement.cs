using System;
using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character has between a minimum and a maximum of the listed traits, such as exactly one kinetic element.
    public sealed class TraitCountUnlockRequirementEvaluator : UnlockRequirementEvaluator
    {
        public const string UnlockTypeName = "Trait Count";

        private string _TraitPaths = "";
        private int _MinimumCount = 1;
        private int _MaximumCount = 0;

        public TraitCountUnlockRequirementEvaluator()
            : base(UnlockTypeName)
        {
        }

        public override bool CanBeUnlocked()
        {
            int OwnedCount = 0;
            foreach (string TraitPath in _TraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (Params.Owner.HasCreatureTrait(TraitPath))
                {
                    ++OwnedCount;
                }
            }

            if (OwnedCount < _MinimumCount)
            {
                return false;
            }

            return _MaximumCount == 0 || OwnedCount <= _MaximumCount;
        }

        protected override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_TraitPaths);
            BW.Write(_MinimumCount);
            BW.Write(_MaximumCount);
        }

        public override UnlockRequirementEvaluator Copy()
        {
            return new TraitCountUnlockRequirementEvaluator { _TraitPaths = _TraitPaths, _MinimumCount = _MinimumCount, _MaximumCount = _MaximumCount };
        }

        public override UnlockRequirementEvaluator LoadCopy(BinaryReader BR)
        {
            return new TraitCountUnlockRequirementEvaluator { _TraitPaths = BR.ReadString(), _MinimumCount = BR.ReadInt32(), _MaximumCount = BR.ReadInt32() };
        }

        #region Properties

        [Category("Requirement")]
        [Description("Paths of the traits relative to Life Sim/Traits, without the file extension, separated by |. Each one the character has counts once.")]
        [DefaultValue("")]
        public string TraitPaths
        {
            get
            {
                return _TraitPaths;
            }

            set
            {
                _TraitPaths = value;
            }
        }

        [Category("Requirement")]
        [Description("Fewest listed traits the character must have.")]
        [DefaultValue(1)]
        public int MinimumCount
        {
            get
            {
                return _MinimumCount;
            }

            set
            {
                _MinimumCount = value;
            }
        }

        [Category("Requirement")]
        [Description("Most listed traits the character can have. 0 means no maximum.")]
        [DefaultValue(0)]
        public int MaximumCount
        {
            get
            {
                return _MaximumCount;
            }

            set
            {
                _MaximumCount = value;
            }
        }

        #endregion
    }
}
