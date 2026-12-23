namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creature spends an Interact action at ending the first of its conditions that end that way. Each one spent counts; the last ends the condition.
    public sealed class EndConditionManeuver : EncounterManeuver
    {
        public EndConditionManeuver()
            : base(true, true, false, true)
        {
        }

        public override bool CanUse(PlayerCharacter Character)
        {
            return ConditionRules.GetInteractEndableCondition(Character) != null;
        }

        public override bool CanTarget(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target)
        {
            return Target == Character && CanUse(Character);
        }

        public override void Apply(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, int Natural)
        {
            ActiveCondition EndedCondition = ConditionRules.GetInteractEndableCondition(Character);
            if (EndedCondition.InteractionCheck.Length > 0)
            {
                int Modifier = ConditionRules.GetInteractionCheckModifier(Character, EndedCondition.InteractionCheck);
                StrikeDegree Degree = LifeSimCombatOperations.RollCheck(Character, CheckEvent.CheckKinds.Skill, EndedCondition.InteractionCheck, Natural, Modifier, 0, EndedCondition.SourceDifficulty);
                if (Degree != StrikeDegree.Success && Degree != StrikeDegree.CriticalSuccess)
                {
                    Fight.Report(new CombatLogLine().AddCombatant(Character).AddText(" fails the ").AddAction(EndedCondition.InteractionCheck).AddText(" check to end ")
                        .AddCondition(EndedCondition.Name).AddText("."));
                    return;
                }
            }

            if (BattleCondition.Listed(EndedCondition.Flag, ConditionRules.InteractionLowersValueFlag) && EndedCondition.Value > 1)
            {
                EndedCondition.Value--;
                Fight.Report(new CombatLogLine().AddCombatant(Character).AddText("'s ").AddCondition(EndedCondition.Name).AddText(" goes down to ").AddNumber(EndedCondition.Value).AddText("."));
                return;
            }

            EndedCondition.InteractionsToEnd--;
            if (EndedCondition.InteractionsToEnd <= 0)
            {
                Character.Combat.EndCondition(EndedCondition);
                Fight.Report(new CombatLogLine().AddCombatant(Character).AddText(" ends ").AddCondition(EndedCondition.Name).AddText("."));
            }
            else
            {
                Fight.Report(new CombatLogLine().AddCombatant(Character).AddText(" works at ending ").AddCondition(EndedCondition.Name).AddText(": ")
                    .AddNumber(EndedCondition.InteractionsToEnd).AddText(" more Interact action."));
            }
        }
    }
}
