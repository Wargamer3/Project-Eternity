using System.IO;
using System.ComponentModel;
using System;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creatures the spell affects are immune to types of damage, conditions or effects while it lasts. Runs at the Spell Cast moment.
    public sealed class SpellImmunityEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Immunity";

        private string _Immunities = "Poison|Disease";

        public SpellImmunityEffect()
            : base(Name, false)
        {
        }

        public SpellImmunityEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Immunities = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Immunities);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.LastingSpell.ListImmunity.AddRange(_Immunities.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
            return "Immune to " + _Immunities;
        }

        protected override BaseEffect DoCopy()
        {
            SpellImmunityEffect NewEffect = new SpellImmunityEffect(Params);
            NewEffect._Immunities = _Immunities;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellImmunityEffect CopyEffect = (SpellImmunityEffect)Copy;
            _Immunities = CopyEffect._Immunities;
        }

        #region Properties

        [Category("Immunity")]
        [Description("What the creatures are immune to, separated by |: types of damage such as Poison, conditions such as Fascinated, or kinds of affliction such as Disease.")]
        [DefaultValue("Poison|Disease")]
        public string Immunities
        {
            get
            {
                return _Immunities;
            }
            set
            {
                _Immunities = value;
            }
        }

        #endregion
    }
}
