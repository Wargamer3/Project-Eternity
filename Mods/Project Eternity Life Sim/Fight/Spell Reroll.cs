namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The d20 a spell had its creature roll again when the first one showed the spell's number (CharacterActiveSpells.RerollNumber): the natural it keeps, and whether
    // it is a critical failure whatever its total, as the same number rolled twice.
    public sealed class SpellReroll
    {
        public readonly int Natural;
        public readonly bool IsCriticalFailure;

        public SpellReroll(int Natural, bool IsCriticalFailure)
        {
            this.Natural = Natural;
            this.IsCriticalFailure = IsCriticalFailure;
        }
    }
}
