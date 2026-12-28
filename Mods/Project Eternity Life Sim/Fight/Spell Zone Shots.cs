namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a zone does to the ranged attacks that pass through it: a penalty to their attack rolls, as in a storm, or another distance to count, as through a lens.
    public sealed class SpellZoneShots
    {
        public readonly int AttackPenalty;
        // The penalty is only for the attacks made with a weapon.
        public readonly bool HindersOnlyWeapons;
        // How much closer the target counts for the allies of the spell user, and how much farther for its enemies out of the zone.
        public readonly int AllyRangeFeet;
        public readonly int FoeRangeFeet;

        public SpellZoneShots(int AttackPenalty, bool HindersOnlyWeapons, int AllyRangeFeet, int FoeRangeFeet)
        {
            this.AttackPenalty = AttackPenalty;
            this.HindersOnlyWeapons = HindersOnlyWeapons;
            this.AllyRangeFeet = AllyRangeFeet;
            this.FoeRangeFeet = FoeRangeFeet;
        }

        public bool ChangesRange()
        {
            return AllyRangeFeet != 0 || FoeRangeFeet != 0;
        }
    }
}
