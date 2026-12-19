namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A status bonus, or a status penalty when negative, an active spell gives its user to saves against effects with the trait.
    public class ActiveSpellSaveModifier
    {
        public readonly string TraitPath;
        public readonly int Modifier;

        public ActiveSpellSaveModifier(string TraitPath, int Modifier)
        {
            this.TraitPath = TraitPath;
            this.Modifier = Modifier;
        }
    }
}
