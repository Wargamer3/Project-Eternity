namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the feats of a character change to the way it steals. Its passive effects fill it again each time they are read.
    public sealed class TheftTraining
    {
        // It empties pockets as easily as a pouch left open.
        public bool PicksPockets;
        // What those who look on lose to notice a theft that succeeds.
        public int ObserverPenalty;
        // It can take what the victim wears or holds, given time.
        public bool TakesWornItems;
        // It keeps what it hides on the move, with Thievery instead of Stealth.
        public bool HidesWithThievery;
        // The guards have a harder time to find what it hides, the more so the better it is at Stealth.
        public bool IsSmuggler;

        public void Clear()
        {
            PicksPockets = false;
            ObserverPenalty = 0;
            TakesWornItems = false;
            HidesWithThievery = false;
            IsSmuggler = false;
        }

        // The lowest roll of the die that counts for something it hides.
        public int GetLowestSmugglingRoll(PlayerCharacter Character)
        {
            if (!IsSmuggler)
            {
                return 1;
            }

            switch (Character.Combat.GetSkillRank("Stealth"))
            {
                case Proficiency.ProficiencyRanks.Legendary:
                    return 20;

                case Proficiency.ProficiencyRanks.Master:
                    return 15;

                default:
                    return 10;
            }
        }
    }
}
