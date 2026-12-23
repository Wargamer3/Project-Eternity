namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How many of its user's turns a spell lasts once its target got the degree, as 1 after a success at its save.
    public sealed class SpellResultDuration
    {
        public readonly string When;
        public readonly int Rounds;

        public SpellResultDuration(string When, int Rounds)
        {
            this.When = When;
            this.Rounds = Rounds;
        }
    }
}
