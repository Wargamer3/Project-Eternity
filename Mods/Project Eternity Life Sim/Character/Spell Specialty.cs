namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spells with a trait, as fire or illusion, a character is better at than at others.
    public sealed class SpellSpecialty
    {
        public readonly string TraitPath;
        public readonly int DifficultyBonus;
        public readonly int DamageBonus;

        public SpellSpecialty(string TraitPath, int DifficultyBonus, int DamageBonus)
        {
            this.TraitPath = TraitPath;
            this.DifficultyBonus = DifficultyBonus;
            this.DamageBonus = DamageBonus;
        }
    }
}
