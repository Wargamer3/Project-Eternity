using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Gives the weapon a fixed maximum range, and lets its Strikes ignore cover or concealment.
    public sealed class WeaponRangedStrikeOptionsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Weapon Ranged Strike Options";

        private int _MaximumRangeFeet = 0;
        private bool _IgnoresCover = false;
        private bool _IgnoresConcealment = false;

        public WeaponRangedStrikeOptionsEffect()
            : base(Name, false)
        {
        }

        public WeaponRangedStrikeOptionsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MaximumRangeFeet = BR.ReadInt32();
            _IgnoresCover = BR.ReadBoolean();
            _IgnoresConcealment = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_MaximumRangeFeet);
            BW.Write(_IgnoresCover);
            BW.Write(_IgnoresConcealment);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Weapon ConfiguredWeapon = Params.WeaponPropertiesContext.Weapon;
            ConfiguredWeapon.MaximumStrikeRangeFeet = _MaximumRangeFeet;
            if (_IgnoresCover)
            {
                ConfiguredWeapon.IgnoresCover = true;
            }

            if (_IgnoresConcealment)
            {
                ConfiguredWeapon.IgnoresConcealment = true;
            }

            return "Ranged Strike options";
        }

        protected override BaseEffect DoCopy()
        {
            WeaponRangedStrikeOptionsEffect NewEffect = new WeaponRangedStrikeOptionsEffect(Params);

            NewEffect._MaximumRangeFeet = _MaximumRangeFeet;
            NewEffect._IgnoresCover = _IgnoresCover;
            NewEffect._IgnoresConcealment = _IgnoresConcealment;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            WeaponRangedStrikeOptionsEffect CopyEffect = (WeaponRangedStrikeOptionsEffect)Copy;

            _MaximumRangeFeet = CopyEffect._MaximumRangeFeet;
            _IgnoresCover = CopyEffect._IgnoresCover;
            _IgnoresConcealment = CopyEffect._IgnoresConcealment;
        }

        #region Properties

        [Category("Settings")]
        [Description("Fixed maximum range in feet. Use 0 for normal range increments.")]
        [DefaultValue(0)]
        public int MaximumRangeFeet
        {
            get
            {
                return _MaximumRangeFeet;
            }
            set
            {
                _MaximumRangeFeet = value;
            }
        }

        [Category("Settings")]
        [Description("Ignore the Armor Class bonus from cover while still requiring line of effect.")]
        [DefaultValue(false)]
        public bool IgnoresCover
        {
            get
            {
                return _IgnoresCover;
            }
            set
            {
                _IgnoresCover = value;
            }
        }

        [Category("Settings")]
        [Description("Ignore the concealment flat check for Strikes with this attack.")]
        [DefaultValue(false)]
        public bool IgnoresConcealment
        {
            get
            {
                return _IgnoresConcealment;
            }
            set
            {
                _IgnoresConcealment = value;
            }
        }

        #endregion
    }
}
