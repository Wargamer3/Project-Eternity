namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A spell the character failed to learn for a source at a level. It can try again once it gains a level.
    public sealed class FailedSpellStudy
    {
        public readonly string SpellPath;
        public readonly string SourceName;
        public readonly int Level;

        public FailedSpellStudy(string SpellPath, string SourceName, int Level)
        {
            this.SpellPath = SpellPath;
            this.SourceName = SourceName;
            this.Level = Level;
        }
    }
}
