using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the Strike is made with a weapon of that type. A melee weapon thrown makes neither a melee Strike nor one with a ranged weapon.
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
            StrikeRoll Roll = Params.BattleContext.Roll;
            // A failed spell attack has no Strike.
            if (Roll == null)
            {
                return false;
            }

            if (Roll.IsThrown && Roll.Weapon.WeaponType == Weapon.WeaponTypes.Melee)
            {
                return false;
            }

            return Roll.Weapon.WeaponType == _WeaponType;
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
