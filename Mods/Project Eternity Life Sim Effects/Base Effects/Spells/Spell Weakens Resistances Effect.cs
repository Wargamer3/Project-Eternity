using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Each resistance of the creatures the spell affects is lowered while it lasts, whoever harms them.
    public sealed class SpellWeakensResistancesEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Weakens Resistances";

        private int _Amount = 5;

        public SpellWeakensResistancesEffect()
            : base(Name, false)
        {
        }

        public SpellWeakensResistancesEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Amount = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Amount);
        }

        public override bool CanActivate()
        {
            return Params.SpellCastContext.LastingSpell != null;
        }

        protected override string DoExecuteEffect()
        {
            ActiveSpell LastingSpell = Params.SpellCastContext.LastingSpell;
            LastingSpell.ResistanceLoss = Math.Max(LastingSpell.ResistanceLoss, _Amount);
            return "Resistances lowered by " + _Amount;
        }

        protected override BaseEffect DoCopy()
        {
            SpellWeakensResistancesEffect NewEffect = new SpellWeakensResistancesEffect(Params);
            NewEffect._Amount = _Amount;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellWeakensResistancesEffect CopyEffect = (SpellWeakensResistancesEffect)Copy;
            _Amount = CopyEffect._Amount;
        }

        #region Properties

        [Category("Resistance")]
        [Description("How much each resistance is lowered.")]
        [DefaultValue(5)]
        public int Amount
        {
            get
            {
                return _Amount;
            }

            set
            {
                _Amount = value;
            }
        }

        #endregion
    }
}
