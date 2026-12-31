using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A door asks for a key.
    /// </summary>
    public sealed class PowerDoorRequirement : WeaponPowerRequirement
    {
        public PowerDoorRequirement()
            : this(null)
        {
        }

        public PowerDoorRequirement(WeaponPowerParams Params)
            : base(DoorName, Params)
        {
        }

        public override BaseSkillRequirement Copy()
        {
            return new PowerDoorRequirement(Params);
        }
    }
}
