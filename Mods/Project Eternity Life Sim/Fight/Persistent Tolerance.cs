namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The flat check DCs that end the persistent damage of some types for a creature that endures it well.
    public sealed class PersistentTolerance
    {
        // The types of damage, separated by |, or All.
        public readonly string DamageTypes;
        public readonly int DifficultyClass;
        // The DC with effective help.
        public readonly int HelpedDifficultyClass;

        public PersistentTolerance(string DamageTypes, int DifficultyClass, int HelpedDifficultyClass)
        {
            this.DamageTypes = DamageTypes;
            this.DifficultyClass = DifficultyClass;
            this.HelpedDifficultyClass = HelpedDifficultyClass;
        }
    }
}
