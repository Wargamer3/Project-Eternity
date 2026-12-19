namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // An affliction a spell gives on a degree of its save or of the spell attack, at a stage, against the spell's DC. The rank it was cast at counts for an affliction
    // whose saves have incapacitation.
    public sealed class SpellAfflictionGrant
    {
        public readonly string AfflictionPath;
        public readonly string When;
        public readonly int Stage;
        public readonly int DifficultyClass;
        public readonly int CastRank;

        public SpellAfflictionGrant(string AfflictionPath, string When, int Stage, int DifficultyClass, int CastRank)
        {
            this.AfflictionPath = AfflictionPath;
            this.When = When;
            this.Stage = Stage;
            this.DifficultyClass = DifficultyClass;
            this.CastRank = CastRank;
        }
    }
}
