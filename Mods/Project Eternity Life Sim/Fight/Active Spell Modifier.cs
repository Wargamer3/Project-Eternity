namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A typed bonus, or a penalty when negative, an active spell gives each creature it affects, such as a +1 status bonus to attack rolls.
    public class ActiveSpellModifier
    {
        // Status, Circumstance or Item, or Untyped for Healing Received, Hardness, and penalties to AC and saves. Only the best bonus and the worst penalty of a kind apply
        // to a roll.
        public readonly string Kind;
        public readonly int Value;
        // The rolls it changes, separated by commas, with the names the conditions use: Attack, AC, Fortitude, Reflex, Will, Speed (in feet).
        public readonly string Rolls;

        public ActiveSpellModifier(string Kind, int Value, string Rolls)
        {
            this.Kind = Kind;
            this.Value = Value;
            this.Rolls = Rolls;
        }
    }
}
