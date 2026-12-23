namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Some spells treat a creature an active spell affects as though it had a trait, as undead for those that heal the undead and hurt them.
    public sealed class ActiveSpellAddedTrait
    {
        // The paths of the traits and of the spells, separated by |.
        public readonly string TraitPaths;
        public readonly string SpellPaths;

        public ActiveSpellAddedTrait(string TraitPaths, string SpellPaths)
        {
            this.TraitPaths = TraitPaths;
            this.SpellPaths = SpellPaths;
        }
    }
}
