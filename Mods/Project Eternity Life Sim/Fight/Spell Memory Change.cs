namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // For how long the user of an action remembers a creature from now on, by the result of its check against it (SpellCreatureMemory), as a fright that wears off sooner.
    public sealed class SpellMemoryChange
    {
        private readonly string MemoryName;
        private readonly string When;
        // 0 to forget the creature.
        private readonly float Hours;

        public SpellMemoryChange(string MemoryName, string When, float Hours)
        {
            this.MemoryName = MemoryName;
            this.When = When;
            this.Hours = Hours;
        }

        public void Apply(PlayerCharacter SpellUser, PlayerCharacter Creature, StrikeDegree Degree)
        {
            if (!FightRoll.ConditionMatches(When, Degree))
            {
                return;
            }

            if (Hours > 0f)
            {
                SpellUser.Combat.RememberedCreatures.Remember(MemoryName, Creature, SpellUser.SimHour + Hours);
            }
            else
            {
                SpellUser.Combat.RememberedCreatures.Forget(MemoryName, Creature);
            }
        }
    }
}
