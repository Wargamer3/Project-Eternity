using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Once the push of a Shove is made, activates the skills of the character that react to how it went.
    public sealed class ShovePushSkills : CombatPushRule
    {
        private readonly PlayerCharacter ShovingCharacter;
        // The critical specialization of its weapon knocks the creature back, instead of a Shove.
        private readonly bool IsStrikePush;

        public ShovePushSkills(PlayerCharacter ShovingCharacter, bool FollowTriggersReactions, bool IsStrikePush)
            : base(FollowTriggersReactions)
        {
            this.ShovingCharacter = ShovingCharacter;
            this.IsStrikePush = IsStrikePush;
        }

        public override void ApplyPushResult(Skirmish Fight, CombatPushResult Result)
        {
            if (IsStrikePush && Result.MovedSteps < Result.RequestedSteps)
            {
                Fight.ReportOutcome(new CombatLogLine().AddText("Something stops ").AddCombatant(Result.Target).AddText(" after ").AddNumber(Result.MovedSteps * 5).AddText(" feet."));
            }

            LifeSimCharacterParams Params = LifeSimCharacterParams.GlobalParams;
            Params.ShovePushContext.IsStrikePush = IsStrikePush;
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
