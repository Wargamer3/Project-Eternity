namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The luck of a creature that rolled a failed save again, which its allies near it have too against the same effect.
    public sealed class SharedReroll
    {
        private readonly PlayerCharacter LuckyCreature;
        private readonly int DistanceFeet;

        public SharedReroll(PlayerCharacter LuckyCreature, int DistanceFeet)
        {
            this.LuckyCreature = LuckyCreature;
            this.DistanceFeet = DistanceFeet;
        }

        public bool Helps(Skirmish Fight, PlayerCharacter Creature)
        {
            return Creature != LuckyCreature && Fight.Relations.IsAllied(LuckyCreature, Creature)
                && CombatFrame.Distance(LuckyCreature, Creature) <= OverworldEncounter.GetReachUnits(LuckyCreature, Creature, DistanceFeet);
        }
    }
}
