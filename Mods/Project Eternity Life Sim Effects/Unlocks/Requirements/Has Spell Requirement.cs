using System;
using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character knows one of the spells, such as the focus spell a feat improves.
    public sealed class HasSpellUnlockRequirementEvaluator : UnlockRequirementEvaluator
    {
        public const string UnlockTypeName = "Has Spell";

        private string _SpellPaths = "";

        public HasSpellUnlockRequirementEvaluator()
            : base(UnlockTypeName)
        {
        }

        public override bool CanBeUnlocked()
        {
            foreach (string SpellPath in _SpellPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (Params.Owner.Spells.Knows(SpellPath))
                {
                    return true;
                }
            }

            return false;
        }

        protected override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_SpellPaths);
        }

        public override UnlockRequirementEvaluator Copy()
        {
            return new HasSpellUnlockRequirementEvaluator { _SpellPaths = _SpellPaths };
        }

        public override UnlockRequirementEvaluator LoadCopy(BinaryReader BR)
        {
            return new HasSpellUnlockRequirementEvaluator { _SpellPaths = BR.ReadString() };
        }

        #region Properties

        [Category("Requirement")]
        [Description("Paths of the spells relative to Life Sim/Spells, without the file extension, separated by |. Knowing one of them meets the requirement.")]
        [DefaultValue("")]
        public string SpellPaths
        {
            get
            {
                return _SpellPaths;
            }

            set
            {
                _SpellPaths = value;
            }
        }

        #endregion
    }
}
