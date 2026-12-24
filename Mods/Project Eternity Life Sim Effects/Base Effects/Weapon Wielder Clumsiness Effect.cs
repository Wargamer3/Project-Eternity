using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The weapon is unwieldy, as one built for a larger creature: the creature that holds it is clumsy for as long as it does. Added at the Apply Weapon Properties moment.
    public sealed class WeaponWielderClumsinessEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Weapon Wielder Clumsiness";

        private int _Clumsiness = 1;

        public WeaponWielderClumsinessEffect()
            : base(Name, false)
        {
        }

        public WeaponWielderClumsinessEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Clumsiness = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Clumsiness);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Weapon ConfiguredWeapon = Params.WeaponPropertiesContext.Weapon;
            ConfiguredWeapon.WielderClumsiness = Math.Max(ConfiguredWeapon.WielderClumsiness, _Clumsiness);
            return "Clumsy " + _Clumsiness;
        }

        protected override BaseEffect DoCopy()
        {
            WeaponWielderClumsinessEffect NewEffect = new WeaponWielderClumsinessEffect(Params);
            NewEffect._Clumsiness = _Clumsiness;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            WeaponWielderClumsinessEffect CopyEffect = (WeaponWielderClumsinessEffect)Copy;
            _Clumsiness = CopyEffect._Clumsiness;
        }

        #region Properties

        [Category("Weapon")]
        [Description("Value of the clumsy penalty.")]
        [DefaultValue(1)]
        public int Clumsiness
        {
            get
            {
                return _Clumsiness;
            }
            set
            {
                _Clumsiness = value;
            }
        }

        #endregion
    }
}
