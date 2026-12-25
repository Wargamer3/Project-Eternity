using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A blow or a shot of the weapon starts.
    /// </summary>
    public sealed class AttackRequirement : DarkCloud2Requirement
    {
        public AttackRequirement()
            : this(null)
        {
        }

        public AttackRequirement(DarkCloud2EffectParams Params)
            : base(AttackName, Params)
        {
        }

        public override BaseSkillRequirement Copy()
        {
            return new AttackRequirement(Params);
        }
    }
}
