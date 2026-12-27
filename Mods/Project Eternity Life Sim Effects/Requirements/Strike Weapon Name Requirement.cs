using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the Strike is made with the weapon or unarmed attack of that name.
    public sealed class StrikeWeaponNameRequirement : LifeSimRequirement
    {
        private string _WeaponName = "";

        public StrikeWeaponNameRequirement()
            : this(null)
        {
        }

        public StrikeWeaponNameRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Strike Weapon Name", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _WeaponName = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_WeaponName);
        }

        public override bool CanActivatePassive()
        {
            Weapon StrikeWeapon = Params.BattleContext.Roll.Weapon;

            if (StrikeWeapon == null)
            {
                return false;
            }

            foreach (string AllowedName in _WeaponName.Split('|'))
            {
                if (string.Equals(StrikeWeapon.Name, AllowedName, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            StrikeWeaponNameRequirement NewRequirement = new StrikeWeaponNameRequirement(Params);

            NewRequirement._WeaponName = _WeaponName;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            StrikeWeaponNameRequirement CopyRequirement = (StrikeWeaponNameRequirement)Copy;

            _WeaponName = CopyRequirement._WeaponName;
        }

        #region Properties

        [Category("Strike")]
        [Description("Name of the weapon or unarmed attack the Strike must be made with. Several names are separated by |, such as Claw|Claws.")]
        [DefaultValue("")]
        public string WeaponName
        {
            get
            {
                return _WeaponName;
            }
            set
            {
                _WeaponName = value;
            }
        }

        #endregion
    }
}
