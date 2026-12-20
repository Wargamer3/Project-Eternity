namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How a spell hinders the move a creature is starting, at a degree of its save, as illusions that lead a striding creature astray:
    // every square counts as difficult terrain for the move, or the spell user chooses where the move goes.
    public sealed class SpellMovementHindrance
    {
        public enum Hindrances : byte { DifficultTerrain, SpellUserChoosesDestination }

        // The result that hinders the move, as a spell condition names it.
        public readonly string When;
        public readonly Hindrances Hindrance;

        public SpellMovementHindrance(string When, Hindrances Hindrance)
        {
            this.When = When;
            this.Hindrance = Hindrance;
        }
    }
}
