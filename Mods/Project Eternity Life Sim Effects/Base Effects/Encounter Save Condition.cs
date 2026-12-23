namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Gives a creature a condition once its save against it is known, unless it succeeded.
    public sealed class EncounterSaveCondition : EncounterSequence
    {
        private readonly Skirmish Fight;
        private readonly PlayerCharacter Attacker;
        private readonly PlayerCharacter Target;
        private readonly string SaveType;
        private readonly DefensiveSave ConditionSave;
        private readonly RollCondition GivenCondition;
        // How many rounds the condition lasts on a critical failure when it has a duration of its own.
        private readonly int CriticalFailureRounds;

        public EncounterSaveCondition(Skirmish Fight, PlayerCharacter Attacker, PlayerCharacter Target, string SaveType, DefensiveSave ConditionSave, RollCondition GivenCondition,
            int CriticalFailureRounds)
        {
            this.Fight = Fight;
            this.Attacker = Attacker;
            this.Target = Target;
            this.SaveType = SaveType;
            this.ConditionSave = ConditionSave;
            this.GivenCondition = GivenCondition;
            this.CriticalFailureRounds = CriticalFailureRounds;
        }

        public override void PlayStages()
        {
            if (!ConditionSave.HasResult())
            {
                return;
            }

            IsComplete = true;
            StrikeDegree SaveDegree = ConditionSave.GetResult().Degree;
            CombatLogLine SaveLine = new CombatLogLine().AddCombatant(Target).AddText(" rolled ").AddAction(SaveType).AddText(" (DC ").AddNumber(ConditionSave.DC).AddText("): ").AddDegree(SaveDegree);
            if (SaveDegree == StrikeDegree.Success || SaveDegree == StrikeDegree.CriticalSuccess)
            {
                Fight.ReportOutcome(SaveLine.AddText("."));
                return;
            }

            if (SaveDegree == StrikeDegree.CriticalFailure && GivenCondition.Clock.Length == 0)
            {
                GivenCondition.Rounds = CriticalFailureRounds;
            }

            Target.Combat.TakeCondition(GivenCondition, Attacker);
            Fight.ReportOutcome(SaveLine.AddText(", and is ").AddCondition(GivenCondition.Name.ToLowerInvariant()).AddText("."));
        }
    }
}
