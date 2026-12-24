namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A mark a lasting spell puts on a creature, or takes from it, which the spell's own skills read later (CreatureMark), as a creature its flash blinded already.
    public sealed class SpellCreatureMark : SpellTimedGift
    {
        public readonly string MarkName;
        public readonly bool Removes;
        public readonly bool BarsAttacks;
        // The creature that gets it, as an attacker the target of the spell saves against. Null for the one the spell acts on, or its user.
        private readonly PlayerCharacter MarkedCreature;

        public SpellCreatureMark(string When, bool GoesToSpellUser, SpellClock.ClockEnds ClockEnd, int TurnCount, string MarkName, bool Removes, bool BarsAttacks, PlayerCharacter MarkedCreature)
            : base(When, GoesToSpellUser, ClockEnd, TurnCount)
        {
            this.MarkedCreature = MarkedCreature;
            this.MarkName = MarkName;
            this.Removes = Removes;
            this.BarsAttacks = BarsAttacks;
        }

        public PlayerCharacter GetMarkedCreature(PlayerCharacter SpellUser, PlayerCharacter Creature)
        {
            if (MarkedCreature != null)
            {
                return MarkedCreature;
            }

            return GetBearer(SpellUser, Creature);
        }
    }
}
