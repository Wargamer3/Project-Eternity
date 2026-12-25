using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The last damage added to the spell is divided once it is rolled, as what a vengeance leaves to the creatures beside the one it is for. Runs at the Spell Cast moment, after
    // that damage is added.
    public sealed class SpellDamageDivisorEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Damage Divisor";

        private int _Divisor = 2;

        public SpellDamageDivisorEffect()
            : base(Name, false)
        {
        }

        public SpellDamageDivisorEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Divisor = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Divisor);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            List<DamagePacket> ListDamage = Params.SpellCastContext.ListDamage;
            if (ListDamage.Count > 0)
            {
                ListDamage[ListDamage.Count - 1].Divisor = _Divisor;
            }

            return "Damage divided by " + _Divisor;
        }

        protected override BaseEffect DoCopy()
        {
            SpellDamageDivisorEffect NewEffect = new SpellDamageDivisorEffect(Params);
            NewEffect._Divisor = _Divisor;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellDamageDivisorEffect CopyEffect = (SpellDamageDivisorEffect)Copy;
            _Divisor = CopyEffect._Divisor;
        }

        #region Properties

        [Category("Damage")]
        [Description("What the damage is divided by: 2 for half of it.")]
        [DefaultValue(2)]
        public int Divisor
        {
            get
            {
                return _Divisor;
            }

            set
            {
                _Divisor = value;
            }
        }

        #endregion
    }
}
