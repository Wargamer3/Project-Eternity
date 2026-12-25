using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The weapon is about to lose WHP.
    /// </summary>
    public sealed class WearRequirement : DarkCloud2Requirement
    {
        public WearRequirement()
            : this(null)
        {
        }

        public WearRequirement(DarkCloud2EffectParams Params)
            : base(WearName, Params)
        {
        }

        public override BaseSkillRequirement Copy()
        {
            return new WearRequirement(Params);
        }
    }
}
