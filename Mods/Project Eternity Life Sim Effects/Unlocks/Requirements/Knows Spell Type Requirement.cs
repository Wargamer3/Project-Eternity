using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character knows a spell of the type, such as a focus spell for the feats that need a focus pool.
    public sealed class KnowsSpellTypeUnlockRequirementEvaluator : UnlockRequirementEvaluator
    {
        public const string UnlockTypeName = "Knows Spell Type";

        private Spell.SpellTypes _SpellType = Spell.SpellTypes.Focus;

        public KnowsSpellTypeUnlockRequirementEvaluator()
            : base(UnlockTypeName)
        {
        }

        public override bool CanBeUnlocked()
        {
            return Params.Owner.Spells.CountSpellsOfType(_SpellType) > 0;
        }

        protected override void DoWrite(BinaryWriter BW)
        {
            BW.Write((byte)_SpellType);
        }

        public override UnlockRequirementEvaluator Copy()
        {
            return new KnowsSpellTypeUnlockRequirementEvaluator { _SpellType = _SpellType };
        }

        public override UnlockRequirementEvaluator LoadCopy(BinaryReader BR)
        {
            return new KnowsSpellTypeUnlockRequirementEvaluator { _SpellType = (Spell.SpellTypes)BR.ReadByte() };
        }

        #region Properties

        [Category("Requirement")]
        [Description("Type of spell the character must know, such as Focus.")]
        [DefaultValue(Spell.SpellTypes.Focus)]
        public Spell.SpellTypes SpellType
        {
            get
            {
                return _SpellType;
            }

            set
            {
                _SpellType = value;
            }
        }

        #endregion
    }
}
