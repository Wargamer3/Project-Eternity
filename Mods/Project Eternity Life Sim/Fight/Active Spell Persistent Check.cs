namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The flat check DC that ends the persistent damage of some types for the creatures the spell affects, as skin that sheds acid.
    public sealed class ActiveSpellPersistentCheck
    {
        // The types of damage, separated by |.
        public readonly string DamageTypes;
        public readonly int DifficultyClass;

        public ActiveSpellPersistentCheck(string DamageTypes, int DifficultyClass)
        {
            this.DamageTypes = DamageTypes;
            this.DifficultyClass = DifficultyClass;
        }
    }
}
