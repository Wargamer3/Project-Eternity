namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creature spends an action on the save of the first of its conditions that allows it, as retching when sickened: a success lowers the condition.
    public sealed class RecoverFromConditionManeuver : EncounterManeuver
    {
        public RecoverFromConditionManeuver()
            : base(true, true, false, true)
        {
        }

        public override bool CanUse(PlayerCharacter Character)
        {
            return ConditionRules.GetActionRecoverableCondition(Character) != null;
        }

        public override bool CanTarget(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target)
        {
            return Target == Character && CanUse(Character);
        }

        public override void Apply(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, int Natural)
        {
            ConditionRules.AttemptActionRecoverySave(Character, ConditionRules.GetActionRecoverableCondition(Character), Fight, Natural);
        }
    }
}
