namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The end a creature puts to its own stance, whose cost is paid.
    public sealed class EncounterStanceDismissal : EncounterSequence
    {
        private readonly Skirmish Fight;
        private readonly PlayerCharacter StanceUser;

        public EncounterStanceDismissal(Skirmish Fight, PlayerCharacter StanceUser)
        {
            this.Fight = Fight;
            this.StanceUser = StanceUser;
        }

        public override void PlayStages()
        {
            StanceUser.Combat.EndStance();
            Fight.Report(new CombatLogLine().AddCombatant(StanceUser).AddText(" dismisses their stance."));
            IsComplete = true;
        }
    }
}
