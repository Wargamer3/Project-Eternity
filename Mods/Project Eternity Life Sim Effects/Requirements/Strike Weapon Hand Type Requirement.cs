using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the Strike is made with a weapon held that way.
    public sealed class StrikeWeaponHandTypeRequirement : LifeSimRequirement
    {
        private Weapon.HandTypes _HandType = Weapon.HandTypes.TwoHands;

        public StrikeWeaponHandTypeRequirement()
            : this(null)
        {
        }

        public StrikeWeaponHandTypeRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Strike Weapon Hand Type", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _HandType = (Weapon.HandTypes)BR.ReadByte();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write((byte)_HandType);
        }

        public override bool CanActivatePassive()
        {
            Weapon StrikeWeapon = Params.BattleContext.Roll.Weapon;

            return StrikeWeapon != null && StrikeWeapon.HandType == _HandType;
        }

        public override BaseSkillRequirement Copy()
        {
            StrikeWeaponHandTypeRequirement NewRequirement = new StrikeWeaponHandTypeRequirement(Params);

            NewRequirement._HandType = _HandType;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            StrikeWeaponHandTypeRequirement CopyRequirement = (StrikeWeaponHandTypeRequirement)Copy;

            _HandType = CopyRequirement._HandType;
        }

        #region Properties

        [Category("Strike")]
        [Description("How the weapon of the Strike must be held.")]
        [DefaultValue(Weapon.HandTypes.TwoHands)]
        public Weapon.HandTypes HandType
        {
            get
            {
                return _HandType;
            }
            set
            {
                _HandType = value;
            }
        }

        #endregion
    }
}
