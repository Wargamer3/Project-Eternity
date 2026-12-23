namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a spell gives for a time on the degree of a result, as a bonus for 1 round after a critical success: when, to whom and for how long.
    public class SpellTimedGift
    {
        public readonly string When;
        // It goes to the spell user instead of the creature the spell acts on.
        public readonly bool GoesToSpellUser;
        public readonly SpellClock.ClockEnds ClockEnd;
        public readonly int TurnCount;

        public SpellTimedGift(string When, bool GoesToSpellUser, SpellClock.ClockEnds ClockEnd, int TurnCount)
        {
            this.When = When;
            this.GoesToSpellUser = GoesToSpellUser;
            this.ClockEnd = ClockEnd;
            this.TurnCount = TurnCount;
        }

        public bool IsGivenAt(StrikeDegree Degree)
        {
            return FightRoll.ConditionMatches(When, Degree);
        }

        public PlayerCharacter GetBearer(PlayerCharacter SpellUser, PlayerCharacter Creature)
        {
            if (GoesToSpellUser)
            {
                return SpellUser;
            }

            return Creature;
        }

        public SpellClock StartClock(PlayerCharacter Bearer, PlayerCharacter SpellUser, Skirmish Fight)
        {
            return new SpellClock(ClockEnd, TurnCount, Bearer, SpellUser, Fight);
        }
    }
}
