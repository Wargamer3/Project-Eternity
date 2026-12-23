namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Moves a creature the way the attacker chooses once its save against it is known, unless it succeeded.
    public sealed class EncounterSaveMovement : EncounterSequence
    {
        private readonly Skirmish Fight;
        private readonly PlayerCharacter Attacker;
        private readonly PlayerCharacter Target;
        private readonly string SaveType;
        private readonly DefensiveSave MovementSave;
        private readonly int DistanceFeet;
        private EncounterChosenMovement ChosenMovement;

        public EncounterSaveMovement(Skirmish Fight, PlayerCharacter Attacker, PlayerCharacter Target, string SaveType, DefensiveSave MovementSave, int DistanceFeet)
        {
            this.Fight = Fight;
            this.Attacker = Attacker;
            this.Target = Target;
            this.SaveType = SaveType;
            this.MovementSave = MovementSave;
            this.DistanceFeet = DistanceFeet;
        }

        public override void PlayStages()
        {
            if (!MovementSave.HasResult())
            {
                return;
            }

            if (ChosenMovement == null)
            {
                StrikeDegree SaveDegree = MovementSave.GetResult().Degree;
                Fight.ReportOutcome(new CombatLogLine().AddCombatant(Target).AddText(" rolled ").AddAction(SaveType).AddText(" (DC ").AddNumber(MovementSave.DC).AddText("): ").AddDegree(SaveDegree)
                    .AddText("."));
                if (SaveDegree == StrikeDegree.Success || SaveDegree == StrikeDegree.CriticalSuccess || Attacker.Combat.CombatEncounter == null)
                {
                    IsComplete = true;
                    return;
                }

                ChosenMovement = new EncounterChosenMovement(Attacker.Combat.CombatEncounter, Attacker, Target, DistanceFeet, new SpellMovementStopRule(Attacker, new StrikeRoll()));
            }

            ChosenMovement.PlayStages();
            IsComplete = ChosenMovement.IsComplete;
        }
    }
}
