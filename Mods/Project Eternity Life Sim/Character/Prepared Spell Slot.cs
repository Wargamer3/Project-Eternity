namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A spell slot of a prepared caster, with the spell prepared in it today and the spell its next daily preparations prepare.
    public sealed class PreparedSpellSlot
    {
        // 0 for a cantrip, which is never spent.
        public readonly int Rank;
        // The list whose spells alone the slot holds, such as a curriculum. Empty for any spell.
        public readonly string SpellListName;
        // Empty when nothing is prepared in the slot.
        public string SpellPath;
        public string PlannedSpellPath;
        public bool IsSpent;

        public PreparedSpellSlot(int Rank, string SpellListName, string PlannedSpellPath)
        {
            this.Rank = Rank;
            this.SpellListName = SpellListName;
            this.PlannedSpellPath = PlannedSpellPath;
            SpellPath = string.Empty;
        }
    }
}
