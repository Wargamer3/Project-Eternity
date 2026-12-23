namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A fall a spell makes a creature take at a degree of its result, such as a drop through a portal or a launch into the air, where the creature stands.
    public sealed class SpellFall
    {
        // The result that makes the creature fall, as a spell condition names it.
        public readonly string When;
        public readonly int FallFeet;
        public readonly FallArrest Arrest;

        public SpellFall(string When, int FallFeet, FallArrest Arrest)
        {
            this.When = When;
            this.FallFeet = FallFeet;
            this.Arrest = Arrest;
        }
    }
}
