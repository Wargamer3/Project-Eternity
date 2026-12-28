using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid for a Strike with a weapon or a projectile made of metal, or for any other: not an attack of the body, a wooden weapon or a sling.
    public sealed class StrikeWeaponIsMetalRequirement : LifeSimRequirement
    {
        private bool _Excluded = false;

        public StrikeWeaponIsMetalRequirement()
            : this(null)
        {
        }

        public StrikeWeaponIsMetalRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Strike Weapon Is Metal", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Excluded = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Excluded);
        }

        public override bool CanActivatePassive()
        {
            return MetalWeapons.IsMetal(Params.BattleContext.Roll.Weapon) != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            StrikeWeaponIsMetalRequirement NewRequirement = new StrikeWeaponIsMetalRequirement(Params);
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            StrikeWeaponIsMetalRequirement CopyRequirement = (StrikeWeaponIsMetalRequirement)Copy;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Effects")]
        [Description("True for a Strike without metal instead.")]
        [DefaultValue(false)]
        public bool Excluded
        {
            get
            {
                return _Excluded;
            }

            set
            {
                _Excluded = value;
            }
        }

        #endregion
    }
}
