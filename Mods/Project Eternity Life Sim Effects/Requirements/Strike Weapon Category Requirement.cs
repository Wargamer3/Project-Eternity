using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the Strike is made with a weapon of the category.
    public sealed class StrikeWeaponCategoryRequirement : LifeSimRequirement
    {
        private Weapon.WeaponCategories _WeaponCategory = Weapon.WeaponCategories.Unarmed;

        public StrikeWeaponCategoryRequirement()
            : this(null)
        {
        }

        public StrikeWeaponCategoryRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Strike Weapon Category", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _WeaponCategory = (Weapon.WeaponCategories)BR.ReadByte();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write((byte)_WeaponCategory);
        }

        public override bool CanActivatePassive()
        {
            Weapon StrikeWeapon = Params.BattleContext.Roll.Weapon;

            return StrikeWeapon != null && StrikeWeapon.WeaponCategory == _WeaponCategory;
        }

        public override BaseSkillRequirement Copy()
        {
            StrikeWeaponCategoryRequirement NewRequirement = new StrikeWeaponCategoryRequirement(Params);

            NewRequirement._WeaponCategory = _WeaponCategory;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            StrikeWeaponCategoryRequirement CopyRequirement = (StrikeWeaponCategoryRequirement)Copy;

            _WeaponCategory = CopyRequirement._WeaponCategory;
        }

        #region Properties

        [Category("Strike")]
        [Description("Category the weapon of the Strike must have.")]
        [DefaultValue(Weapon.WeaponCategories.Unarmed)]
        public Weapon.WeaponCategories WeaponCategory
        {
            get
            {
                return _WeaponCategory;
            }
            set
            {
                _WeaponCategory = value;
            }
        }

        #endregion
    }
}
