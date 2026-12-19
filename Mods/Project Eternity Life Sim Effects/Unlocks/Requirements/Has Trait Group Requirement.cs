using System;
using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character has a trait of one of the groups.
    public sealed class HasTraitGroupUnlockRequirementEvaluator : UnlockRequirementEvaluator
    {
        public const string UnlockTypeName = "Has Trait Group";

        private string _TraitGroups = "";

        public HasTraitGroupUnlockRequirementEvaluator()
            : base(UnlockTypeName)
        {
        }

        public override bool CanBeUnlocked()
        {
            foreach (string TraitGroup in _TraitGroups.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (Params.Owner.GetCreatureTraitPathsInGroup(TraitGroup).Count > 0)
                {
                    return true;
                }
            }

            return false;
        }

        protected override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_TraitGroups);
        }

        public override UnlockRequirementEvaluator Copy()
        {
            return new HasTraitGroupUnlockRequirementEvaluator { _TraitGroups = _TraitGroups };
        }

        public override UnlockRequirementEvaluator LoadCopy(BinaryReader BR)
        {
            return new HasTraitGroupUnlockRequirementEvaluator { _TraitGroups = BR.ReadString() };
        }

        #region Properties

        [Category("Requirement")]
        [Description("Trait groups separated by |. A trait of one of them meets the requirement.")]
        [DefaultValue("")]
        public string TraitGroups
        {
            get
            {
                return _TraitGroups;
            }

            set
            {
                _TraitGroups = value;
            }
        }

        #endregion
    }
}
