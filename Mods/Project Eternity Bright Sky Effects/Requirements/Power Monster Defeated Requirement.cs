using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The weapon beat a monster.
    /// </summary>
    public sealed class PowerMonsterDefeatedRequirement : WeaponPowerRequirement
    {
        public PowerMonsterDefeatedRequirement()
            : this(null)
        {
        }

        public PowerMonsterDefeatedRequirement(WeaponPowerParams Params)
            : base(MonsterDefeatedName, Params)
        {
        }

        public override BaseSkillRequirement Copy()
        {
            return new PowerMonsterDefeatedRequirement(Params);
        }
    }
}
