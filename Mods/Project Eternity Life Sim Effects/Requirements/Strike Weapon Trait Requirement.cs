using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the Strike is made with a weapon that has the trait, such as Agile or Finesse.
    public sealed class StrikeWeaponTraitRequirement : LifeSimRequirement
    {
        private string _TraitName = "Finesse";
        private bool _Excluded = false;

        public StrikeWeaponTraitRequirement()
            : this(null)
        {
        }

        public StrikeWeaponTraitRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Strike Weapon Trait", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _TraitName = BR.ReadString();
            _Excluded = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_TraitName);
            BW.Write(_Excluded);
        }

        public override bool CanActivatePassive()
        {
            Weapon StrikeWeapon = Params.BattleContext.Roll.Weapon;

            return StrikeWeapon != null && HasOneTrait(StrikeWeapon) != _Excluded;
        }

        private bool HasOneTrait(Weapon StrikeWeapon)
        {
            foreach (string TraitPath in _TraitName.Split('|'))
            {
                if (StrikeWeapon.HasTraitAsset(TraitPath))
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            StrikeWeaponTraitRequirement NewRequirement = new StrikeWeaponTraitRequirement(Params);

            NewRequirement._TraitName = _TraitName;
            NewRequirement._Excluded = _Excluded;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            StrikeWeaponTraitRequirement CopyRequirement = (StrikeWeaponTraitRequirement)Copy;

            _TraitName = CopyRequirement._TraitName;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Strike")]
        [Description("Trait the weapon of the Strike must have, such as Agile or Finesse, or several separated by |, one of which is enough.")]
        [DefaultValue("Finesse")]
        public string TraitName
        {
            get
            {
                return _TraitName;
            }
            set
            {
                _TraitName = value;
            }
        }

        [Category("Strike")]
        [Description("True when the weapon must have none of the traits instead.")]
        [DefaultValue(false)]
        public bool Excluded
        {
            get
            {
                return _Excluded;
            }
            set
            {
                _Excluded = value;
            }
        }

        #endregion
    }
}
