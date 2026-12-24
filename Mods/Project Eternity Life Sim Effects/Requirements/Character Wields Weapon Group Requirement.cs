using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character holds a weapon of one of the groups.
    public sealed class CharacterWieldsWeaponGroupRequirement : LifeSimRequirement
    {
        private string _WeaponGroups = "Crossbow";
        private int _MinimumReload = 0;

        public CharacterWieldsWeaponGroupRequirement()
            : this(null)
        {
        }

        public CharacterWieldsWeaponGroupRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Wields Weapon Group", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _WeaponGroups = BR.ReadString();
            _MinimumReload = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_WeaponGroups);
            BW.Write(_MinimumReload);
        }

        public override bool CanActivatePassive()
        {
            foreach (Weapon HeldWeapon in Params.BattleContext.Self.Combat.GetHeldWeapons())
            {
                if (HeldWeapon.Reload >= _MinimumReload && BattleCondition.Listed(_WeaponGroups, HeldWeapon.WeaponGroup.ToString()))
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterWieldsWeaponGroupRequirement NewRequirement = new CharacterWieldsWeaponGroupRequirement(Params);
            NewRequirement._WeaponGroups = _WeaponGroups;
            NewRequirement._MinimumReload = _MinimumReload;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterWieldsWeaponGroupRequirement CopyRequirement = (CharacterWieldsWeaponGroupRequirement)Copy;
            _WeaponGroups = CopyRequirement._WeaponGroups;
            _MinimumReload = CopyRequirement._MinimumReload;
        }

        #region Properties

        [Category("Weapon")]
        [Description("The groups, such as Bow or Crossbow, separated by |.")]
        [DefaultValue("Crossbow")]
        public string WeaponGroups
        {
            get
            {
                return _WeaponGroups;
            }
            set
            {
                _WeaponGroups = value;
            }
        }

        [Category("Weapon")]
        [Description("The least actions it takes to reload.")]
        [DefaultValue(0)]
        public int MinimumReload
        {
            get
            {
                return _MinimumReload;
            }
            set
            {
                _MinimumReload = value;
            }
        }

        #endregion
    }
}
