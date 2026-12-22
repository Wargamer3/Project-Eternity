namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A resistance a spell gives each creature it reaches for a turn (TimedResistance): until the end of the turn in progress, or until the start of the creature's
    // own next turn. A Strike of the excepted material ignores it.
    public sealed class SpellTimedResistance
    {
        public readonly string DamageTypes;
        public readonly int Resistance;
        public readonly string ExceptMaterial;
        public readonly bool EndsAtOwnTurnStart;

        public SpellTimedResistance(string DamageTypes, int Resistance, string ExceptMaterial, bool EndsAtOwnTurnStart)
        {
            this.DamageTypes = DamageTypes;
            this.Resistance = Resistance;
            this.ExceptMaterial = ExceptMaterial;
            this.EndsAtOwnTurnStart = EndsAtOwnTurnStart;
        }
    }
}
