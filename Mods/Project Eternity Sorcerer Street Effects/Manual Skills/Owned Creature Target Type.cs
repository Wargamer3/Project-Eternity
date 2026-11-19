using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetOwnedCreatureTargetType : SorcererStreetCreatureSpellTarget
    {
        public static string Name = "Sorcerer Street Owned Creature";

        public SorcererStreetOwnedCreatureTargetType()
            : this(null)
        {

        }

        public SorcererStreetOwnedCreatureTargetType(SorcererStreetBattleParams Context)
            : base(Name, true, Context)
        {
        }

        public override bool CanActivateOnTarget(ManualSkill Spell)
        {
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            return (SpellContext.Terrain == null || SpellContext.Terrain.PlayerOwner == SpellContext.SpellUser) && base.CanActivateOnTarget(Spell);
        }


        public override ManualSkillTarget Copy()
        {
            return new SorcererStreetOwnedCreatureTargetType(Params);
        }

        public override void CopyMembers(ManualSkillTarget Copy)
        {
        }
    }
}
