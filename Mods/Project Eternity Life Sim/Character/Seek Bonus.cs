namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A circumstance bonus of a character with sharp senses to Seek the creatures near it.
    public sealed class SeekBonus
    {
        public readonly int Bonus;
        public readonly int DistanceFeet;
        // It comes from its ears, so a deafened character loses it.
        public readonly bool NeedsHearing;

        public SeekBonus(int Bonus, int DistanceFeet, bool NeedsHearing)
        {
            this.Bonus = Bonus;
            this.DistanceFeet = DistanceFeet;
            this.NeedsHearing = NeedsHearing;
        }
    }
}
