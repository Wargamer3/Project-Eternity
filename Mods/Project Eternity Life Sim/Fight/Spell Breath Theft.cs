namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The share of its air a creature keeps when a spell steals its breath on the degree of its result: 0 for none, and it suffocates at once.
    public sealed class SpellBreathTheft
    {
        public readonly string When;
        public readonly int KeptPercent;

        public SpellBreathTheft(string When, int KeptPercent)
        {
            this.When = When;
            this.KeptPercent = KeptPercent;
        }
    }
}
