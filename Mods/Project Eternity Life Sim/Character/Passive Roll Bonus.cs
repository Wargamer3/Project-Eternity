namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A bonus a character always has to some rolls or DCs, by their names (RollNames), separated by commas, or to the checks that have a trait (CheckTraits), by its name.
    // Only the best one of a kind counts.
    public sealed class PassiveRollBonus
    {
        public readonly string Kind;
        public readonly int Value;
        public readonly string Rolls;

        public PassiveRollBonus(string Kind, int Value, string Rolls)
        {
            this.Kind = Kind;
            this.Value = Value;
            this.Rolls = Rolls;
        }
    }
}
