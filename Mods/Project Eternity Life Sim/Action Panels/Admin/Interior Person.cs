namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A townsperson tied to the surveyed building: they live in it, work in it, or stand in it now.
    sealed class InteriorPerson
    {
        public readonly TownPerson Person;
        // The loaded body, or null when the person is not in a loaded chunk.
        public readonly PlayerCharacter Body;
        public readonly bool LivesHere;
        public readonly bool WorksHere;
        public readonly bool IsHere;

        public InteriorPerson(TownPerson Person, PlayerCharacter Body, bool LivesHere, bool WorksHere, bool IsHere)
        {
            this.Person = Person;
            this.Body = Body;
            this.LivesHere = LivesHere;
            this.WorksHere = WorksHere;
            this.IsHere = IsHere;
        }
    }
}
