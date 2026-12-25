using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the character holds its weapon in this many hands, as a sword that parries better in two.
    public sealed class CharacterWeaponHandsRequirement : LifeSimRequirement
    {
        private int _Hands = 1;

        public CharacterWeaponHandsRequirement()
            : this(null)
        {
        }

        public CharacterWeaponHandsRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Weapon Hands", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Hands = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Hands);
        }

        public override bool CanActivatePassive()
        {
            CharacterCombat HolderCombat = Params.BattleContext.Self.Combat;
            Weapon HeldWeapon = HolderCombat.CurrentWeapon();
            return HeldWeapon != null && HolderCombat.CountHandsOn(HeldWeapon) == _Hands;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterWeaponHandsRequirement NewRequirement = new CharacterWeaponHandsRequirement(Params);

            NewRequirement._Hands = _Hands;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterWeaponHandsRequirement CopyRequirement = (CharacterWeaponHandsRequirement)Copy;

            _Hands = CopyRequirement._Hands;
        }

        #region Properties

        [Category("Character")]
        [Description("How many hands hold the weapon.")]
        [DefaultValue(1)]
        public int Hands
        {
            get
            {
                return _Hands;
            }
            set
            {
                _Hands = value;
            }
        }

        #endregion
    }
}
