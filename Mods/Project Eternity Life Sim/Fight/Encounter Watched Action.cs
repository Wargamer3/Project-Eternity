namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// An action without a motion whose cost is paid, as a Point Out: the combatants watching its user react first when it is a manipulate action, then it takes effect
    /// unless one of them interrupts it.
    /// </summary>
    public abstract class EncounterWatchedAction : EncounterSequence
    {
        // Null for an action nobody reacts to.
        private readonly EncounterWatcherReactions WatcherReactions;

        protected EncounterWatchedAction(OverworldEncounter Encounter, PlayerCharacter ActionUser, CharacterCapability Capability)
        {
            if (SaveEffect.HasTraitName(Capability.ListTraitsRelativePath, "Manipulate"))
            {
                WatcherReactions = new EncounterWatcherReactions(Encounter, ActionUser, EncounterWatcherReactions.Openings.ManipulateAction);
            }
        }

        public override void PlayStages()
        {
            if (WatcherReactions != null)
            {
                WatcherReactions.PlayStages();
                if (!WatcherReactions.IsComplete)
                {
                    return;
                }
            }

            if (WatcherReactions == null || !WatcherReactions.IsInterrupted)
            {
                TakeEffect();
            }

            IsComplete = true;
        }

        protected abstract void TakeEffect();
    }
}
