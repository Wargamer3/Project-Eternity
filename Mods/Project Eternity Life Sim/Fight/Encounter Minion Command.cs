namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A command whose cost is paid: the minion takes the hand, with the actions the command grants.
    public sealed class EncounterMinionCommand : EncounterSequence
    {
        private readonly Skirmish Fight;
        private readonly PlayerCharacter Minion;
        private readonly int MinionActions;

        public EncounterMinionCommand(Skirmish Fight, PlayerCharacter Minion, int MinionActions)
        {
            this.Fight = Fight;
            this.Minion = Minion;
            this.MinionActions = MinionActions;
        }

        public override void PlayStages()
        {
            Fight.CommandMinion(Minion, MinionActions);
            IsComplete = true;
        }
    }
}
