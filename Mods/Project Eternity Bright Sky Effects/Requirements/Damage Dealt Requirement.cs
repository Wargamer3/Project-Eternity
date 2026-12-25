using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A hit of the weapon hurts a monster, once its damage is known.
    /// </summary>
    public sealed class DamageDealtRequirement : DarkCloud2Requirement
    {
        public DamageDealtRequirement()
            : this(null)
        {
        }

        public DamageDealtRequirement(DarkCloud2EffectParams Params)
            : base(DamageDealtName, Params)
        {
        }

        public override BaseSkillRequirement Copy()
        {
            return new DamageDealtRequirement(Params);
        }
    }
}
