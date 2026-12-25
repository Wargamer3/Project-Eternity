using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid while the character wields one of these base weapons, whatever its runes and its material.
    public sealed class CharacterWieldsWeaponRequirement : LifeSimRequirement
    {
        private string _WeaponPaths = "";

        public CharacterWieldsWeaponRequirement()
            : this(null)
        {
        }

        public CharacterWieldsWeaponRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Wields Weapon", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _WeaponPaths = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_WeaponPaths);
        }

        public override bool CanActivatePassive()
        {
            CharacterCombat WielderCombat = Params.BattleContext.Self.Combat;
            return IsListed(WielderCombat.CurrentWeapon()) || IsListed(WielderCombat.OtherWeapon);
        }

        private bool IsListed(Weapon WieldedWeapon)
        {
            if (WieldedWeapon == null)
            {
                return false;
            }

            foreach (string WeaponPath in _WeaponPaths.Split('|'))
            {
                if (string.Equals(WeaponPath.Trim(), WieldedWeapon.GetBaseWeaponPath(), StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterWieldsWeaponRequirement NewRequirement = new CharacterWieldsWeaponRequirement(Params);
            NewRequirement._WeaponPaths = _WeaponPaths;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterWieldsWeaponRequirement CopyRequirement = (CharacterWieldsWeaponRequirement)Copy;
            _WeaponPaths = CopyRequirement._WeaponPaths;
        }

        #region Properties

        [Category("Weapon")]
        [Description("Paths of the base weapons under Life Sim/Weapons, without the extension, separated by |.")]
        [DefaultValue("")]
        public string WeaponPaths
        {
            get
            {
                return _WeaponPaths;
            }
            set
            {
                _WeaponPaths = value;
            }
        }

        #endregion
    }
}
