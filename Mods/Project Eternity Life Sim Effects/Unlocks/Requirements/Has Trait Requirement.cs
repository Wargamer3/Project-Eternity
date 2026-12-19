using System;
using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character has one of the traits: one of its ancestry, heritage or class, or one a feat or choice gave it, such as an armor, construct or weapon innovation.
    public sealed class HasTraitUnlockRequirementEvaluator : UnlockRequirementEvaluator
    {
        public const string UnlockTypeName = "Has Trait";

        private string _TraitPaths = "";

        public HasTraitUnlockRequirementEvaluator()
            : base(UnlockTypeName)
        {
        }

        public override bool CanBeUnlocked()
        {
            foreach (string TraitPath in _TraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (Params.Owner.HasCreatureTrait(TraitPath))
                {
                    return true;
                }
            }

            return false;
        }

        protected override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_TraitPaths);
        }

        public override UnlockRequirementEvaluator Copy()
        {
            return new HasTraitUnlockRequirementEvaluator { _TraitPaths = _TraitPaths };
        }

        public override UnlockRequirementEvaluator LoadCopy(BinaryReader BR)
        {
            return new HasTraitUnlockRequirementEvaluator { _TraitPaths = BR.ReadString() };
        }

        #region Properties

        [Category("Requirement")]
        [Description("Paths of the traits relative to Life Sim/Traits, without the file extension, separated by |. One of them meets the requirement.")]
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

        #endregion
    }
}
