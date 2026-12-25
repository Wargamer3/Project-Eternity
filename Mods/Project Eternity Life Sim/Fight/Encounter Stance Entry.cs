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
                CombatStance EnteredStance = StanceUser.Combat.GetKnownStance(StanceCapability);
                StanceUser.Combat.EnterStance(EnteredStance, StanceCapability.RelativePath);
                Encounter.Fight.Report(new CombatLogLine().AddCombatant(StanceUser).AddText(" enters ").AddAction(StanceCapability.Name).AddText("."));
                ApplySheets(EnteredStance);
            }

            Encounter.ActivateStanceUseSkills(StanceUser, StanceCapability);
            IsComplete = true;
        }

        // The sheet of the stance, or those of the stances it fuses.
        private void ApplySheets(CombatStance EnteredStance)
        {
            if (EnteredStance.ListComponent == null)
            {
                ApplySheet(EnteredStance);
                return;
            }

            foreach (CharacterCapability FusedCapability in EnteredStance.ListComponent)
            {
                ApplySheet(StanceUser.Combat.GetKnownStance(FusedCapability));
            }
        }

        private void ApplySheet(CombatStance GivingStance)
        {
            if (GivingStance.StanceSpell != null && GivingStance.StanceSpell.CastSpell.IsAction())
            {
                GivingStance.StanceSpell.ApplyStance(Encounter.Fight);
            }
        }
    }
}
