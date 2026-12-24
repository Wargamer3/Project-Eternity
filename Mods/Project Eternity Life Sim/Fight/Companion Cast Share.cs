namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a creature shares of its lasting casts with its companions of a class, as a hunter that shares its prey with its animal companion (CastShare).
    public sealed class CompanionCastShare
    {
        // Empty for any companion.
        public readonly string CompanionClassPath;
        public readonly string SpellPath;
        // Separated by |.
        public readonly string TraitPaths;

        public CompanionCastShare(string CompanionClassPath, string SpellPath, string TraitPaths)
        {
            this.CompanionClassPath = CompanionClassPath;
            this.SpellPath = SpellPath;
            this.TraitPaths = TraitPaths;
        }

        public bool IsFor(PlayerCharacter Companion)
        {
            return CompanionClassPath.Length == 0 || Companion.Class.RelativePath == CompanionClassPath;
        }
    }
}
