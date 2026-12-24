using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the character holds what is needed, as a melee weapon in one hand and nothing in the other.
    public sealed class CharacterHoldsWeaponsRequirement : LifeSimRequirement
    {
        private WeaponGrip.HeldWeapons _NeededWeapons = WeaponGrip.HeldWeapons.LoneOneHandedMelee;

        public CharacterHoldsWeaponsRequirement()
            : this(null)
        {
        }

        public CharacterHoldsWeaponsRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Holds Weapons", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _NeededWeapons = (WeaponGrip.HeldWeapons)BR.ReadByte();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write((byte)_NeededWeapons);
        }

        public override bool CanActivatePassive()
        {
            return WeaponGrip.Holds(Params.BattleContext.Self, _NeededWeapons);
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterHoldsWeaponsRequirement NewRequirement = new CharacterHoldsWeaponsRequirement(Params);
            NewRequirement._NeededWeapons = _NeededWeapons;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterHoldsWeaponsRequirement CopyRequirement = (CharacterHoldsWeaponsRequirement)Copy;
            _NeededWeapons = CopyRequirement._NeededWeapons;
        }

        #region Properties

        [Category("Weapon")]
        [Description("What the character must hold.")]
        [DefaultValue(WeaponGrip.HeldWeapons.LoneOneHandedMelee)]
        public WeaponGrip.HeldWeapons NeededWeapons
        {
            get
            {
                return _NeededWeapons;
            }
            set
            {
                _NeededWeapons = value;
            }
        }

        #endregion
    }
}
