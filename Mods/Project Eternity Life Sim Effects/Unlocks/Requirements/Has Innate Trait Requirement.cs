using System;
using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character's ancestry, heritage, background or class lists one of the traits in its own file, such as an ancestry's low-light vision that a heritage turns into darkvision. Traits an unlockable granted don't count, so a grant can't meet its own requirement.
    public sealed class HasInnateTraitUnlockRequirementEvaluator : UnlockRequirementEvaluator
    {
        public const string UnlockTypeName = "Has Innate Trait";

        private string _TraitPaths = "";

        public HasInnateTraitUnlockRequirementEvaluator()
            : base(UnlockTypeName)
        {
        }

        public override bool CanBeUnlocked()
        {
            foreach (string TraitPath in _TraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (Params.Owner.HasInnateCreatureTrait(TraitPath))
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
            return new HasInnateTraitUnlockRequirementEvaluator { _TraitPaths = _TraitPaths };
        }

        public override UnlockRequirementEvaluator LoadCopy(BinaryReader BR)
        {
            return new HasInnateTraitUnlockRequirementEvaluator { _TraitPaths = BR.ReadString() };
        }

        #region Properties

        [Category("Requirement")]
        [Description("Paths of the traits relative to Life Sim/Traits, without the file extension, separated by |. One of them, listed by the ancestry, heritage, background or class itself, meets the requirement.")]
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
