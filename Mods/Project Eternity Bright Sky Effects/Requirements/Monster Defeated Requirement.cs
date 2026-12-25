using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The weapon beats a monster, which has not left its money, its ABS and its items yet.
    /// </summary>
    public sealed class MonsterDefeatedRequirement : DarkCloud2Requirement
    {
        public MonsterDefeatedRequirement()
            : this(null)
        {
        }

        public MonsterDefeatedRequirement(DarkCloud2EffectParams Params)
            : base(MonsterDefeatedName, Params)
        {
        }

        public override BaseSkillRequirement Copy()
        {
            return new MonsterDefeatedRequirement(Params);
        }
    }
}
