namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A Hide whose cost is paid.
    public sealed class EncounterHideAction : EncounterSequence
    {
        private readonly Skirmish Fight;
        private readonly PlayerCharacter Creature;
        private readonly string ActionName;
        private readonly int Natural;

        public EncounterHideAction(Skirmish Fight, PlayerCharacter Creature, string ActionName, int Natural)
        {
            this.Fight = Fight;
            this.Creature = Creature;
            this.ActionName = ActionName;
            this.Natural = Natural;
        }

        public override void PlayStages()
        {
            EncounterHide.RollAgainstObservers(Fight, Creature, ActionName, Natural);
            IsComplete = true;
        }
    }
}
