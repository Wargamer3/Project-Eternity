namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A mark a lasting spell keeps on a creature for a time (ActiveSpell.HasMark).
    public sealed class CreatureMark
    {
        public readonly PlayerCharacter Creature;
        public readonly string MarkName;
        public readonly SpellClock Clock;
        // The creature can't attack those the spell affects while it has the mark.
        public readonly bool BarsAttacks;

        public CreatureMark(PlayerCharacter Creature, string MarkName, SpellClock Clock, bool BarsAttacks)
        {
            this.Creature = Creature;
            this.MarkName = MarkName;
            this.Clock = Clock;
            this.BarsAttacks = BarsAttacks;
        }
    }
}
