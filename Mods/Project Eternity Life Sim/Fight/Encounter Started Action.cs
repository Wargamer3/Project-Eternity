namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// An action whose cost is paid: its start (EncounterActionStart), then what it does unless its start made its user waste it.
    /// </summary>
    public sealed class EncounterStartedAction : EncounterSequence
    {
        private readonly CreatureAction StartedAction;
        private readonly EncounterActionStart ActionStart;
        private readonly EncounterSequence ActionSequence;

        public EncounterStartedAction(Skirmish Fight, CreatureAction StartedAction, EncounterSequence ActionSequence)
        {
            this.StartedAction = StartedAction;
            this.ActionSequence = ActionSequence;
            ActionStart = new EncounterActionStart(Fight, StartedAction);
        }

        public override void PlayStages()
        {
            if (!ActionStart.IsComplete)
            {
                ActionStart.PlayStages();
                if (!ActionStart.IsComplete)
                {
                    return;
                }
            }

            if (StartedAction.IsWasted)
            {
                IsComplete = true;
                return;
            }

            ActionSequence.PlayStages();
            IsComplete = ActionSequence.IsComplete;
        }
    }
}
