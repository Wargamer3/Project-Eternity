namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The companion that lives by the life of the character acting takes the hand: with actions added to theirs, or with those the character has left, and it gives back what
    // it doesn't use.
    public sealed class EncounterSharedActions : EncounterSequence
    {
        private readonly Skirmish Fight;
        private readonly PlayerCharacter Companion;
        private readonly int AddedActions;

        public EncounterSharedActions(Skirmish Fight, PlayerCharacter Companion, int AddedActions)
        {
            this.Fight = Fight;
            this.Companion = Companion;
            this.AddedActions = AddedActions;
        }

        public override void PlayStages()
        {
            if (AddedActions > 0)
            {
                Fight.LendActions(Companion, AddedActions, true);
            }
            else
            {
                Fight.ShareActions(Companion);
            }

            IsComplete = true;
        }
    }
}
