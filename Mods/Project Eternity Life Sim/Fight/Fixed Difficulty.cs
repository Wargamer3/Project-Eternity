namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A DC written for what a creature does, instead of the DC of its class or of its spells, as that of a dragon's breath or of an item it activates.
    public sealed class FixedDifficulty
    {
        // The conditions that lower every check and DC of a creature lower this one.
        private const string DifficultyRollName = "DC";

        private readonly int DifficultyClass;
        private readonly bool LoweredByUserConditions;

        public FixedDifficulty(int DifficultyClass, bool LoweredByUserConditions)
        {
            this.DifficultyClass = DifficultyClass;
            this.LoweredByUserConditions = LoweredByUserConditions;
        }

        public int GetDifficultyClass(PlayerCharacter SpellUser)
        {
            if (LoweredByUserConditions)
            {
                return DifficultyClass - SpellUser.Combat.StatusPenalty(DifficultyRollName);
            }

            return ClassDifficulty.GetItemDC(SpellUser, DifficultyClass);
        }
    }
}
