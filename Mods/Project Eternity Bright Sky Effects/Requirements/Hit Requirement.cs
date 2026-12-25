using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A hit of the weapon hurts a monster and its damage can still change.
    /// </summary>
    public sealed class HitRequirement : DarkCloud2Requirement
    {
        public HitRequirement()
            : this(null)
        {
        }

        public HitRequirement(DarkCloud2EffectParams Params)
            : base(HitName, Params)
        {
        }

        public override BaseSkillRequirement Copy()
        {
            return new HitRequirement(Params);
        }
    }
}
