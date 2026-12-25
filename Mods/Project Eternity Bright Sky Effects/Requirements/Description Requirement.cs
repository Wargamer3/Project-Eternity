using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What the menu shows of a power: its effects are the icon and what it cancels out.
    /// </summary>
    public sealed class DescriptionRequirement : DarkCloud2Requirement
    {
        public DescriptionRequirement()
            : this(null)
        {
        }

        public DescriptionRequirement(DarkCloud2EffectParams Params)
            : base(DescriptionName, Params)
        {
        }

        public override BaseSkillRequirement Copy()
        {
            return new DescriptionRequirement(Params);
        }
    }
}
