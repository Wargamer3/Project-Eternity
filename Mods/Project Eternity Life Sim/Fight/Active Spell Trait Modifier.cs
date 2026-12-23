namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A typed bonus an active spell gives the creatures it affects against the creatures with one of the traits only, as a ward against the undead: to their Armor Class
    // against its attacks, to their saves against its effects, or to their rolls against it.
    public sealed class ActiveSpellTraitModifier
    {
        public readonly ActiveSpellModifier Modifier;
        // The paths of the traits, separated by |.
        public readonly string TraitPaths;

        public ActiveSpellTraitModifier(ActiveSpellModifier Modifier, string TraitPaths)
        {
            this.Modifier = Modifier;
            this.TraitPaths = TraitPaths;
        }
    }
}
