namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A trait whose feats the slots of a trait group offer to a character that doesn't have it, as those of the ancestry that raised it.
    public sealed class FeatSlotTrait
    {
        public readonly string TraitGroup;
        public readonly string TraitPath;

        public FeatSlotTrait(string TraitGroup, string TraitPath)
        {
            this.TraitGroup = TraitGroup;
            this.TraitPath = TraitPath;
        }
    }
}
