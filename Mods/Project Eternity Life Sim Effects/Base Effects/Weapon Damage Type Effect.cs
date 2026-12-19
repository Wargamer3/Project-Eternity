using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Gives the weapon the type of its default damage.
    public sealed class WeaponDamageTypeEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Weapon Damage Type";

        private string _DamageType = "";

        public WeaponDamageTypeEffect()
            : base(Name, false)
        {
        }

        public WeaponDamageTypeEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DamageType = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DamageType);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            if (!string.IsNullOrWhiteSpace(_DamageType))
            {
                Params.WeaponPropertiesContext.Weapon.DamageType = _DamageType;
            }

            return "Damage type " + _DamageType;
        }

        protected override BaseEffect DoCopy()
        {
            WeaponDamageTypeEffect NewEffect = new WeaponDamageTypeEffect(Params);

            NewEffect._DamageType = _DamageType;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            WeaponDamageTypeEffect CopyEffect = (WeaponDamageTypeEffect)Copy;

            _DamageType = CopyEffect._DamageType;
        }

        #region Properties

        [Category("Damage")]
        [Description("Damage type used for the default damage of the weapon and for resistance checks.")]
        [DefaultValue("")]
        public string DamageType
        {
            get
            {
                return _DamageType;
            }
            set
            {
                _DamageType = value;
            }
        }

        #endregion
    }
}
