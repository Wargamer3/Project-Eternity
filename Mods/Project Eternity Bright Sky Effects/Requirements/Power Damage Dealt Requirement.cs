using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A hit of the weapon hurt a monster.
    /// </summary>
    public sealed class PowerDamageDealtRequirement : WeaponPowerRequirement
    {
        public PowerDamageDealtRequirement()
            : this(null)
        {
        }

        public PowerDamageDealtRequirement(WeaponPowerParams Params)
            : base(DamageDealtName, Params)
        {
        }

        public override BaseSkillRequirement Copy()
        {
            return new PowerDamageDealtRequirement(Params);
        }
    }
}
