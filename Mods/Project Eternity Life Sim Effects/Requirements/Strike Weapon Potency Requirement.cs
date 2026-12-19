using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class StrikeWeaponPotencyRequirement : LifeSimRequirement
    {
        private int _MinimumPotency = 3;

        public StrikeWeaponPotencyRequirement()
            : this(null)
        {
        }

        public StrikeWeaponPotencyRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Strike Weapon Potency", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MinimumPotency = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_MinimumPotency);
        }

        public override bool CanActivatePassive()
        {
            return Params.BattleContext.Roll.Potency >= _MinimumPotency;
        }

        public override BaseSkillRequirement Copy()
        {
            StrikeWeaponPotencyRequirement NewRequirement = new StrikeWeaponPotencyRequirement(Params);

            NewRequirement._MinimumPotency = _MinimumPotency;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            StrikeWeaponPotencyRequirement CopyRequirement = (StrikeWeaponPotencyRequirement)Copy;

            _MinimumPotency = CopyRequirement._MinimumPotency;
        }

        #region Properties

        [Category("Strike")]
        [Description("Lowest potency rune of the weapon at which the requirement is valid.")]
        [DefaultValue(3)]
        public int MinimumPotency
        {
            get
            {
                return _MinimumPotency;
            }
            set
            {
                _MinimumPotency = value;
            }
        }

        #endregion
    }
}
