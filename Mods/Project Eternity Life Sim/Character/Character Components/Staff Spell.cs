namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A spell of a staff's list, cast from the staff at its rank by expending as many charges, or none for a cantrip.
    public sealed class StaffSpell
    {
        // 0 for a cantrip, heightened as the caster's cantrips are.
        public readonly int Rank;
        public readonly string SpellPath;

        public StaffSpell(int Rank, string SpellPath)
        {
            this.Rank = Rank;
            this.SpellPath = SpellPath;
        }
    }
}
