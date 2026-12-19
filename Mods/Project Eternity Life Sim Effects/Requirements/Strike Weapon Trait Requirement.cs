using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the Strike is made with a weapon that has the trait, such as Agile or Finesse.
    public sealed class StrikeWeaponTraitRequirement : LifeSimRequirement
    {
        private string _TraitName = "Finesse";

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
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_TraitName);
        }

        public override bool CanActivatePassive()
        {
            Weapon StrikeWeapon = Params.BattleContext.Roll.Weapon;

            return StrikeWeapon != null && StrikeWeapon.HasTraitAsset(_TraitName);
        }

        public override BaseSkillRequirement Copy()
        {
            StrikeWeaponTraitRequirement NewRequirement = new StrikeWeaponTraitRequirement(Params);

            NewRequirement._TraitName = _TraitName;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            StrikeWeaponTraitRequirement CopyRequirement = (StrikeWeaponTraitRequirement)Copy;

            _TraitName = CopyRequirement._TraitName;
        }

        #region Properties

        [Category("Strike")]
        [Description("Name of the trait the weapon of the Strike must have, such as Agile or Finesse.")]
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

        #endregion
    }
}
