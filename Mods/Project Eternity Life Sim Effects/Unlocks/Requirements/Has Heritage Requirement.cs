using System;
using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One of the character's heritages, its own or one a feat gave it, is one of these, such as the Dragonscaled Kobold heritage.
    public sealed class HasHeritageUnlockRequirementEvaluator : UnlockRequirementEvaluator
    {
        public const string UnlockTypeName = "Has Heritage";

        private string _HeritagePaths = "";

        public HasHeritageUnlockRequirementEvaluator()
            : base(UnlockTypeName)
        {
        }

        public override bool CanBeUnlocked()
        {
            foreach (string HeritagePath in _HeritagePaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (Params.Owner.HasHeritage(HeritagePath))
                {
                    return true;
                }
            }

            return false;
        }

        protected override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_HeritagePaths);
        }

        public override UnlockRequirementEvaluator Copy()
        {
            return new HasHeritageUnlockRequirementEvaluator { _HeritagePaths = _HeritagePaths };
        }

        public override UnlockRequirementEvaluator LoadCopy(BinaryReader BR)
        {
            return new HasHeritageUnlockRequirementEvaluator { _HeritagePaths = BR.ReadString() };
        }

        #region Properties

        [Category("Requirement")]
        [Description("Paths of the heritages relative to Life Sim/Heritages, without the file extension, separated by |. One of them meets the requirement.")]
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
