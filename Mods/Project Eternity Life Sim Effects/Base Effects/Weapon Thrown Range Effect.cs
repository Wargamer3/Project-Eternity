using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The weapon can be thrown, with this range increment, or with its own range for a weapon only made to be thrown. Its melee reach does not change.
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
            float ThrownRangeFeet = _RangeFeet;
            if (_RangeFeet == 0)
            {
                ThrownRangeFeet = ConfiguredWeapon.FarRange / PracticeMath.FeetToMeters;
            }

            ConfiguredWeapon.ThrownRangeFeet = Math.Max(ConfiguredWeapon.ThrownRangeFeet, ThrownRangeFeet);

            return "Thrown range " + ThrownRangeFeet;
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
        [Description("Thrown range increment in feet. 0 for the range of the weapon itself.")]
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
