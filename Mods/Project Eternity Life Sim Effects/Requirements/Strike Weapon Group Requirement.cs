using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the Strike is made with a weapon of the group.
    public sealed class StrikeWeaponGroupRequirement : LifeSimRequirement
    {
        private Weapon.WeaponGroups _WeaponGroup = Weapon.WeaponGroups.Brawling;

        public StrikeWeaponGroupRequirement()
            : this(null)
        {
        }

        public StrikeWeaponGroupRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Strike Weapon Group", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _WeaponGroup = (Weapon.WeaponGroups)BR.ReadByte();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write((byte)_WeaponGroup);
        }

        public override bool CanActivatePassive()
        {
            Weapon StrikeWeapon = Params.BattleContext.Roll.Weapon;

            return StrikeWeapon != null && StrikeWeapon.WeaponGroup == _WeaponGroup;
        }

        public override BaseSkillRequirement Copy()
        {
            StrikeWeaponGroupRequirement NewRequirement = new StrikeWeaponGroupRequirement(Params);

            NewRequirement._WeaponGroup = _WeaponGroup;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            StrikeWeaponGroupRequirement CopyRequirement = (StrikeWeaponGroupRequirement)Copy;

            _WeaponGroup = CopyRequirement._WeaponGroup;
        }

        #region Properties

        [Category("Strike")]
        [Description("Group the weapon of the Strike must have.")]
        [DefaultValue(Weapon.WeaponGroups.Brawling)]
        public Weapon.WeaponGroups WeaponGroup
        {
            get
            {
                return _WeaponGroup;
            }
            set
            {
                _WeaponGroup = value;
            }
        }

        #endregion
    }
}
