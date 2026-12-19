using System;
using System.IO;
using System.ComponentModel;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character knows two stances that the Fuse Stance feat can combine.
    public sealed class CanFuseStancesUnlockRequirementEvaluator : UnlockRequirementEvaluator
    {
        public const string UnlockTypeName = "Can Fuse Stances";

        public CanFuseStancesUnlockRequirementEvaluator()
            : base(UnlockTypeName)
        {
        }

        public override bool CanBeUnlocked()
        {
            return FusedStanceRules.CanCombineTwoKnownStances(Params.Owner);
        }

        protected override void DoWrite(BinaryWriter BW)
        {
        }

        public override UnlockRequirementEvaluator Copy()
        {
            return new CanFuseStancesUnlockRequirementEvaluator();
        }

        public override UnlockRequirementEvaluator LoadCopy(BinaryReader BR)
        {
            return new CanFuseStancesUnlockRequirementEvaluator();
        }
    }
}
