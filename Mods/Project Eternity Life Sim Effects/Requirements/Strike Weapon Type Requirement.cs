using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class StrikeWeaponTypeRequirement : LifeSimRequirement
    {
        private Weapon.WeaponTypes _WeaponType = Weapon.WeaponTypes.Melee;

        public StrikeWeaponTypeRequirement()
            : this(null)
        {
        }

        public StrikeWeaponTypeRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Strike Weapon Type", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _WeaponType = (Weapon.WeaponTypes)BR.ReadByte();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write((byte)_WeaponType);
        }

        public override bool CanActivatePassive()
        {
            return Params.BattleContext.Roll.Weapon.WeaponType == _WeaponType;
        }

        public override BaseSkillRequirement Copy()
        {
            StrikeWeaponTypeRequirement NewRequirement = new StrikeWeaponTypeRequirement(Params);

            NewRequirement._WeaponType = _WeaponType;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            StrikeWeaponTypeRequirement CopyRequirement = (StrikeWeaponTypeRequirement)Copy;

            _WeaponType = CopyRequirement._WeaponType;
        }

        #region Properties

        [Category("Strike")]
        [Description("Type of weapon the strike must be made with.")]
        [DefaultValue(Weapon.WeaponTypes.Melee)]
        public Weapon.WeaponTypes WeaponType
        {
            get
            {
                return _WeaponType;
            }
            set
            {
                _WeaponType = value;
            }
        }

        #endregion
    }
}
