namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How well a creature fights those it can hardly see, or not at all.
    public sealed class SightTraining
    {
        private const float AdjacentFeet = 5f;

        // It needs no flat check to target a concealed creature.
        public bool IgnoresConcealment;
        // The DC of its flat check to target a hidden creature. With one lower than usual, it isn't off-guard to such a creature either.
        public int HiddenDifficulty;
        // It senses where an undetected creature of its level or lower beside it is: that creature is only hidden from it.
        public bool LocatesAdjacentCreatures;
        // Smoke, mist and the like conceal nobody from it.
        public bool SeesThroughFog;
        // How near an ally must be for it to feel where that one is, in feet: it needs only an easy flat check to target one it can't see. 0 for one that doesn't.
        public int AllyAwarenessFeet;

        public SightTraining()
        {
            Clear();
        }

        public void Clear()
        {
            IgnoresConcealment = false;
            HiddenDifficulty = EncounterSight.HiddenDifficulty;
            LocatesAdjacentCreatures = false;
            SeesThroughFog = false;
            AllyAwarenessFeet = 0;
        }

        // The flat check it needs instead of the usual one. One against a creature it doesn't detect stays the same.
        public int GetDifficulty(int UsualDifficulty, bool IsUndetected)
        {
            if (UsualDifficulty >= EncounterSight.HiddenDifficulty && !IsUndetected && HiddenDifficulty < UsualDifficulty)
            {
                return HiddenDifficulty;
            }

            return UsualDifficulty;
        }

        // True for an ally near enough to be felt.
        public bool FeelsAlly(Skirmish Fight, PlayerCharacter Observer, PlayerCharacter Creature)
        {
            return AllyAwarenessFeet > 0 && Fight != null && Fight.Relations.IsAllied(Observer, Creature) && OverworldEncounter.IsWithinRange(Observer, Creature, AllyAwarenessFeet);
        }

        public bool Locates(PlayerCharacter Observer, PlayerCharacter Creature)
        {
            return LocatesAdjacentCreatures && Creature.Level <= Observer.Level
                && CombatFrame.Distance(Observer, Creature) <= OverworldEncounter.GetReachUnits(Observer, Creature, AdjacentFeet);
        }
    }
}
