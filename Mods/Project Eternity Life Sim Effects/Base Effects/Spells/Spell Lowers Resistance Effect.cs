using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The damage of the spell ignores that much of the resistances to the types. Runs at the Spell Cast or the Shapes Spell moment.
    public sealed class SpellLowersResistanceEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Lowers Resistance";

        private string _DamageTypes = "Fire";
        private int _Amount = 0;
        private bool _AddsLevel = false;

        public SpellLowersResistanceEffect()
            : base(Name, false)
        {
        }

        public SpellLowersResistanceEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DamageTypes = BR.ReadString();
            _Amount = BR.ReadInt32();
            _AddsLevel = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DamageTypes);
            BW.Write(_Amount);
            BW.Write(_AddsLevel);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            int LoweredAmount = _Amount;
            if (_AddsLevel)
            {
                LoweredAmount += SpellCastContext.LastingSpell.SpellUser.Level;
            }

            foreach (string DamageType in _DamageTypes.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                SpellCastContext.Outcome.LowerResistance(DamageType, LoweredAmount);
            }

            return "Ignores " + LoweredAmount + " of the resistance to " + _DamageTypes;
        }

        protected override BaseEffect DoCopy()
        {
            SpellLowersResistanceEffect NewEffect = new SpellLowersResistanceEffect(Params);
            NewEffect._DamageTypes = _DamageTypes;
            NewEffect._Amount = _Amount;
            NewEffect._AddsLevel = _AddsLevel;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellLowersResistanceEffect CopyEffect = (SpellLowersResistanceEffect)Copy;
            _DamageTypes = CopyEffect._DamageTypes;
            _Amount = CopyEffect._Amount;
            _AddsLevel = CopyEffect._AddsLevel;
        }

        #region Properties

        [Category("Resistance")]
        [Description("The damage types, separated by |.")]
        [DefaultValue("Fire")]
        public string DamageTypes
        {
            get
            {
                return _DamageTypes;
            }

            set
            {
                _DamageTypes = value;
            }
        }

        [Category("Resistance")]
        [Description("How much of the resistance is ignored.")]
        [DefaultValue(0)]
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

        [Category("Resistance")]
        [Description("The level of the spell user is added to it.")]
        [DefaultValue(false)]
        public bool AddsLevel
        {
            get
            {
                return _AddsLevel;
            }

            set
            {
                _AddsLevel = value;
            }
        }

        #endregion
    }
}
