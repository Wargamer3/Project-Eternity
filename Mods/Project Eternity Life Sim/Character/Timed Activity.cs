namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Something a character spends minutes or hours on where it stands, as a Refocus, the study of a spell or a long cast. CharacterTimedActivity counts its time.
    /// </summary>
    public abstract class TimedActivity
    {
        /// <summary>What the character does, as its log and the character page say it, such as Refocusing.</summary>
        public readonly string Name;
        public readonly double Hours;

        protected TimedActivity(string Name, double Hours)
        {
            this.Name = Name;
            this.Hours = Hours;
        }

        /// <summary>True while the character still has what the activity needs, as the writing it studies.</summary>
        public abstract bool CanGoOn(PlayerCharacter Character);

        /// <summary>Gives the character what it spent the time for.</summary>
        public abstract void Complete(PlayerCharacter Character);
    }
}
