using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A blow or a shot of the weapon starts, and its damage can still change.
    /// </summary>
    public sealed class PowerAttackRequirement : WeaponPowerRequirement
    {
        public PowerAttackRequirement()
            : this(null)
        {
        }

        public PowerAttackRequirement(WeaponPowerParams Params)
            : base(AttackName, Params)
        {
        }

        public override BaseSkillRequirement Copy()
        {
            return new PowerAttackRequirement(Params);
        }
    }
}
