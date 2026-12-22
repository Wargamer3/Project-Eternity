namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A creature landing from a fall that would hurt it, while the creatures are asked about it (EncounterLanding): how far it fell, the damage the fall deals it
    /// past its resistances, and whether a reaction prevented that damage, as one that slows its fall.
    /// </summary>
    public sealed class FallLanding
    {
        public readonly PlayerCharacter Creature;
        public readonly float FallFeet;
        public readonly int Damage;
        public bool IsDamagePrevented;

        public FallLanding(PlayerCharacter Creature, float FallFeet, int Damage)
        {
            this.Creature = Creature;
            this.FallFeet = FallFeet;
            this.Damage = Damage;
        }
    }
}
