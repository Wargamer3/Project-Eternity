using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Damage under a name added to the Strike. Of the effects that add damage under the same name only the strongest counts, with its type, as the damage of a rage an instinct
    // increases and turns into fire.
    public sealed class StrikeNamedDamageEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Named Damage";

        private string _DamageName = "";
        private int _Amount = 1;
        private string _DamageType = "";
        private string _HalvingTraitPath = "";
        private bool _IsPersistent = false;

        public StrikeNamedDamageEffect()
            : base(Name, false)
        {
        }

        public StrikeNamedDamageEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DamageName = BR.ReadString();
            _Amount = BR.ReadInt32();
            _DamageType = BR.ReadString();
            _HalvingTraitPath = BR.ReadString();
            _IsPersistent = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DamageName);
            BW.Write(_Amount);
            BW.Write(_DamageType);
            BW.Write(_HalvingTraitPath);
            BW.Write(_IsPersistent);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            StrikeRoll Roll = Params.BattleContext.Roll;
            int NamedAmount = _Amount;
            if (_HalvingTraitPath.Length > 0 && Roll.HasWeaponTrait(_HalvingTraitPath))
            {
                NamedAmount = _Amount / 2;
            }

            if (NamedAmount == 0)
            {
                return "No " + _DamageName + " damage";
            }

            string When = "Hit";
            if (_IsPersistent)
            {
                When = "Persistent";
            }

            Roll.RaiseNamedDamage(_DamageName, NamedAmount, _DamageType, When);
            return _DamageName + " damage " + NamedAmount;
        }

        protected override BaseEffect DoCopy()
        {
            StrikeNamedDamageEffect NewEffect = new StrikeNamedDamageEffect(Params);
            NewEffect._DamageName = _DamageName;
            NewEffect._Amount = _Amount;
            NewEffect._DamageType = _DamageType;
            NewEffect._HalvingTraitPath = _HalvingTraitPath;
            NewEffect._IsPersistent = _IsPersistent;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeNamedDamageEffect CopyEffect = (StrikeNamedDamageEffect)Copy;
            _DamageName = CopyEffect._DamageName;
            _Amount = CopyEffect._Amount;
            _DamageType = CopyEffect._DamageType;
            _HalvingTraitPath = CopyEffect._HalvingTraitPath;
            _IsPersistent = CopyEffect._IsPersistent;
        }

        #region Properties

        [Category("Strike")]
        [Description("The name of the damage. Damage of the same name does not add up: the highest amount counts.")]
        [DefaultValue("")]
        public string DamageName
        {
            get
            {
                return _DamageName;
            }
            set
            {
                _DamageName = value;
            }
        }

        [Category("Strike")]
        [Description("Damage added to the Strike.")]
        [DefaultValue(1)]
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

        [Category("Strike")]
        [Description("The type of the damage, such as Fire. Empty for the type the Strike deals.")]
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

        [Category("Strike")]
        [Description("Path of the weapon trait that halves the damage, such as the agile trait. Empty for none.")]
        [DefaultValue("")]
        public string HalvingTraitPath
        {
            get
            {
                return _HalvingTraitPath;
            }
            set
            {
                _HalvingTraitPath = value;
            }
        }

        [Category("Strike")]
        [Description("The damage is persistent, as a bleeding wound.")]
        [DefaultValue(false)]
        public bool IsPersistent
        {
            get
            {
                return _IsPersistent;
            }
            set
            {
                _IsPersistent = value;
            }
        }

        #endregion
    }
}
