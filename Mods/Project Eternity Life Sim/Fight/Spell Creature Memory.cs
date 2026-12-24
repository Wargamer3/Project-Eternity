namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the user of a spell or an action remembers of each creature it reached, as those it already tried to frighten.
    public sealed class SpellCreatureMemory
    {
        public readonly string MemoryName;
        private readonly float Hours;

        public SpellCreatureMemory(string MemoryName, float Hours)
        {
            this.MemoryName = MemoryName;
            this.Hours = Hours;
        }

        public void Remember(PlayerCharacter SpellUser, PlayerCharacter Creature)
        {
            SpellUser.Combat.RememberedCreatures.Remember(MemoryName, Creature, SpellUser.SimHour + Hours);
        }
    }
}
