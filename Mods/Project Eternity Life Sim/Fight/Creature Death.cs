namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A creature that would die in a fight, held while the creatures are asked about it (EncounterDeath): what would kill it, and whether a reaction kept it alive.
    /// </summary>
    public sealed class CreatureDeath
    {
        // Dying: its dying condition reached the value it dies at. MassiveDamage: it took twice its maximum Hit Points at once. ZeroHitPoints: a creature of the
        // bestiary brought to 0 Hit Points. KillingEffect: an effect kills it, as a death effect.
        public enum DeathCauses : byte { None, Dying, MassiveDamage, ZeroHitPoints, KillingEffect }

        public readonly PlayerCharacter Creature;
        public readonly DeathCauses Cause;
        public bool IsPrevented;
        // The dying value the creature had before the recovery check it dies of. 0 for a death that doesn't come from one.
        public int DyingValueBeforeCheck;
        // What prevented the death already gave the creature its dying value, as another recovery check.
        public bool KeepsDyingValue;

        public CreatureDeath(PlayerCharacter Creature, DeathCauses Cause)
        {
            this.Creature = Creature;
            this.Cause = Cause;
        }
    }
}
