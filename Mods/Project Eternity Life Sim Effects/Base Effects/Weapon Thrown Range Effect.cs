using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Gives the weapon a thrown range increment. Its melee reach does not change.
    public sealed class WeaponThrownRangeEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Weapon Thrown Range";

        private int _RangeFeet = 10;

        public WeaponThrownRangeEffect()
            : base(Name, false)
        {
        }

        public WeaponThrownRangeEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _RangeFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_RangeFeet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Weapon ConfiguredWeapon = Params.WeaponPropertiesContext.Weapon;
            ConfiguredWeapon.ThrownRangeFeet = Math.Max(ConfiguredWeapon.ThrownRangeFeet, _RangeFeet);

            return "Thrown range " + _RangeFeet;
        }

        protected override BaseEffect DoCopy()
        {
            WeaponThrownRangeEffect NewEffect = new WeaponThrownRangeEffect(Params);

            NewEffect._RangeFeet = _RangeFeet;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            WeaponThrownRangeEffect CopyEffect = (WeaponThrownRangeEffect)Copy;

            _RangeFeet = CopyEffect._RangeFeet;
        }

        #region Properties

        [Category("Throw")]
        [Description("Thrown range increment in feet.")]
        [DefaultValue(10)]
        public int RangeFeet
        {
            get
            {
                return _RangeFeet;
            }
            set
            {
                _RangeFeet = value;
            }
        }

        #endregion
    }
}
