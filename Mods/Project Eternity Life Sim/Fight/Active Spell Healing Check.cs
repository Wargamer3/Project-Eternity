namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the healing of the creatures an active spell affects depends on, as ground that prevents it: a save of the creature, which regains half on a failure, nothing on
    // a critical failure, and is immune for 1 minute on a critical success; or, without a save, a counteract check of the spell against the healing.
    public sealed class ActiveSpellHealingCheck
    {
        // The healing it counts for: that with one of these traits, separated by |. Empty for any.
        public readonly string TraitPaths;
        // Fortitude, Reflex or Will. Empty for a counteract check.
        public readonly string Save;

        public ActiveSpellHealingCheck(string TraitPaths, string Save)
        {
            this.TraitPaths = TraitPaths;
            this.Save = Save;
        }
    }
}
