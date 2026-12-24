using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Gives a creature conditions once its save against them is known, unless it succeeded.
    public sealed class EncounterSaveCondition : EncounterSequence
    {
        private readonly Skirmish Fight;
        private readonly PlayerCharacter Attacker;
        private readonly PlayerCharacter Target;
        private readonly string SaveType;
        private readonly DefensiveSave ConditionSave;
        private readonly List<RollCondition> ListGivenCondition;
        // How many rounds the first condition lasts on a critical failure when it has a duration of its own.
        private readonly int CriticalFailureRounds;

        public EncounterSaveCondition(Skirmish Fight, PlayerCharacter Attacker, PlayerCharacter Target, string SaveType, DefensiveSave ConditionSave,
            List<RollCondition> ListGivenCondition, int CriticalFailureRounds)
        {
            this.Fight = Fight;
            this.Attacker = Attacker;
            this.Target = Target;
            this.SaveType = SaveType;
            this.ConditionSave = ConditionSave;
            this.ListGivenCondition = ListGivenCondition;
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

            RollCondition MainCondition = ListGivenCondition[0];
            if (SaveDegree == StrikeDegree.CriticalFailure && MainCondition.Clock.Length == 0)
            {
                MainCondition.Rounds = CriticalFailureRounds;
            }

            foreach (RollCondition GivenCondition in ListGivenCondition)
            {
                Target.Combat.TakeCondition(GivenCondition, Attacker);
            }

            Fight.ReportOutcome(SaveLine.AddText(", and is ").AddCondition(MainCondition.Name.ToLowerInvariant()).AddText("."));
        }
    }
}
