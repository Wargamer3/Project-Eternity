namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// How the Strikes a spell has its user make go together: none raises the multiple attack penalty of the others, which counts them once they are all made.
    /// </summary>
    public sealed class SpellStrikeGroupRules
    {
        // False for Strikes that count one after the other, as usual.
        public bool IsRequested;
        // One attack roll is compared to the AC of each creature, as one wide swing.
        public bool SharesAttackRoll;
        // The damage is rolled once for all of them.
        public bool SharesDamageRoll;
        // One projectile goes through all the creatures: one shot is spent, and none of them gives cover to the others.
        public bool SharesProjectile;
        // How far from the first creature the others can be. 0 for any distance.
        public int SpacingFeet;
        // How many attacks they count as for the multiple attack penalty. 0 for as many as there are Strikes.
        public int CountedAttacks;
        // Their attack rolls already used good fortune: nothing rerolls them.
        public bool UsesFortune;

        public void Clear()
        {
            IsRequested = false;
            SharesAttackRoll = false;
            SharesDamageRoll = false;
            SharesProjectile = false;
            SpacingFeet = 0;
            CountedAttacks = 0;
            UsesFortune = false;
        }
    }
}
