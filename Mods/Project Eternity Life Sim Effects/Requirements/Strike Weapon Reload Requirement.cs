using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the weapon of the Strike needs at most the actions given to be loaded again after each shot, as a crossbow that reloads in 1 action.
    public sealed class StrikeWeaponReloadRequirement : LifeSimRequirement
    {
        private int _MaximumReload = 1;

        public StrikeWeaponReloadRequirement()
            : this(null)
        {
        }

        public StrikeWeaponReloadRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Strike Weapon Reload", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MaximumReload = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_MaximumReload);
        }

        public override bool CanActivatePassive()
        {
            Weapon StrikeWeapon = Params.BattleContext.Roll.Weapon;
            return StrikeWeapon != null && StrikeWeapon.Reload <= _MaximumReload;
        }

        public override BaseSkillRequirement Copy()
        {
            StrikeWeaponReloadRequirement NewRequirement = new StrikeWeaponReloadRequirement(Params);

            NewRequirement._MaximumReload = _MaximumReload;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            StrikeWeaponReloadRequirement CopyRequirement = (StrikeWeaponReloadRequirement)Copy;

            _MaximumReload = CopyRequirement._MaximumReload;
        }

        #region Properties

        [Category("Weapon")]
        [Description("The most actions the weapon needs to be loaded again after each shot. 0 for a weapon that needs none, as a bow.")]
        [DefaultValue(1)]
        public int MaximumReload
        {
            get
            {
                return _MaximumReload;
            }
            set
            {
                _MaximumReload = value;
            }
        }

        #endregion
    }
}
