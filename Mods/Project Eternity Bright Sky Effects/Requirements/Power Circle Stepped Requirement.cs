using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A magic circle was stepped on and has not done anything yet.
    /// </summary>
    public sealed class PowerCircleSteppedRequirement : WeaponPowerRequirement
    {
        public PowerCircleSteppedRequirement()
            : this(null)
        {
        }

        public PowerCircleSteppedRequirement(WeaponPowerParams Params)
            : base(CircleSteppedName, Params)
        {
        }

        public override BaseSkillRequirement Copy()
        {
            return new PowerCircleSteppedRequirement(Params);
        }
    }
}
