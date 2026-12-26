using System;
using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // None of the character's heritages is one of these, as for the horns of a minotaur that its heritage makes smaller.
    public sealed class LacksHeritageUnlockRequirementEvaluator : UnlockRequirementEvaluator
    {
        public const string UnlockTypeName = "Lacks Heritage";

        private string _HeritagePaths = "";

        public LacksHeritageUnlockRequirementEvaluator()
            : base(UnlockTypeName)
        {
        }

        public override bool CanBeUnlocked()
        {
            foreach (string HeritagePath in _HeritagePaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (Params.Owner.HasHeritage(HeritagePath))
                {
                    return false;
                }
            }

            return true;
        }

        protected override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_HeritagePaths);
        }

        public override UnlockRequirementEvaluator Copy()
        {
            LacksHeritageUnlockRequirementEvaluator NewRequirement = new LacksHeritageUnlockRequirementEvaluator();
            NewRequirement._HeritagePaths = _HeritagePaths;
            return NewRequirement;
        }

        public override UnlockRequirementEvaluator LoadCopy(BinaryReader BR)
        {
            LacksHeritageUnlockRequirementEvaluator NewRequirement = new LacksHeritageUnlockRequirementEvaluator();
            NewRequirement._HeritagePaths = BR.ReadString();
            return NewRequirement;
        }

        #region Properties

        [Category("Requirement")]
        [Description("Paths of the heritages relative to Life Sim/Heritages, without the file extension, separated by |. None of them may be the character's.")]
        [DefaultValue("")]
        public string HeritagePaths
        {
            get
            {
                return _HeritagePaths;
            }

            set
            {
                _HeritagePaths = value;
            }
        }

        #endregion
    }
}
