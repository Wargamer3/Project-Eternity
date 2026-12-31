using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The power is read: what the menus say about it.
    /// </summary>
    public sealed class PowerDescriptionRequirement : WeaponPowerRequirement
    {
        public PowerDescriptionRequirement()
            : this(null)
        {
        }

        public PowerDescriptionRequirement(WeaponPowerParams Params)
            : base(DescriptionName, Params)
        {
        }

        public override BaseSkillRequirement Copy()
        {
            return new PowerDescriptionRequirement(Params);
        }
    }
}
