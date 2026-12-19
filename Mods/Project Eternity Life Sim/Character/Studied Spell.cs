namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A spell the character learned with Learn a Spell for one of its sources, such as a spell a wizard adds to its spellbook from a scroll.
    public sealed class StudiedSpell
    {
        public readonly string SourceName;
        // Loaded for this character: the spells of the catalog are shared by every character.
        public readonly Spell LearnedSpell;

        public StudiedSpell(string SpellPath, string SourceName)
        {
            this.SourceName = SourceName;
            LearnedSpell = new Spell(SpellPath);
        }
    }
}
