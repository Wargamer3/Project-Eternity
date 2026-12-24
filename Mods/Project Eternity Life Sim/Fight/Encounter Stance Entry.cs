namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A stance action whose cost is paid, and the slot or Focus Point of one cast as a spell: its user enters the stance unless its start wastes it. What follows the use of a
    // stance action follows one that was disrupted too.
    public sealed class EncounterStanceEntry : EncounterSequence
    {
        private readonly OverworldEncounter Encounter;
        private readonly PlayerCharacter StanceUser;
        private readonly CharacterCapability StanceCapability;
        private readonly CreatureAction StanceAction;
        private readonly EncounterActionStart ActionStart;

        public EncounterStanceEntry(OverworldEncounter Encounter, PlayerCharacter StanceUser, CharacterCapability StanceCapability, CreatureAction StanceAction)
        {
            this.Encounter = Encounter;
            this.StanceUser = StanceUser;
            this.StanceCapability = StanceCapability;
            this.StanceAction = StanceAction;
            ActionStart = new EncounterActionStart(Encounter.Fight, StanceAction);
        }

        public override void PlayStages()
        {
            ActionStart.PlayStages();
            if (!ActionStart.IsComplete)
            {
                return;
            }

            if (!StanceAction.IsWasted)
            {
                StanceUser.Combat.EnterStance(StanceUser.Combat.GetKnownStance(StanceCapability), StanceCapability.RelativePath);
                Encounter.Fight.Report(new CombatLogLine().AddCombatant(StanceUser).AddText(" enters ").AddAction(StanceCapability.Name).AddText("."));
            }

            Encounter.ActivateStanceUseSkills(StanceUser, StanceCapability);
            IsComplete = true;
        }
    }
}
