namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A piece of the rules that can take more than one frame: it stops while it waits for an answer or for another sequence, and goes on when its stages are played again.
    /// Start it with Skirmish.StartSequence, which hands it to the encounter while it is not complete.
    /// </summary>
    public abstract class EncounterSequence
    {
        public bool IsComplete;
        // The creature that does what it plays.
        public PlayerCharacter Participant;

        /// <summary>Plays the stages in order and stops at the first one that has to wait. Called again every frame until IsComplete is set.</summary>
        public abstract void PlayStages();
    }
}
