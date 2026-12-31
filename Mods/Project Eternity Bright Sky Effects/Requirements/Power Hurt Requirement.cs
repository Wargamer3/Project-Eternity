using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The one who holds the weapon was hurt by a monster.
    /// </summary>
    public sealed class PowerHurtRequirement : WeaponPowerRequirement
    {
        public PowerHurtRequirement()
            : this(null)
        {
        }

        public PowerHurtRequirement(WeaponPowerParams Params)
            : base(HurtName, Params)
        {
        }

        public override BaseSkillRequirement Copy()
        {
            return new PowerHurtRequirement(Params);
        }
    }
}
