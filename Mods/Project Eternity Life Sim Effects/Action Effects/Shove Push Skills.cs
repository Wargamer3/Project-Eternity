using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Once the push of a Shove is made, activates the skills of the character that react to how it went.
    public sealed class ShovePushSkills : CombatPushRule
    {
        private readonly PlayerCharacter ShovingCharacter;

        public ShovePushSkills(PlayerCharacter ShovingCharacter)
        {
            this.ShovingCharacter = ShovingCharacter;
        }

        public override void ApplyPushResult(Skirmish Fight, CombatPushResult Result)
        {
            LifeSimCharacterParams Params = LifeSimCharacterParams.GlobalParams;
            foreach (BaseAutomaticSkill TraitSkill in ShovingCharacter.GetTraitSkills())
            {
                Params.BattleContext.Self = ShovingCharacter;
                Params.BattleContext.Opponent = Result.Target;
                Params.BattleContext.Roll = null;
                Params.BattleContext.Fight = Fight;
                Params.ShovePushContext.PushResult = Result;
                TraitSkill.AddSkillEffectsToTarget(LifeSimRequirement.AfterShovePushRequirementName);
            }
        }
    }
}
