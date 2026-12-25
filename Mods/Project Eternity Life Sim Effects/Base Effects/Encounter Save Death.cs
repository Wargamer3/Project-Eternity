namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Kills a creature once its save against it is known, unless it succeeded. The other creatures are asked about its death, which one of them can prevent.
    public sealed class EncounterSaveDeath : EncounterSequence
    {
        private readonly Skirmish Fight;
        private readonly PlayerCharacter Target;
        private readonly string SaveType;
        private readonly DefensiveSave DeathSave;
        private EncounterDeath StartedDeath;

        public EncounterSaveDeath(Skirmish Fight, PlayerCharacter Target, string SaveType, DefensiveSave DeathSave)
        {
            this.Fight = Fight;
            this.Target = Target;
            this.SaveType = SaveType;
            this.DeathSave = DeathSave;
        }

        public override void PlayStages()
        {
            if (!DeathSave.HasResult())
            {
                return;
            }

            if (StartedDeath == null)
            {
                StrikeDegree SaveDegree = DeathSave.GetResult().Degree;
                Fight.ReportOutcome(new CombatLogLine().AddCombatant(Target).AddText(" rolled ").AddAction(SaveType).AddText(" (DC ").AddNumber(DeathSave.DC).AddText("): ").AddDegree(SaveDegree)
                    .AddText("."));
                if (SaveDegree == StrikeDegree.Success || SaveDegree == StrikeDegree.CriticalSuccess || Target.CurrentHP <= 0)
                {
                    IsComplete = true;
                    return;
                }

                if (Target.LivesByMaster())
                {
                    Fight.KillAtOnce(Target);
                    IsComplete = true;
                    return;
                }

                Target.CurrentHP = 0;
                StartedDeath = new EncounterDeath(Fight, new CreatureDeath(Target, CreatureDeath.DeathCauses.KillingEffect));
            }

            StartedDeath.PlayStages();
            IsComplete = StartedDeath.IsComplete;
        }
    }
}
