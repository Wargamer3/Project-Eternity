using System;
using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character has none of the traits, such as a champion who is neither holy nor unholy.
    public sealed class LacksTraitUnlockRequirementEvaluator : UnlockRequirementEvaluator
    {
        public const string UnlockTypeName = "Lacks Trait";

        private string _TraitPaths = "";

        public LacksTraitUnlockRequirementEvaluator()
            : base(UnlockTypeName)
        {
        }

        public override bool CanBeUnlocked()
        {
            foreach (string TraitPath in _TraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (Params.Owner.HasCreatureTrait(TraitPath))
                {
                    return false;
                }
            }

            return true;
        }

        protected override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_TraitPaths);
        }

        public override UnlockRequirementEvaluator Copy()
        {
            return new LacksTraitUnlockRequirementEvaluator { _TraitPaths = _TraitPaths };
        }

        public override UnlockRequirementEvaluator LoadCopy(BinaryReader BR)
        {
            return new LacksTraitUnlockRequirementEvaluator { _TraitPaths = BR.ReadString() };
        }

        #region Properties

        [Category("Requirement")]
        [Description("Paths of the traits relative to Life Sim/Traits, without the file extension, separated by |. Having one of them fails the requirement.")]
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
