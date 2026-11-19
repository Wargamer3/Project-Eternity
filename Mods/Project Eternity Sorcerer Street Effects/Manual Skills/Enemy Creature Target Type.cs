using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetEnemyCreatureTargetType : SorcererStreetCreatureSpellTarget
    {
        public static string Name = "Sorcerer Street Enemy Creature";

        public SorcererStreetEnemyCreatureTargetType()
            : this(null)
        {

        }

        public SorcererStreetEnemyCreatureTargetType(SorcererStreetBattleParams Context)
            : base(Name, true, Context)
        {
        }

        public override bool CanActivateOnTarget(ManualSkill Spell)
        {
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            TerrainSorcererStreet Territory = SpellContext.Terrain;
            return (Territory == null || (Territory.PlayerOwner != null && Territory.PlayerOwner != SpellContext.SpellUser)) && base.CanActivateOnTarget(Spell);
        }

        public override ManualSkillTarget Copy()
        {
            return new SorcererStreetEnemyCreatureTargetType(Params);
        }

        public override void CopyMembers(ManualSkillTarget Copy)
        {
        }
    }
}
