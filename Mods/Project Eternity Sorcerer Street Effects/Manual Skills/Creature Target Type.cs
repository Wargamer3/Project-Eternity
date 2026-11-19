using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetCreatureTargetType : SorcererStreetCreatureSpellTarget
    {
        public static string Name = "Sorcerer Street Creature";

        public SorcererStreetCreatureTargetType()
            : this(null)
        {

        }

        public SorcererStreetCreatureTargetType(SorcererStreetBattleParams Context)
            : base(Name, true, Context)
        {
        }

        public override ManualSkillTarget Copy()
        {
            return new SorcererStreetCreatureTargetType(Params);
        }

        public override void CopyMembers(ManualSkillTarget Copy)
        {
        }
    }
}
